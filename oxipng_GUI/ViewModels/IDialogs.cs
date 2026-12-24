namespace OxipngGui.ViewModels;

public interface IDialogs
{
    IReadOnlyList<string> SelectPngFiles(string initialFolder);

    string? SelectFolderToAdd(string initialFolder);

    string? SelectOutputFolder(string initialFolder);

    void ShowAbout(AboutViewModel about);

    void WarnAboutFailures(int failedCount);

    void ShowOxipngUnavailable(string message);

    void OfferRuntimeDownload(string message);

    bool ConfirmStopAndClose();
}
