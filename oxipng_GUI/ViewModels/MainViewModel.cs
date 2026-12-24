using System.Collections;
using System.Windows.Input;
using System.Windows.Shell;
using System.Windows.Threading;

using OxipngGui.Models;
using OxipngGui.Services;
using OxipngGui.Utils;

namespace OxipngGui.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    private const string SignatureSeparator = "|";
    private static readonly TimeSpan FoundCountInterval = TimeSpan.FromMilliseconds(100);
    private static readonly TimeSpan ProgressInterval = TimeSpan.FromMilliseconds(250);

    private readonly IBatchOptimizer _batchOptimizer;
    private readonly Func<IBatchEstimator> _createEstimator;
    private readonly IPngFileCollector _fileCollector;
    private readonly ISettingsStore _settingsStore;
    private readonly IUpdateChecker _updateChecker;
    private readonly AboutInfo _aboutInfo;
    private readonly IDialogs _dialogs;
    private readonly DispatcherTimer _progressTimer;

    private CancellationTokenSource? _cancellation;
    private Task _runTask = Task.CompletedTask;
    private RunProgress? _run;
    private string? _lastRunSignature;

    public MainViewModel(IBatchOptimizer batchOptimizer, Func<IBatchEstimator> createEstimator, IPngFileCollector fileCollector, ISettingsStore settingsStore, IUpdateChecker updateChecker, AboutInfo aboutInfo, IDialogs dialogs)
    {
        _batchOptimizer = batchOptimizer ?? throw new ArgumentNullException(nameof(batchOptimizer));
        _createEstimator = createEstimator ?? throw new ArgumentNullException(nameof(createEstimator));
        _fileCollector = fileCollector ?? throw new ArgumentNullException(nameof(fileCollector));
        _settingsStore = settingsStore ?? throw new ArgumentNullException(nameof(settingsStore));
        _updateChecker = updateChecker ?? throw new ArgumentNullException(nameof(updateChecker));
        _aboutInfo = aboutInfo ?? throw new ArgumentNullException(nameof(aboutInfo));
        _dialogs = dialogs ?? throw new ArgumentNullException(nameof(dialogs));

        _progressTimer = new DispatcherTimer { Interval = ProgressInterval };
        _progressTimer.Tick += (_, _) => ShowRunProgress();

        Settings = new SettingsViewModel(settingsStore.Load());
        Settings.Changed += () => _settingsStore.Save(Settings.ToUserSettings());
        Files.CollectionChanged += (_, _) => OnFilesChanged();

        AddFilesCommand = new RelayCommand(async () => await AddFilesAsync(), () => !IsBusy);
        AddFolderCommand = new RelayCommand(async () => await AddFolderAsync(), () => !IsBusy);
        RemoveCommand = new RelayCommand(RemoveSelected, () => !IsBusy && SelectedRows.Count > 0);
        ClearCommand = new RelayCommand(Clear, () => !IsBusy && HasFiles);
        ShowInFolderCommand = new RelayCommand(ShowInFolder, () => SelectedRows.Count == 1);
        DownloadUpdateCommand = new RelayCommand(() => IOHelper.OpenUrl(UpdateChecker.DownloadPageUrl));
        AboutCommand = new RelayCommand(() => _dialogs.ShowAbout(new AboutViewModel(_aboutInfo, _settingsStore)));
        SaveToFolderCommand = new RelayCommand(OverwriteUnlessFolderIsSelected);
        SelectOutputFolderCommand = new RelayCommand(() => SelectOutputFolder());
        OptimizeOrStopCommand = new RelayCommand(async () => await OptimizeOrStopAsync(), () => IsBusy ? _cancellation is { IsCancellationRequested: false } : HasFiles);
    }

    public ICommand AddFilesCommand { get; }

    public ICommand AddFolderCommand { get; }

    public ICommand RemoveCommand { get; }

    public ICommand ClearCommand { get; }

    public ICommand ShowInFolderCommand { get; }

    public ICommand DownloadUpdateCommand { get; }

    public ICommand AboutCommand { get; }

    public ICommand SaveToFolderCommand { get; }

    public ICommand SelectOutputFolderCommand { get; }

    public ICommand OptimizeOrStopCommand { get; }

    public SettingsViewModel Settings { get; }

    public FileRowCollection Files { get; } = [];

    /// <summary>The selected <see cref="FileRow"/>s. The list view keeps this collection up to date.</summary>
    public IList SelectedRows { get; set; } = new List<FileRow>();

    public bool HasFiles => Files.Count > 0;

    public Activity Activity
    {
        get;
        private set
        {
            if (Set(ref field, value))
                Raise(nameof(IsBusy), nameof(IsOptimizing), nameof(TaskbarState));
            CommandManager.InvalidateRequerySuggested();
        }
    }

    public bool IsBusy => Activity != Activity.None;

    public bool IsOptimizing => Activity == Activity.Optimizing;

    public double Progress { get; private set => Set(ref field, value); }

    public TaskbarItemProgressState TaskbarState => IsOptimizing ? TaskbarItemProgressState.Normal : TaskbarItemProgressState.None;

    public string StatusText { get; private set => Set(ref field, value); } = StatusTexts.GetStarted;

    public StatusKind StatusKind { get; private set => Set(ref field, value); }

    public string? UpdateText { get; private set => Set(ref field, value); }

    public async Task OpenAsync(LaunchRequest launch)
    {
        if (launch is null)
            throw new ArgumentNullException(nameof(launch));

        await AddAsync(launch.Paths);
        if (launch.OptimizeOnStart && HasFiles)
            await OptimizeAsync();
    }

    public async Task CheckForUpdatesAsync()
    {
        if (!_settingsStore.CheckForUpdates)
            return;

        if (await Task.Run(() => _updateChecker.FindNewerVersionAsync()) is { } version)
            UpdateText = $"Version {version} available";
    }

    public async Task AddAsync(IReadOnlyCollection<string> paths)
    {
        if (paths is null)
            throw new ArgumentNullException(nameof(paths));
        if (paths.Count == 0 || IsBusy)
            return;

        using var cancellation = Begin(Activity.Searching);
        ShowStatus(StatusTexts.Searching);
        try
        {
            var progress = new ThrottledProgress<int>(new Progress<int>(count => ShowStatus(StatusTexts.Found(count))), FoundCountInterval);
            var collected = await Task.Run(() => _fileCollector.Collect(paths, progress, cancellation.Token), cancellation.Token);
            var added = Files.AddFiles(collected.Files);
            ShowStatus(StatusTexts.Added(added, collected.Files.Count - added, collected.SkippedCount));
        }
        catch (OperationCanceledException)
        {
            ShowStatus(StatusTexts.SearchStopped);
        }
        finally
        {
            Progress = 0;
            End();
        }
    }

    public void StopSearch()
    {
        if (Activity == Activity.Searching)
            Stop();
    }

    public Task StopOptimizingAsync()
    {
        if (IsOptimizing)
            Stop();
        return _runTask;
    }

    private void OnFilesChanged()
    {
        Raise(nameof(HasFiles));
        CommandManager.InvalidateRequerySuggested();
    }

    private async Task AddFilesAsync()
    {
        var files = _dialogs.SelectPngFiles(Settings.LastBrowseFolder);
        if (files.Count == 0)
            return;

        Settings.LastBrowseFolder = Path.GetDirectoryName(files[0]) ?? string.Empty;
        await AddAsync(files);
    }

    private async Task AddFolderAsync()
    {
        if (_dialogs.SelectFolderToAdd(Settings.LastBrowseFolder) is not { } folder)
            return;

        Settings.LastBrowseFolder = folder;
        await AddAsync([folder]);
    }

    private void RemoveSelected()
    {
        List<FileRow> rows = [.. SelectedRows.Cast<FileRow>()];
        SelectedRows.Clear();
        Files.RemoveRows(rows);
    }

    private void Clear()
    {
        Files.Clear();
        Progress = 0;
        ShowStatus(StatusTexts.GetStarted);
    }

    private void ShowInFolder() => IOHelper.ShowInExplorer(((FileRow)SelectedRows[0]).File.FullPath);

    private void OverwriteUnlessFolderIsSelected()
    {
        if (!HasOrSelectsOutputFolder())
            Settings.OverwriteOriginals = true;
    }

    private bool HasOrSelectsOutputFolder() => Settings.OutputFolder.Length > 0 || SelectOutputFolder();

    private bool SelectOutputFolder()
    {
        var current = Settings.OutputFolder.Length > 0 ? Settings.OutputFolder : Settings.LastBrowseFolder;
        if (_dialogs.SelectOutputFolder(current) is not { } folder)
            return false;

        Settings.OutputFolder = folder;
        return true;
    }

    private async Task OptimizeOrStopAsync()
    {
        if (IsBusy)
            Stop();
        else
            await OptimizeAsync();
    }

    private Task OptimizeAsync() => _runTask = RunAsync();

    private async Task RunAsync()
    {
        if (Settings.SaveToFolder && !HasOrSelectsOutputFolder())
            return;

        var settings = Settings.ToUserSettings();
        var rows = ResetRowsToRun(settings);
        if (rows.Count == 0)
        {
            ShowStatus(StatusTexts.NothingToDo);
            return;
        }

        try
        {
            if (await RunBatchAsync(rows, settings) is { Failed: > 0 and var failedCount })
                _dialogs.WarnAboutFailures(failedCount);
        }
        catch (OxipngUnavailableException ex)
        {
            ShowOxipngUnavailable(ex);
        }
    }

    private IReadOnlyList<FileRow> ResetRowsToRun(UserSettings settings)
    {
        var signature = string.Join(" ", OxipngArguments.OptionFlags(settings.Options)) + SignatureSeparator + settings.Output.Folder;
        var rerunAll = !string.Equals(signature, _lastRunSignature, StringComparison.Ordinal);
        _lastRunSignature = signature;

        List<FileRow> rows = [.. Files.Where(row => rerunAll || !row.Result.IsFinished)];
        foreach (var row in rows)
            row.Result = FileResult.Waiting(row.File);
        return rows;
    }

    private async Task<BatchSummary?> RunBatchAsync(IReadOnlyList<FileRow> rows, UserSettings settings)
    {
        using var cancellation = Begin(Activity.Optimizing);
        var estimator = _createEstimator();
        var run = _run = new RunProgress(rows.Count, estimator);
        Queue(rows, isQueued: true);
        Progress = 0;
        ShowStatus(run.ToString());
        _progressTimer.Start();
        try
        {
            await _batchOptimizer.RunAsync([.. rows.Select(row => row.File)], settings.Options, settings.Output, new Progress<FileResult>(ShowResult), estimator, cancellation.Token);
            Progress = 1;
            ShowStatus(StatusTexts.Finished(run.Summary), run.Summary.Failed > 0 ? StatusKind.Error : StatusKind.Success);
            return run.Summary;
        }
        catch (OperationCanceledException)
        {
            ShowStatus(StatusTexts.Stopped(run.Summary));
            return null;
        }
        finally
        {
            _progressTimer.Stop();
            _run = null;
            Queue(rows, isQueued: false);
            End();
        }
    }

    private static void Queue(IReadOnlyList<FileRow> rows, bool isQueued)
    {
        foreach (var row in rows)
            row.IsQueued = isQueued;
    }

    private void ShowResult(FileResult result)
    {
        Files.Update(result);
        if (_run is null)
            return;

        _run.Add(result);
        ShowStatus(_run.ToString());
    }

    private void ShowRunProgress()
    {
        if (_run is null)
            return;

        _run.Refresh();
        Progress = _run.Fraction;
        ShowStatus(_run.ToString());
    }

    private void ShowOxipngUnavailable(OxipngUnavailableException exception)
    {
        ShowStatus(StatusTexts.OxipngUnavailable, StatusKind.Error);
        if (exception.IsRuntimeMissing)
            _dialogs.OfferRuntimeDownload(exception.Message);
        else
            _dialogs.ShowOxipngUnavailable(exception.Message);
    }

    private CancellationTokenSource Begin(Activity activity)
    {
        _cancellation = new CancellationTokenSource();
        Activity = activity;
        return _cancellation;
    }

    private void Stop()
    {
        _cancellation?.Cancel();
        CommandManager.InvalidateRequerySuggested();
    }

    private void End()
    {
        _cancellation = null;
        Activity = Activity.None;
    }

    private void ShowStatus(string text, StatusKind kind = StatusKind.Neutral)
    {
        StatusKind = kind;
        StatusText = text;
    }
}
