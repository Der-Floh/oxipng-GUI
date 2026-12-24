using OxipngGui.Models;

namespace OxipngGui.Services;

/// <summary>
/// The settings for a launch with oxipng options on the command line. They're applied on top of the saved settings
/// and nothing is saved, so the next normal start looks as before. The update check isn't an oxipng option, so
/// turning it on or off is saved as always.
/// </summary>
public sealed class LaunchSettingsStore(ISettingsStore savedSettings, LaunchArguments launch) : ISettingsStore
{
    private readonly ISettingsStore _savedSettings = savedSettings ?? throw new ArgumentNullException(nameof(savedSettings));
    private readonly LaunchArguments _launch = launch ?? throw new ArgumentNullException(nameof(launch));

    public bool CheckForUpdates
    {
        get => _savedSettings.CheckForUpdates;
        set => _savedSettings.CheckForUpdates = value;
    }

    public UserSettings Load() => _launch.ApplyTo(_savedSettings.Load());

    public void Save(UserSettings settings) { }
}
