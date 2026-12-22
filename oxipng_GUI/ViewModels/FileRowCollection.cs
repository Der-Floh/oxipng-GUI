using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;

using OxipngGui.Models;

namespace OxipngGui.ViewModels;

/// <summary>Notifies the list once per change instead of once per file, which keeps folders with thousands of files quick.</summary>
public sealed class FileRowCollection : ObservableCollection<FileRow>
{
    private readonly Dictionary<string, FileRow> _rowsByPath = new(StringComparer.OrdinalIgnoreCase);

    public int AddFiles(IReadOnlyList<PngFile> files)
    {
        if (files is null)
            throw new ArgumentNullException(nameof(files));

        var countBefore = Count;
        foreach (var file in files)
        {
            if (_rowsByPath.TryGetValue(file.FullPath, out var listed))
                listed.Result = FileResult.Waiting(file);
            else
                Append(new FileRow(file));
        }

        NotifyListChanged();
        return Count - countBefore;
    }

    public void RemoveRows(IReadOnlyCollection<FileRow> rows)
    {
        if (rows is null)
            throw new ArgumentNullException(nameof(rows));

        var removed = new HashSet<FileRow>(rows);
        List<FileRow> kept = [.. Items.Where(row => !removed.Contains(row))];
        Items.Clear();
        _rowsByPath.Clear();
        foreach (var row in kept)
            Append(row);

        NotifyListChanged();
    }

    public void Update(FileResult result)
    {
        if (result is null)
            throw new ArgumentNullException(nameof(result));

        if (_rowsByPath.TryGetValue(result.File.FullPath, out var row))
            row.Result = result;
    }

    protected override void ClearItems()
    {
        _rowsByPath.Clear();
        base.ClearItems();
    }

    private void Append(FileRow row)
    {
        _rowsByPath.Add(row.File.FullPath, row);
        Items.Add(row);
    }

    private void NotifyListChanged()
    {
        OnPropertyChanged(new PropertyChangedEventArgs(nameof(Count)));
        OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
    }
}
