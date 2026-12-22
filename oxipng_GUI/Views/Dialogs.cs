using System.Windows;

using OxipngGui.Models;
using OxipngGui.Utils;
using OxipngGui.ViewModels;

namespace OxipngGui.Views;

internal sealed class Dialogs(Window owner) : IDialogs
{
    private const string PngFileFilter = "PNG images (*.png; *.apng)|*.png;*.apng|All files (*.*)|*.*";
    private const string VcRedistDownloadUrl = "https://aka.ms/vc14/vc_redist.x64.exe";

    public IReadOnlyList<string> SelectPngFiles(string initialFolder) => IOHelper.SelectFiles(owner, "Add PNG files", PngFileFilter, initialFolder);

    public string? SelectFolderToAdd(string initialFolder) => IOHelper.SelectFolder(owner, "Add a folder with PNG files (subfolders included)", initialFolder);

    public string? SelectOutputFolder(string initialFolder) => IOHelper.SelectFolder(owner, "Select the folder for the optimized files", initialFolder);

    public void ShowAbout(AboutInfo aboutInfo) => new AboutWindow(aboutInfo) { Owner = owner }.ShowDialog();

    public void WarnAboutFailures(int failedCount) => MessageDialog.Show(owner, new Message(
        MessageKind.Warning,
        "Finished with errors",
        $"{(failedCount == 1 ? "1 file" : $"{failedCount:N0} files")} couldn't be optimized. The Status column shows why."));

    public void ShowOxipngUnavailable(string message) => MessageDialog.Show(owner, new Message(MessageKind.Error, "oxipng couldn't be started", message));

    public void OfferRuntimeDownload(string message)
    {
        var question = new Message(
            MessageKind.Warning,
            "Visual C++ Runtime missing",
            message + " Download it from Microsoft now? Once it's installed, click Optimize again.",
            AcceptText: "Download",
            DeclineText: "Not now");
        if (MessageDialog.Ask(owner, question))
            IOHelper.OpenUrl(VcRedistDownloadUrl);
    }

    public bool ConfirmStopAndClose() => MessageDialog.Ask(owner, new Message(
        MessageKind.Warning,
        "Still working",
        "Files are still being optimized. If you stop now, every file that isn't finished stays as it was.",
        AcceptText: "Stop and close",
        DeclineText: "Keep running",
        IsDeclineDefault: true));
}
