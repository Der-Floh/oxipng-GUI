using OxipngGui.Models;
using OxipngGui.Utils;

namespace OxipngGui.ViewModels;

internal static class StatusTexts
{
    public const string GetStarted = "Add PNG files to get started.";
    public const string Searching = "Looking for PNG files...";
    public const string SearchStopped = "Stopped looking for PNG files. No files were added.";
    public const string NothingToDo = "All files are already optimized with these settings.";
    public const string OxipngUnavailable = "oxipng couldn't be started.";

    public static string Found(int count) => $"{Searching} {count:N0} found";

    public static string Added(int added, int alreadyListed, int skipped)
    {
        List<string> parts = [added > 0 ? $"Added {Files(added)}." : "No new PNG files."];
        if (alreadyListed > 0)
            parts.Add($"{Files(alreadyListed)} already in the list.");
        if (skipped == 1)
            parts.Add("Skipped 1 item that isn't a PNG file or can't be read.");
        else if (skipped > 1)
            parts.Add($"Skipped {skipped:N0} items that aren't PNG files or can't be read.");

        return string.Join(" ", parts);
    }

    public static string Finished(BatchSummary summary)
    {
        var failed = summary.Failed > 0 ? $", {summary.Failed:N0} failed" : string.Empty;
        return $"Done: {summary.Optimized:N0} optimized, {summary.AlreadyOptimized:N0} already optimized{failed} · {Saved(summary)}";
    }

    public static string Stopped(BatchSummary summary) => $"Stopped after {Files(summary.Done)} · {Saved(summary)}";

    public static string Saved(BatchSummary summary) => $"saved {ByteSize.Format(summary.SavedBytes)} ({summary.SavedRatio:P1})";

    public static string Files(int count) => count == 1 ? "1 file" : $"{count:N0} files";
}
