using System.Diagnostics;

using OxipngGui.Models;
using OxipngGui.Services;
using OxipngGui.Utils;

namespace OxipngGui.ViewModels;

internal sealed class RunProgress(int fileCount, IBatchEstimator estimator)
{
    private readonly Stopwatch _watch = Stopwatch.StartNew();
    private string _time = string.Empty;

    public BatchSummary Summary { get; private set; } = BatchSummary.Empty;

    public double Fraction { get; private set; }

    public void Add(FileResult result) => Summary = Summary.Add(result);

    public void Refresh()
    {
        var estimate = estimator.Estimate();
        var fraction = estimate?.CompletedFraction ?? (double)Summary.Done / fileCount;
        Fraction = Math.Max(Fraction, Math.Min(1, fraction));
        _time = estimate is null
            ? $" · {DurationText.Clock(_watch.Elapsed)} elapsed"
            : $" · {DurationText.Approximate(estimate.Remaining)} left";
    }

    public override string ToString() => $"{Summary.Done:N0} / {fileCount:N0} files{_time} · {StatusTexts.Saved(Summary)}";
}
