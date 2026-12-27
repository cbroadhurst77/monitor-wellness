using System.Collections.Concurrent;
using System.Diagnostics;

namespace MonitorWellness.Core;

/// <summary>What the manager needs from one monitor's DDC/CI session (implemented by the real Windows session, and by fakes in tests).</summary>
internal interface IHardwareBrightnessSession : IDisposable
{
    bool TryApplyNormalizedBrightness(double normalizedBrightness, out string error);
    bool TryRefreshHandles(out string error);
    void ForgetLastApplied();
    /// <summary>True when a monitor accepted a write and putting its own brightness back then failed.</summary>
    bool LeftDimmed { get; }
}

/// <summary>
/// Uses physical brightness only for monitors a user explicitly approved after testing.
/// Any failure restores the original brightness and leaves the normal overlay as fallback.
///
/// Every DDC/CI call is a blocking round trip to the monitor: tens to hundreds of milliseconds, and
/// on some monitors and docks a hang. They therefore all run on one dedicated worker thread and the
/// UI thread never waits for them. Callers submit the latest target with <see cref="RequestApply"/>
/// (a newer request replaces an older one that has not started yet), read what is currently in
/// effect from <see cref="AppliedDevices"/>, and are told through <see cref="ResultChanged"/> (on the
/// UI thread) when something worth acting on happened. The worker thread is only created once a
/// monitor is actually approved, so most people never get one.
/// </summary>
public sealed class HardwareBrightnessControllerManager : IDisposable, IHardwareBrightness
{
    internal delegate bool SessionOpener(string deviceName, out IHardwareBrightnessSession? session, out string error);

    private sealed record ApplyRequest(List<string> ApprovedDevices, Dictionary<string, double> BrightnessByDevice);

    /// <summary>How long one call may run before the worker is considered stuck and the overlay takes over.</summary>
    public static readonly TimeSpan DefaultStuckAfter = TimeSpan.FromSeconds(10);

    private static readonly HardwareBrightnessApplicationResult NothingApplied =
        new(new HashSet<string>(StringComparer.OrdinalIgnoreCase), new Dictionary<string, string>());

    private static readonly IReadOnlyDictionary<string, double> NoLevels = new Dictionary<string, double>();

    private readonly SessionOpener _open;
    private readonly Action<Action> _postToUi;
    private readonly TimeSpan _stuckAfter;
    private readonly object _gate = new();
    private readonly BlockingCollection<Action> _work = new();
    private readonly Dictionary<string, IHardwareBrightnessSession> _sessions = new(StringComparer.OrdinalIgnoreCase); // worker thread only
    private Thread? _thread;
    private ApplyRequest? _latest;                    // guarded by _gate
    // The lowest physical brightness each display may be at, and whether a write to it has landed.
    private readonly Dictionary<string, (double Level, bool Written)> _dimmed = new(StringComparer.OrdinalIgnoreCase); // guarded by _gate
    // Displays whose own brightness could not be put back, so they may stay dimmed until the next start.
    private readonly Dictionary<string, double> _leftDimmed = new(StringComparer.OrdinalIgnoreCase); // guarded by _gate
    // Displays that refused their last write and are not counted until one is accepted.
    private readonly HashSet<string> _refused = new(StringComparer.OrdinalIgnoreCase); // guarded by _gate
    private Action? _whenRestored;                    // guarded by _gate
    private bool _restoreQueued;                      // guarded by _gate
    private volatile HardwareBrightnessApplicationResult _lastResult = NothingApplied;
    private HardwareBrightnessApplicationResult? _lastReported; // worker thread only
    private volatile bool _mayHaveSessions;
    private long _busySinceTimestamp;                 // 0 while idle
    private bool _disposed;

    public HardwareBrightnessControllerManager()
        : this(OpenRealSession, PostToApplicationDispatcher, DefaultStuckAfter)
    {
    }

    internal HardwareBrightnessControllerManager(SessionOpener open, Action<Action> postToUi, TimeSpan stuckAfter)
    {
        _open = open;
        _postToUi = postToUi;
        _stuckAfter = stuckAfter;
    }

    /// <summary>
    /// Raised on the UI thread when the set of displays under hardware control changed, or a
    /// display failed. The handler should persist failures (quarantine) and re-apply the schedule so
    /// the overlay stops (or starts) dimming the affected displays.
    /// </summary>
    public event Action<HardwareBrightnessApplicationResult>? ResultChanged;

