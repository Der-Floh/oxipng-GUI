using OxipngGui.Models;
using OxipngGui.Services;

namespace OxipngGui.ViewModels;

public sealed class AboutViewModel(AboutInfo info, ISettingsStore settingsStore) : ObservableObject
{
    private readonly ISettingsStore _settingsStore = settingsStore ?? throw new ArgumentNullException(nameof(settingsStore));

    public AboutInfo Info { get; } = info ?? throw new ArgumentNullException(nameof(info));

    public bool CheckForUpdates
    {
        get => _settingsStore.CheckForUpdates;
        set => _settingsStore.CheckForUpdates = value;
    }
}
