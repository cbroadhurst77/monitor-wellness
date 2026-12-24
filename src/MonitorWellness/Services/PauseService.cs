using MonitorWellness.Core;

namespace MonitorWellness.Services;

/// <summary>Owns the "schedule is paused until X" state. UI reactions subscribe to <see cref="Changed"/>.</summary>
internal sealed class PauseService(ScheduleOverrideState overrides, Func<DateTime> utcNow)
{
    public event Action? Changed;

    public bool IsPaused => overrides.IsPaused;

    public void Pause(TimeSpan duration)
    {
        overrides.Pause(utcNow(), duration);
        Changed?.Invoke();
    }

    public void Resume()
    {
        overrides.ClearPause();
        Changed?.Invoke();
    }

    /// <summary>Resumes if the pause end has passed (e.g. the machine slept through it).</summary>
    public bool ExpireIfDue()
    {
        if (!overrides.IsPauseExpired(utcNow()))
        {
            return false;
        }

        Resume();
        return true;
    }
}