    /// <summary>True while a single DDC/CI call has been running longer than the stuck limit.</summary>
    public bool IsStuck
    {
        get
        {
            long since = Interlocked.Read(ref _busySinceTimestamp);
            return since != 0 && Stopwatch.GetElapsedTime(since) > _stuckAfter;
        }
    }

    /// <summary>
    /// Displays whose physical brightness is currently set by us, as of the last finished request.
    /// Empty while the worker is stuck.
    /// </summary>
    public IReadOnlySet<string> AppliedDevices => IsStuck ? NothingApplied.AppliedDeviceNames : _lastResult.AppliedDeviceNames;

    /// <summary>
    /// Displays whose physical brightness may be below the user's own: requested, being written, or
    /// held. Stays so while a call hangs, so that no overlay is ever stacked on top of it.
    /// </summary>
    public IReadOnlySet<string> PossiblyDimmedDevices
    {
        get
        {
            lock (_gate)
                return new HashSet<string>(_dimmed.Keys, StringComparer.OrdinalIgnoreCase);
        }
    }

    /// <summary>
    /// Displays asked for or being written for the first time, so possibly still at full
    /// brightness, with the level they are headed for.
    /// </summary>
    public IReadOnlyDictionary<string, double> PendingDimLevels
    {
        get
        {
            lock (_gate)
            {
                return _dimmed.Where(entry => !entry.Value.Written)
                    .ToDictionary(entry => entry.Key, entry => entry.Value.Level, StringComparer.OrdinalIgnoreCase);
            }
        }
    }

    /// <summary>Every display counted as dimmed, with the lowest level it may be at.</summary>
    public IReadOnlyDictionary<string, double> DimLevels
    {
        get
        {
            lock (_gate)
                return _dimmed.ToDictionary(entry => entry.Key, entry => entry.Value.Level, StringComparer.OrdinalIgnoreCase);
        }
    }

    /// <summary>
    /// The non-blocking form of <see cref="RestoreAll(TimeSpan)"/>. Returns the displays that may
    /// still be dimmed, each with the lowest level it may be at; if there are any,
    /// <paramref name="restored"/> is called on the UI thread once they have been given back. A later
    /// call replaces the earlier callback.
    /// </summary>
    public IReadOnlyDictionary<string, double> BeginRestoreAll(Action restored)
    {
        lock (_gate)
        {
            _latest = null;
            if (_dimmed.Count == 0)
                return NoLevels;

            // Nothing left to close: asking again cannot help, and calling back would loop.
            if (!_mayHaveSessions && _dimmed.Keys.All(_leftDimmed.ContainsKey))
                return DimLevels;

            _whenRestored = restored;
            if (!_restoreQueued)
                _restoreQueued = Enqueue(RunQueuedRestore);
            return _restoreQueued ? DimLevels : NoLevels;
        }
    }

    /// <summary>
    /// Asks for these displays to be set to these brightness levels. Returns at once; the work
    /// happens on the worker thread.
    /// </summary>
    public void RequestApply(IReadOnlyCollection<string> approvedDevices, IReadOnlyDictionary<string, double> brightnessByDevice)
    {
        ArgumentNullException.ThrowIfNull(approvedDevices);
        ArgumentNullException.ThrowIfNull(brightnessByDevice);
        if (_disposed)
            return;

        lock (_gate)
            _refused.IntersectWith(approvedDevices); // one dropped and asked for again gets a fresh chance

        // Nothing approved and nothing open: nothing to do, and no thread needed.
        if (approvedDevices.Count == 0 && !_mayHaveSessions)
            return;

        if (approvedDevices.Count > 0)
            _mayHaveSessions = true;

        lock (_gate)
        {
            _latest = new ApplyRequest(approvedDevices.ToList(), new Dictionary<string, double>(brightnessByDevice, StringComparer.OrdinalIgnoreCase));
            MarkPending(_latest);
        }
        Enqueue(RunLatestRequest);
    }

    /// <summary>
    /// Called after resume from sleep: re-opens every session's handles and makes the next
    /// apply write unconditionally, since a monitor may have reset its own brightness while
    /// asleep (the "target unchanged" short-circuit would otherwise never correct that).
    /// </summary>
    public void RefreshAfterWake()
    {
        if (!_mayHaveSessions)
            return;

        Enqueue(() =>
        {
            foreach (var (deviceName, session) in _sessions.ToList())
            {
                if (!session.TryRefreshHandles(out string error))
                {
                    DebugLog.Write($"Hardware brightness handle refresh after wake failed for {deviceName}: {error}");
                    session.ForgetLastApplied();
                }
            }
        });
    }

