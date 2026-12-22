using OxipngGui.Models;
using OxipngGui.Utils;

namespace OxipngGui.ViewModels;

public sealed class FileRow(PngFile file) : ObservableObject
{
    private FileResult _result = FileResult.Waiting(file ?? throw new ArgumentNullException(nameof(file)));
    private bool _isQueued;

    public PngFile File => _result.File;

    public FileResult Result
    {
        get => _result;
        set
        {
            _result = value ?? throw new ArgumentNullException(nameof(value));
            RaiseAll();
        }
    }

    public bool IsQueued
    {
        get => _isQueued;
        set
        {
            if (Set(ref _isQueued, value))
                Raise(nameof(StatusText));
        }
    }

    public string RelativePath => File.RelativeOutputPath;

    public string Name => Path.GetFileName(RelativePath);

    public string Folder => RelativePath.Substring(0, RelativePath.Length - Name.Length);

    public string OriginalSize => ByteSize.Format(_result.OriginalSize);

    public string OptimizedSize => _result.OptimizedSize is long optimizedSize ? ByteSize.Format(optimizedSize) : string.Empty;

    public string Saved => _result is { IsFinished: true, OriginalSize: > 0 } ? ((double)_result.SavedBytes / _result.OriginalSize).ToString("P1") : string.Empty;

    public FileStatus Status => _result.Status;

    public string StatusText => _result.Status switch
    {
        FileStatus.Waiting => IsQueued ? "Queued" : "Ready to optimize",
        FileStatus.Optimizing => "Optimizing...",
        FileStatus.Optimized => "Optimized",
        FileStatus.AlreadyOptimized => "Already optimized",
        FileStatus.Failed => $"Failed: {_result.Error}",
        FileStatus.Stopped => "Stopped",
        _ => throw new NotSupportedException($"Unsupported file status: {_result.Status}"),
    };

    public string ToolTip => _result.Error is null ? File.FullPath : File.FullPath + Environment.NewLine + _result.Error;

    public override string ToString() => RelativePath;
}
