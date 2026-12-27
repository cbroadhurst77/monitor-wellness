using MonitorWellness.ViewModels;
using MonitorWellness.Services;
#pragma warning disable CA1861 // small literal arrays in tests are clearer than shared static fields
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using MonitorWellness.Core;
using Button = System.Windows.Controls.Button;
using CheckBox = System.Windows.Controls.CheckBox;
using ComboBox = System.Windows.Controls.ComboBox;
using Color = System.Windows.Media.Color;
using TabControl = System.Windows.Controls.TabControl;

namespace MonitorWellness.Tests;

public class OnboardingChoicesTests
{
    [Fact]
    public void Choosing_nothing_changes_nothing()
    {
        var settings = new AppSettings();

        Assert.False(OnboardingChoices.Apply(settings, wantsBreakReminders: false, defaultComfortPlan: ""));
        Assert.False(settings.BreakReminderEnabled);
        Assert.Equal("", settings.DefaultComfortPlan);
    }

    [Fact]
    public void A_ticked_box_and_a_chosen_plan_are_applied()
    {
        var settings = new AppSettings();

        Assert.True(OnboardingChoices.Apply(settings, true, "Reading"));

        Assert.True(settings.BreakReminderEnabled);
        Assert.Equal("Reading", settings.DefaultComfortPlan);
    }

    [Fact]
    public void Each_choice_stands_alone_and_an_unknown_plan_is_ignored()
    {
        var onlyReminders = new AppSettings();
        Assert.True(OnboardingChoices.Apply(onlyReminders, true, null));
        Assert.Equal("", onlyReminders.DefaultComfortPlan);

        var onlyPlan = new AppSettings();
        Assert.True(OnboardingChoices.Apply(onlyPlan, false, "Recovery"));
        Assert.False(onlyPlan.BreakReminderEnabled);

        var unknown = new AppSettings();
        Assert.False(OnboardingChoices.Apply(unknown, false, "Turbo"));
        Assert.Equal("", unknown.DefaultComfortPlan);
    }

    [Fact]
    public void Nothing_already_set_is_switched_off_or_overwritten_by_leaving_the_boxes_alone()
    {
        var settings = new AppSettings { BreakReminderEnabled = true, DefaultComfortPlan = "Balanced" };

        Assert.False(OnboardingChoices.Apply(settings, wantsBreakReminders: false, defaultComfortPlan: ""));

        Assert.True(settings.BreakReminderEnabled);
        Assert.Equal("Balanced", settings.DefaultComfortPlan);
    }

    [Fact]
    public void Choices_that_are_already_in_place_report_no_change()
    {
        var settings = new AppSettings { BreakReminderEnabled = true, DefaultComfortPlan = "Reading" };

        Assert.False(OnboardingChoices.Apply(settings, true, "Reading"));
    }
}

public class OnboardingWindowTests
{
    private static void OnStaThread(Action body)
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try { body(); }
            catch (Exception ex) { failure = ex; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (failure is not null)
            throw new InvalidOperationException("The window test failed on its UI thread.", failure);
    }

    private sealed class NoGamma : IGammaSource
    {
        public IReadOnlyCollection<IGammaController> Controllers { get; } = [];
        public void RestoreAllToBaseline() { }
    }

    private sealed class NoOverlay : IPreviewOverlay
    {
        public IReadOnlyCollection<string> DeviceNames { get; } = [];
        public void Apply(IReadOnlyDictionary<string, (System.Windows.Media.Color, double)> opacityByDevice) { }
        public void ApplyDim(IReadOnlyDictionary<string, double> brightnessByDevice, System.Windows.Media.Color dimColor) { }
        public void Clear() { }
        public void IdentifyMonitors(TimeSpan duration) { }
    }

    private static OnboardingViewModel Model(List<(bool Reminders, string? Plan)> received)
        => new(new SettingsSession(new AppSettings(), new NoGamma(), new NoOverlay(), () => { }),
            (reminders, plan) => received.Add((reminders, plan)));

    [Fact]
    public void The_welcome_window_shows_one_of_its_three_steps_at_a_time()
    {
        OnStaThread(() =>
        {
            var model = Model([]);
            var window = new OnboardingWindow(model);
            string[] steps = ["LocationStep", "ComfortStep", "HotkeyStep"];

            for (int step = 0; step < steps.Length; step++)
            {
                // Bindings on a window that was never shown only run once the dispatcher does.
                window.Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
                Assert.Equal(step, Array.FindIndex(steps, name => ((StackPanel)window.FindName(name)).Visibility == Visibility.Visible));
                Assert.Single(steps, name => ((StackPanel)window.FindName(name)).Visibility == Visibility.Visible);
                Assert.Equal($"Step {step + 1} of 3", ((TextBlock)window.FindName("StepProgressText")).Text);
                if (model.CanGoNext)
                    model.NextCommand.Execute(null);
            }
            window.Close();
        });
    }

    [Fact]
    public void Closing_the_welcome_without_choosing_applies_nothing_beyond_the_defaults_and_only_once()
    {
        OnStaThread(() =>
        {
            var received = new List<(bool Reminders, string? Plan)>();
            var window = new OnboardingWindow(Model(received));

            window.Close();

            Assert.Equal((false, ""), Assert.Single(received));
        });
    }
}

public class UserGuideMatchesBehaviourTests
{
    private static string RepoFile(string name, [CallerFilePath] string testFile = "")
        => File.ReadAllText(Path.GetFullPath(Path.Combine(Path.GetDirectoryName(testFile)!, "..", "..", name)));

    [Fact]
    public void The_user_guide_uses_the_current_page_names_and_describes_the_remembered_comfort_plan()
    {
        string guide = RepoFile("USER_GUIDE.md");

        Assert.DoesNotContain("Monitors & Breaks", guide);
        Assert.Contains("**Breaks** page", guide);
        Assert.DoesNotContain("Settings →", guide);
        Assert.Contains("remembered until\nmidnight", guide.Replace("\r\n", "\n"));
        Assert.Contains("Start each day with a", guide.Replace("\r\n", "\n"));
        Assert.Contains("I already took one", guide);
    }

    [Fact]
    public void The_privacy_policy_points_at_the_page_that_holds_the_call_option()
        => Assert.Contains("Breaks page", RepoFile("PRIVACY.md"));
}