    /// <summary>
    /// Puts every monitor's own brightness back and forgets any pending request. Waits for the
    /// worker, but never longer than <paramref name="timeout"/>: a monitor that hangs must not hang
    /// the caller (the recovery journal restores it at the next start). Returns false on timeout.
    /// </summary>
    public bool RestoreAll(TimeSpan timeout)
    {
        lock (_gate)
            _latest = null;

        if (!_mayHaveSessions && _thread is null)
            return true;

        using var done = new ManualResetEventSlim();
        if (!Enqueue(() =>
        {
            DisposeAllSessions();
            done.Set();
        }))
        {
            return true;
        }

        bool finished = done.Wait(timeout);
        if (!finished)
            DebugLog.Write($"Hardware brightness restore did not finish within {timeout.TotalSeconds:0.#}s; the recovery journal will restore it at the next start if needed.");
        return finished;
    }

    public void RestoreAll() => RestoreAll(TimeSpan.FromSeconds(3));

    public void Dispose()
    {
        if (_disposed)
            return;

        RestoreAll(TimeSpan.FromSeconds(3));
        lock (_gate)
        {
            _disposed = true;
            _work.CompleteAdding();
        }
    }

    // ---- worker side ----

    private bool Enqueue(Action work)
    {
        lock (_gate)
        {
            if (_disposed || _work.IsAddingCompleted)
                return false;

            if (_thread is null)
            {
                _thread = new Thread(WorkerLoop) { IsBackground = true, Name = "MonitorWellness-DDC" };
                _thread.Start();
            }
            _work.Add(work);
            return true;
        }
    }

    private void WorkerLoop()
    {
        foreach (Action work in _work.GetConsumingEnumerable())
        {
            Interlocked.Exchange(ref _busySinceTimestamp, Stopwatch.GetTimestamp());
            try
            {
                work();
            }
            catch (Exception ex)
            {
                // A background thread must never take the process down over a flaky monitor.
                DebugLog.Write($"Hardware brightness worker: {ex}");
            }
            finally
            {
                Interlocked.Exchange(ref _busySinceTimestamp, 0);
            }
        }

        DisposeAllSessions();
    }

    /// <summary>Call with _gate held. A display that just refused is not counted until it accepts a write again.</summary>
    private void MarkPending(ApplyRequest request)
    {
        foreach (string deviceName in request.ApprovedDevices)
        {
            if (request.BrightnessByDevice.TryGetValue(deviceName, out double level) && !_refused.Contains(deviceName))
                LowerDimLevel(deviceName, level);
        }
    }

    /// <summary>Call with _gate held. A write that has not finished can only take the level down.</summary>
    private void LowerDimLevel(string deviceName, double level)
        => _dimmed[deviceName] = _dimmed.TryGetValue(deviceName, out var current)
            ? (Math.Min(current.Level, level), current.Written)
            : (level, false);

    private void NoteWritten(string deviceName, double level)
    {
        lock (_gate)
        {
            if (_latest is not null && _latest.BrightnessByDevice.TryGetValue(deviceName, out double next))
                level = Math.Min(level, next);
            _dimmed[deviceName] = (level, true);
            _refused.Remove(deviceName);
        }
    }

    private void ForgetDimLevel(string deviceName)
    {
        lock (_gate)
        {
            if (_leftDimmed.TryGetValue(deviceName, out double level))
                _dimmed[deviceName] = (level, true);
            else
                _dimmed.Remove(deviceName);
        }
    }

    private void NoteRefused(string deviceName)
    {
        lock (_gate)
            _refused.Add(deviceName);
        ForgetDimLevel(deviceName);
    }

    private void RunQueuedRestore()
    {
        bool succeeded = false;
        Action? restored = null;
        try
        {
            DisposeAllSessions();
            succeeded = true;
        }
        finally
        {
            // Taken and cleared under one lock, so that a callback arriving now cannot be lost.
            lock (_gate)
            {
                if (succeeded)
                    restored = _whenRestored;
                _restoreQueued = false;
                _whenRestored = null;
            }
        }

        if (restored is not null)
            _postToUi(restored);
    }

    private void RunLatestRequest()
    {
        ApplyRequest? request;
        lock (_gate)
        {
            request = _latest;
            _latest = null;
        }
        if (request is null)
            return; // a newer request already ran, or a restore cancelled it

        HardwareBrightnessApplicationResult result = ApplyCore(request.ApprovedDevices, request.BrightnessByDevice);
        _mayHaveSessions = _sessions.Count > 0;
        _lastResult = result;

        if (!IsWorthReporting(result))
            return;

        _lastReported = result;
        _postToUi(() => ResultChanged?.Invoke(result));
    }

