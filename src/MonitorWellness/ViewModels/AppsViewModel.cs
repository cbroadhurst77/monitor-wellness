using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MonitorWellness.Core;
using MonitorWellness.Resources;
using MonitorWellness.Services;

namespace MonitorWellness.ViewModels;

/// <summary>The Apps page: what happens while a particular app is in front.</summary>
internal sealed class AppsViewModel : ObservableObject
{
    private const int MaximumRules = 100;

    private readonly SettingsSession _session;
    private readonly Func<string?> _lastOtherApp;
    private string _error = "";

    public AppsViewModel(SettingsSession session, Func<string?> lastOtherApp)
    {
        _session = session;
        _lastOtherApp = lastOtherApp;
        AddRuleCommand = new RelayCommand(() => AddRule(_lastOtherApp()));
        AddBlankRuleCommand = new RelayCommand(AddBlankRule);
        Reload();
    }

    public event Action? Edited;

    public RelayCommand AddRuleCommand { get; }
    public RelayCommand AddBlankRuleCommand { get; }
    public ObservableCollection<RuleRow> Rules { get; } = [];
    public bool HasNoRules => Rules.Count == 0;

    public string Error
    {
        get => _error;
        private set => SetProperty(ref _error, value);
    }

    /// <summary>Adds a rule for the user to name; the save refuses it until they do.</summary>
    private void AddBlankRule()
    {
        if (_session.Draft.ApplicationComfortRules.Count >= MaximumRules)
        {
            Error = Strings.TooManyRules;
            return;
        }
        Append(new ApplicationComfortRule { ProcessName = "", IsEnabled = true });
    }

    /// <summary>Adds a rule for one app. The window title is never copied, as it may be private.</summary>
    public void AddRule(string? processName)
    {
        if (!ApplicationComfortRules.TryNormalizeProcessName(processName, out string normalized))
        {
            Error = Strings.NoAppToAdd;
            return;
        }

        bool exists = _session.Draft.ApplicationComfortRules.Any(rule =>
            string.IsNullOrWhiteSpace(rule.WindowTitleContains)
            && ApplicationComfortRules.TryNormalizeProcessName(rule.ProcessName, out string other)
            && other == normalized);
        if (!exists && _session.Draft.ApplicationComfortRules.Count >= MaximumRules)
        {
            Error = Strings.TooManyRules;
            return;
        }

        Error = "";
        if (exists)
            return;

        Append(new ApplicationComfortRule { ProcessName = normalized, IsEnabled = true });
    }

    private void Append(ApplicationComfortRule rule)
    {
        Edit(() => _session.Draft.ApplicationComfortRules.Add(rule));
        Rules.Add(new RuleRow(this, rule));
        OnPropertyChanged(nameof(HasNoRules));
    }

    public void Refresh()
    {
        if (!Rules.Select(row => row.Rule).SequenceEqual(_session.Draft.ApplicationComfortRules))
            Reload();
    }

    public void Reload()
    {
        Rules.Clear();
        foreach (ApplicationComfortRule rule in _session.Draft.ApplicationComfortRules)
            Rules.Add(new RuleRow(this, rule));
        Error = "";
        OnPropertyChanged(nameof(HasNoRules));
    }

    internal void Remove(RuleRow row)
    {
        Edit(() => _session.Draft.ApplicationComfortRules.Remove(row.Rule));
        Rules.Remove(row);
        OnPropertyChanged(nameof(HasNoRules));
    }

    internal void Edit(Action change, [System.Runtime.CompilerServices.CallerMemberName] string property = "")
    {
        change();
        DebugLog.Write($"App rule changed: {property}");
        Edited?.Invoke();
    }
}

/// <summary>One rule on the Apps page.</summary>
internal sealed class RuleRow : ObservableObject
{
    private readonly AppsViewModel _page;

    public RuleRow(AppsViewModel page, ApplicationComfortRule rule)
    {
        _page = page;
        Rule = rule;
        RemoveCommand = new RelayCommand(() => _page.Remove(this));
    }

    public ApplicationComfortRule Rule { get; }
    public RelayCommand RemoveCommand { get; }

    public static IReadOnlyList<KeyValuePair<string, string>> Actions =>
    [
        new(ApplicationComfortActions.RestoreNativeDisplay, Strings.RuleRestore),
        new(ApplicationComfortActions.ApplySensoryComfortPlan, Strings.RuleUsePlan),
    ];

    public static IReadOnlyList<KeyValuePair<string, string>> Plans =>
    [
        new(SensoryComfortPlans.Balanced, Strings.PlanBalanced),
        new(SensoryComfortPlans.Reading, Strings.PlanReading),
        new(SensoryComfortPlans.ColourCritical, Strings.PlanColourCritical),
        new(SensoryComfortPlans.EarlySensitivity, Strings.PlanEarlySensitivity),
        new(SensoryComfortPlans.Recovery, Strings.PlanRecovery),
    ];

    public bool IsEnabled
    {
        get => Rule.IsEnabled;
        set => _page.Edit(() => Rule.IsEnabled = value);
    }

    public string ProcessName
    {
        get => Rule.ProcessName;
        set
        {
            // An unusable name is kept as typed, so Save refuses it rather than dropping it silently.
            _page.Edit(() => Rule.ProcessName =
                ApplicationComfortRules.TryNormalizeProcessName(value, out string normalized) ? normalized : value.Trim());
            OnPropertyChanged(string.Empty);
        }
    }

    public string Error => ApplicationComfortRules.TryNormalizeProcessName(Rule.ProcessName, out _) ? "" : Strings.RuleNameInvalid;

    public string WindowTitle
    {
        get => Rule.WindowTitleContains ?? "";
        set => _page.Edit(() => Rule.WindowTitleContains = string.IsNullOrWhiteSpace(value) ? null : value.Trim());
    }

    public string Action
    {
        get => Rule.Action;
        set
        {
            _page.Edit(() =>
            {
                Rule.Action = value;
                Rule.ComfortPlanName = value == ApplicationComfortActions.ApplySensoryComfortPlan
                    ? Rule.ComfortPlanName ?? SensoryComfortPlans.Balanced
                    : null;
            });
            OnPropertyChanged(string.Empty);
        }
    }

    public bool UsesPlan => Rule.Action == ApplicationComfortActions.ApplySensoryComfortPlan;

    public string? Plan
    {
        get => Rule.ComfortPlanName;
        set => _page.Edit(() => Rule.ComfortPlanName = value);
    }
}
