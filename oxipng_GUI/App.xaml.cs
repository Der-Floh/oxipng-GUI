using System.Windows;

using OxipngGui.Models;
using OxipngGui.Services;
using OxipngGui.Theming;
using OxipngGui.Utils;
using OxipngGui.ViewModels;
using OxipngGui.Views;

namespace OxipngGui;

public sealed partial class App : Application
{
    private const string AppDataFolderName = "oxipng_GUI";
    private const string OxipngFolderName = "oxipng";
    private const int SuccessExitCode = 0;
    private const int InvalidArgumentsExitCode = 2;

    private KillOnCloseJob? _job;
    private EmbeddedOxipngBinary? _oxipng;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ShowUnexpectedErrors();
        ControlDefaults.Register();
        Theme.Follow(this);

        var launch = new LaunchArgumentsParser().Parse(e.Args);
        var aboutInfo = AboutInfoFactory.Create(EmbeddedResources.Metadata(EmbeddedResources.OxipngVersionKey));
        if (launch.Errors.Count > 0)
            ShowInvalidArguments(launch.Errors);
        else if (launch.HelpText is not null)
            ShowHelp(launch.HelpText);
        else if (launch.ShowVersion)
            ShowVersion(aboutInfo);
        else
            ShowMainWindow(launch, aboutInfo);
    }

    protected override void OnSessionEnding(SessionEndingCancelEventArgs e)
    {
        base.OnSessionEnding(e);
        if (MainWindow is not MainWindow { IsOptimizing: true } window)
            return;

        // Windows goes on with the shutdown as soon as the window has closed.
        e.Cancel = true;
        _ = window.StopAndCloseAsync();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _oxipng?.Dispose();
        _job?.Dispose();
        base.OnExit(e);
    }

    private void ShowInvalidArguments(IReadOnlyList<string> errors)
    {
        var hint = $"Run {Path.GetFileName(typeof(App).Assembly.Location)} --help to see all options.";
        var text = string.Join(Environment.NewLine, errors) + Environment.NewLine + Environment.NewLine + hint;
        MessageDialog.Show(null, new Message(MessageKind.Error, "Invalid command line", text));
        Shutdown(InvalidArgumentsExitCode);
    }

    private void ShowHelp(string helpText)
    {
        new CommandLineHelpWindow(helpText).ShowDialog();
        Shutdown(SuccessExitCode);
    }

    private void ShowVersion(AboutInfo aboutInfo)
    {
        MessageDialog.Show(null, new Message(MessageKind.Information, "Version", aboutInfo.ToString()));
        Shutdown(SuccessExitCode);
    }

    private void ShowMainWindow(LaunchArguments launch, AboutInfo aboutInfo)
    {
        _job = new KillOnCloseJob();
        var processRunner = new ProcessRunner(_job);
        _oxipng = new EmbeddedOxipngBinary(OxipngCacheDirectory(), processRunner);
        var batchOptimizer = new BatchOptimizer(_oxipng, new OxipngOptimizer(_oxipng, processRunner));
        ISettingsStore settingsStore = new SettingsStore(OxipngGui.Properties.Settings.Default);
        if (launch.OverridesSettings)
            settingsStore = new LaunchSettingsStore(settingsStore, launch);

        MainWindow = new MainWindow(
            dialogs => new MainViewModel(batchOptimizer, () => new BatchEstimator(), new PngFileCollector(), settingsStore, new UpdateChecker(aboutInfo.AppVersion), aboutInfo, dialogs),
            launch.Request);
        ShutdownMode = ShutdownMode.OnMainWindowClose;
        MainWindow.Show();
    }

    private void ShowUnexpectedErrors()
    {
        AppDomain.CurrentDomain.UnhandledException += (_, e) => ShowUnexpectedError(e.ExceptionObject as Exception);
        DispatcherUnhandledException += (_, e) =>
        {
            var canKeepRunning = MainWindow is { IsLoaded: true };
            if (!canKeepRunning)
                return;

            e.Handled = true;
            ShowUnexpectedError(e.Exception);
        };
    }

    private static void ShowUnexpectedError(Exception? exception) =>
        MessageBox.Show($"An unexpected error occurred: {exception?.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);

    private static string OxipngCacheDirectory() =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), AppDataFolderName, OxipngFolderName);
}