    private bool IsWorthReporting(HardwareBrightnessApplicationResult result)
        => result.FailuresByDeviceName.Count > 0
            || _lastReported is null && result.AppliedDeviceNames.Count > 0
            || _lastReported is not null && !_lastReported.AppliedDeviceNames.SetEquals(result.AppliedDeviceNames);

    private HardwareBrightnessApplicationResult ApplyCore(List<string> approvedDevices, Dictionary<string, double> brightnessByDevice)
    {
        var approved = approvedDevices.ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (string staleDevice in _sessions.Keys.Where(deviceName => !approved.Contains(deviceName)).ToList())
            DisposeSession(staleDevice);

        var applied = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var failures = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (string deviceName in approved)
        {
            if (!brightnessByDevice.TryGetValue(deviceName, out double brightness))
            {
                DisposeSession(deviceName);
                continue;
            }

            lock (_gate)
                LowerDimLevel(deviceName, brightness); // before the write, which may hang half done
            if (!_sessions.TryGetValue(deviceName, out IHardwareBrightnessSession? session))
            {
                if (!_open(deviceName, out session, out string openError) || session is null)
                {
                    DebugLog.Write($"Hardware brightness unavailable for {deviceName}; using overlay fallback: {openError}");
                    failures[deviceName] = openError;
                    NoteRefused(deviceName);
                    continue;
                }
                _sessions[deviceName] = session;
            }

            if (!session.TryApplyNormalizedBrightness(brightness, out string applyError))
            {
                // Physical-monitor handles commonly go stale after sleep or a dock/replug, and
                // a stale handle looks exactly like a broken monitor. Re-open the handles and
                // try once more before treating this as a real failure (which quarantines).
                string refreshError = "";
                bool retried = session.TryRefreshHandles(out refreshError)
                    && session.TryApplyNormalizedBrightness(brightness, out applyError);
                if (!retried)
                {
                    DebugLog.Write($"Hardware brightness apply failed for {deviceName}; using overlay fallback: {applyError}{(string.IsNullOrEmpty(refreshError) ? "" : $" (handle refresh: {refreshError})")}");
                    DisposeSession(deviceName);
                    NoteRefused(deviceName);
                    failures[deviceName] = applyError;
                    continue;
                }
                DebugLog.Write($"Hardware brightness for {deviceName} recovered after re-opening its monitor handles.");
            }

            NoteWritten(deviceName, brightness);
            applied.Add(deviceName);
        }

        return new HardwareBrightnessApplicationResult(applied, failures);
    }

    private void DisposeAllSessions()
    {
        foreach (string deviceName in _sessions.Keys.ToList())
            DisposeSession(deviceName);
        _mayHaveSessions = false;
        _lastResult = NothingApplied;
        _lastReported = null;
        lock (_gate)
        {
            // Everything is back to normal; only a request made since then is still on its way.
            _dimmed.Clear();
            _refused.Clear();
            foreach (var (deviceName, level) in _leftDimmed)
                _dimmed[deviceName] = (level, true);
            if (_latest is not null)
                MarkPending(_latest);
        }
    }

    private void DisposeSession(string deviceName)
    {
        if (_sessions.Remove(deviceName, out IHardwareBrightnessSession? session))
        {
            session.Dispose();
            lock (_gate)
            {
                if (session.LeftDimmed && _dimmed.TryGetValue(deviceName, out var current))
                    _leftDimmed[deviceName] = current.Level;
            }
        }
        ForgetDimLevel(deviceName);
    }

    private static bool OpenRealSession(string deviceName, out IHardwareBrightnessSession? session, out string error)
    {
        bool opened = DdcCiBrightnessProbe.TryOpenTestSession(deviceName, out DdcCiBrightnessTestSession? real, out error);
        session = opened ? real : null;
        return opened && session is not null;
    }

    private static void PostToApplicationDispatcher(Action action)
    {
        var dispatcher = System.Windows.Application.Current?.Dispatcher;
        if (dispatcher is null)
            action();
        else
            dispatcher.BeginInvoke(action);
    }
}

/// <summary>Outcome of one scheduled DDC/CI application attempt.</summary>
public sealed record HardwareBrightnessApplicationResult(
    IReadOnlySet<string> AppliedDeviceNames,
    IReadOnlyDictionary<string, string> FailuresByDeviceName);
