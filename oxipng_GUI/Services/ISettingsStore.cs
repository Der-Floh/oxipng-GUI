using OxipngGui.Models;

namespace OxipngGui.Services;

public interface ISettingsStore
{
    bool CheckForUpdates { get; set; }

    UserSettings Load();

    void Save(UserSettings settings);
}
