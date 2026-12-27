using System.Runtime.CompilerServices;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MonitorWellness.Core;
using MonitorWellness.Resources;
using MonitorWellness.Services;

namespace MonitorWellness.ViewModels;

/// <summary>The Migraine Mode page: turn it on and off, and tune what it looks like.</summary>
internal sealed class MigraineViewModel : ObservableObject, IDisposable
{
    private const double GentleOpacity = 0.5, GentleContrast = 0.08, StrongContrast = 0.22;
    private const double MaximumContrast = 0.3;
    private const int MaximumAutoRevertMinutes = 240;

    private readonly SettingsSession _session;
    private readonly IAppControl _control;
    private string _hotkeyWarning = "";
    private bool _isActive;

    public MigraineViewModel(SettingsSession session, IAppControl control)
    {
        _session = session;
        _control = control;
        _isActive = control.Snapshot().MigraineActive;
        ActivateFullCommand = new RelayCommand(() => _control.ActivateMigraine(mild: false));
        ActivateMildCommand = new RelayCommand(() => _control.ActivateMigraine(mild: true));
        DeactivateCommand = new RelayCommand(_control.DeactivateMigraine, () => _isActive);
        GentleCommand = new RelayCommand(() => Preset(GentleOpacity, GentleContrast));
        StrongCommand = new RelayCommand(() => Preset(BrightnessSafety.MaximumOverlayOpacity, StrongContrast));
        _control.Changed += OnControlChanged;
    }

    private AppSettings Draft => _session.Draft;

    /// <summary>Raised after the draft was edited here.</summary>
    public event Action? Edited;

    public RelayCommand ActivateFullCommand { get; }
    public RelayCommand ActivateMildCommand { get; }
    public RelayCommand DeactivateCommand { get; }
    public RelayCommand GentleCommand { get; }
    public RelayCommand StrongCommand { get; }

    public string OverlayColorHex
    {
        get => Draft.MigraineOverlayColorHex;
        set => EditLook(() => Draft.MigraineOverlayColorHex = value);
    }

    public string ColorWarning
        => SettingsSession.TryParseColor(Draft.MigraineOverlayColorHex, out _) ? "" : Strings.MigraineColorInvalid;

    public double Opacity
    {
        get => Draft.MigraineOverlayOpacity;
        set => EditLook(() => Draft.MigraineOverlayOpacity = Math.Clamp(value, 0, BrightnessSafety.MaximumOverlayOpacity));
    }

    public double Contrast
    {
        get => Draft.MigraineContrastReduction;
        set => EditLook(() => Draft.MigraineContrastReduction = Math.Clamp(value, 0, MaximumContrast));
    }

    public string DefaultPlan
    {
        get => Draft.DefaultMigraineResponsePlan;
        set => Edit(() => Draft.DefaultMigraineResponsePlan = value);
    }

    public int AutoRevertMinutes
    {
        get => Draft.MigraineAutoRevertMinutes;
        set => Edit(() => Draft.MigraineAutoRevertMinutes = Math.Clamp(value, 0, MaximumAutoRevertMinutes));
    }

    public string AutoRevertLabel
        => Draft.MigraineAutoRevertMinutes <= 0 ? Strings.MigraineNeverOff : Strings.Minutes(Draft.MigraineAutoRevertMinutes);

    public bool PlaySound
    {
        get => Draft.PlaySoundOnMigraineToggle;
        set => Edit(() => Draft.PlaySoundOnMigraineToggle = value);
    }

    public string HotkeyText => FormatHotkey(Draft.MigraineHotkeyModifiers, Draft.MigraineHotkeyKey);

    public string HotkeyWarning
    {
        get => _hotkeyWarning;
        private set => SetProperty(ref _hotkeyWarning, value);
    }

    /// <summary>A shortcut without a modifier would take an ordinary key away from every other app.</summary>
    public void SetHotkey(uint modifiers, uint virtualKey)
    {
        if (modifiers == 0)
        {
            HotkeyWarning = Strings.HotkeyNeedsModifier;
            return;
        }
        HotkeyWarning = "";
        Edit(() =>
        {
            Draft.MigraineHotkeyModifiers = modifiers;
            Draft.MigraineHotkeyKey = virtualKey;
        }, nameof(HotkeyText));
    }

    public void Refresh() => OnPropertyChanged(string.Empty);

    /// <summary>The draft was replaced, so what was typed here no longer applies.</summary>
    public void Reload()
    {
        _hotkeyWarning = "";
        Refresh();
    }

    public void Dispose() => _control.Changed -= OnControlChanged;

    internal static string FormatHotkey(uint modifiers, uint virtualKey)
    {
        var parts = new List<string>();
        if ((modifiers & GlobalHotkey.MOD_CONTROL) != 0) parts.Add("Ctrl");
        if ((modifiers & GlobalHotkey.MOD_ALT) != 0) parts.Add("Alt");
        if ((modifiers & GlobalHotkey.MOD_SHIFT) != 0) parts.Add("Shift");
        if ((modifiers & GlobalHotkey.MOD_WIN) != 0) parts.Add("Win");
        parts.Add(KeyInterop.KeyFromVirtualKey((int)virtualKey).ToString());
        return string.Join("+", parts);
    }

    private void OnControlChanged()
    {
        _isActive = _control.Snapshot().MigraineActive;
        DeactivateCommand.NotifyCanExecuteChanged();
    }

    private void Preset(double opacity, double contrast)
        => EditLook(() =>
        {
            Draft.MigraineOverlayOpacity = opacity;
            Draft.MigraineContrastReduction = contrast;
        }, nameof(Opacity));

    private void EditLook(Action change, [CallerMemberName] string property = "")
    {
        Edit(change, property);
        _session.PreviewMigraine();
    }

    private void Edit(Action change, [CallerMemberName] string property = "")
    {
        change();
        DebugLog.Write($"Migraine draft changed: {property}");
        Refresh();
        Edited?.Invoke();
    }
}
