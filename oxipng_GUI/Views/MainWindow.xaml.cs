using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

using OxipngGui.Controls;
using OxipngGui.Models;
using OxipngGui.ViewModels;

namespace OxipngGui.Views;

public sealed partial class MainWindow : FluentWindow
{
    private const double MinFileColumnWidth = 120;
    private const double SpaceAroundColumns = 18;

    private readonly MainViewModel _viewModel;
    private readonly IDialogs _dialogs;
    private bool _isClosing;

    public MainWindow(Func<IDialogs, MainViewModel> createViewModel, LaunchRequest launch)
    {
        if (createViewModel is null)
            throw new ArgumentNullException(nameof(createViewModel));
        if (launch is null)
            throw new ArgumentNullException(nameof(launch));

        InitializeComponent();
        Width = Math.Min(Width, SystemParameters.WorkArea.Width);
        Height = Math.Min(Height, SystemParameters.WorkArea.Height);

        _dialogs = new Dialogs(this);
        _viewModel = createViewModel(_dialogs);
        _viewModel.SelectedRows = FilesListView.SelectedItems;
        DataContext = _viewModel;
        Loaded += async (_, _) => await _viewModel.OpenAsync(launch);
        Loaded += async (_, _) => await _viewModel.CheckForUpdatesAsync();
    }

    public bool IsOptimizing => _viewModel.IsOptimizing;

    public async Task StopAndCloseAsync()
    {
        _isClosing = true;
        Title += " - Stopping...";
        Mouse.OverrideCursor = Cursors.Wait;
        RootGrid.IsEnabled = false;
        try
        {
            await _viewModel.StopOptimizingAsync();
        }
        finally
        {
            Mouse.OverrideCursor = null;
            // Deferred, since the window may still be handling the previous attempt to close it.
            _ = Dispatcher.BeginInvoke(Close);
        }
    }

    protected override async void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        _viewModel.StopSearch();
        if (!_viewModel.IsOptimizing)
            return;

        e.Cancel = true;
        if (_isClosing)
            return;

        _isClosing = true;
        if (_dialogs.ConfirmStopAndClose())
            await StopAndCloseAsync();
        else
            _isClosing = false;
    }

    private void Window_DragOver(object sender, DragEventArgs e)
    {
        var canDrop = !_viewModel.IsBusy && e.Data.GetDataPresent(DataFormats.FileDrop);
        e.Effects = canDrop ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
        ShowDropHighlight(canDrop);
    }

    private void Window_DragLeave(object sender, DragEventArgs e) => ShowDropHighlight(false);

    private async void Window_Drop(object sender, DragEventArgs e)
    {
        ShowDropHighlight(false);
        if (e.Data.GetData(DataFormats.FileDrop) is string[] paths)
            await _viewModel.AddAsync(paths);
    }

    private void ShowDropHighlight(bool isVisible) => DropHighlight.Visibility = isVisible ? Visibility.Visible : Visibility.Collapsed;

    private void FilesListView_ContextMenuOpening(object sender, ContextMenuEventArgs e) => e.Handled = FilesListView.SelectedItems.Count == 0;

    private void FilesListView_ScrollChanged(object sender, ScrollChangedEventArgs e)
    {
        if (e.ViewportWidthChange != 0)
            FitFileColumn(e.ViewportWidth);
    }

    private void FitFileColumn(double availableWidth)
    {
        var otherColumns = ((GridView)FilesListView.View).Columns.Where(column => column != FileColumn);
        FileColumn.Width = Math.Max(MinFileColumnWidth, availableWidth - SpaceAroundColumns - otherColumns.Sum(column => column.ActualWidth));
    }
}
