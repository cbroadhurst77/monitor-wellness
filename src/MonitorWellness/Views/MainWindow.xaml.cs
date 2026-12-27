using System.Windows;
using System.Windows.Automation;
using System.Windows.Threading;
using MonitorWellness.Core;
using MonitorWellness.Resources;
using MonitorWellness.Services;
using MonitorWellness.ViewModels;
using MonitorWellness.Views.Pages;
using Wpf.Ui.Controls;

namespace MonitorWellness.Views;

internal partial class MainWindow : FluentWindow, IMainWindow
{
    private readonly MainViewModel _model;

    public MainWindow(MainViewModel model)
    {
        InitializeComponent();
        ThemeDetector.ApplyDarkThemeIfNeeded(this);
        ThemeDetector.EnableLiveThemeUpdates(this);
        Icon = AppIconSource.Default;
        DataContext = _model = model;
        var pages = new Dictionary<AppPage, object>
        {
            [AppPage.Today] = new TodayPage { DataContext = model.Today },
            [AppPage.Schedule] = new SchedulePage { DataContext = model.Schedule },
            [AppPage.Migraine] = new MigrainePage { DataContext = model.Migraine },
            [AppPage.Breaks] = new BreaksPage { DataContext = model.Breaks },
            [AppPage.Screens] = new ScreensPage { DataContext = model.Screens },
            [AppPage.Apps] = new AppsPage { DataContext = model.Apps },
            [AppPage.History] = new HistoryPage { DataContext = model.History },
            [AppPage.General] = new GeneralPage { DataContext = model.General },
        };
        PageHost.Content = pages[AppPage.Today];

        model.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName != nameof(MainViewModel.CurrentPage))
                return;
            if (pages.TryGetValue(model.CurrentPage, out object? page))
                PageHost.Content = page;
            MarkCurrentPage();
        };
        foreach (var item in Rail.Children.OfType<Wpf.Ui.Controls.Button>())
        {
            item.HorizontalAlignment = System.Windows.HorizontalAlignment.Stretch;
            item.HorizontalContentAlignment = System.Windows.HorizontalAlignment.Left;
            item.BorderThickness = new Thickness(0);
            item.Padding = new Thickness(12, 8, 12, 8);
            item.Margin = new Thickness(0, 0, 0, 2);
        }
        MarkCurrentPage();

        // A schedule change on its own raises no event, so the status is re-read while open.
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
        timer.Tick += (_, _) => model.Today.Refresh();
        timer.Start();
        Activated += (_, _) => model.Refresh();
        Closing += (_, e) => e.Cancel = !ConfirmClose();
        Closed += (_, _) =>
        {
            timer.Stop();
            model.Dispose();
        };
    }

    private bool _asking;

    public bool ConfirmClose()
    {
        if (_asking)
            return false;

        _asking = true;
        try
        {
            return _model.ConfirmClose(AskAboutUnsavedChanges);
        }
        finally
        {
            _asking = false;
        }
    }

    private UnsavedChoice AskAboutUnsavedChanges()
    {
        if (WindowState == WindowState.Minimized)
            WindowState = WindowState.Normal;
        Activate();
        return System.Windows.MessageBox.Show(this, Strings.UnsavedPrompt, Strings.AppName,
            System.Windows.MessageBoxButton.YesNoCancel, System.Windows.MessageBoxImage.Question) switch
        {
            System.Windows.MessageBoxResult.Yes => UnsavedChoice.Save,
            System.Windows.MessageBoxResult.No => UnsavedChoice.Discard,
            _ => UnsavedChoice.Cancel,
        };
    }

    public bool HasUnsavedChanges
    {
        get
        {
            _model.Refresh();
            return _model.IsDirty;
        }
    }

    void IMainWindow.Activate()
    {
        if (WindowState == WindowState.Minimized)
            WindowState = WindowState.Normal;
        Activate();
    }

    public void ShowPage(AppPage page) => _model.Navigate(page);

    public void AddRule(string processName)
    {
        _model.Navigate(AppPage.Apps);
        _model.Apps.AddRule(processName);
    }

    /// <summary>The page being shown is marked by fill and weight, and named for screen readers.</summary>
    private void MarkCurrentPage()
    {
        foreach (var item in Rail.Children.OfType<Wpf.Ui.Controls.Button>())
        {
            bool current = (string)item.Tag == _model.CurrentPage.ToString();
            item.Appearance = current ? ControlAppearance.Secondary : ControlAppearance.Transparent;
            item.FontWeight = current ? FontWeights.SemiBold : FontWeights.Normal;
            AutomationProperties.SetItemStatus(item, current ? Strings.CurrentPage : "");
        }
    }

    private void Rail_Click(object sender, RoutedEventArgs e)
    {
        if (e.OriginalSource is FrameworkElement { Tag: string tag } && Enum.TryParse(tag, out AppPage page))
            _model.Navigate(page);
    }
}
