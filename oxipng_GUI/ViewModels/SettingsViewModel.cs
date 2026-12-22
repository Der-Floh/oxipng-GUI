using System.Runtime.CompilerServices;

using OxipngGui.Models;
using OxipngGui.Services;

namespace OxipngGui.ViewModels;

public sealed class SettingsViewModel : ObservableObject
{
    private static readonly string[] LevelDescriptions =
    [
        "0 – fastest",
        "1 – fast",
        "2 – default",
        "3 – better",
        "4 – strong",
        "5 – stronger",
        "6 – maximum",
    ];

    private readonly ExtraOxipngOptions _extraOptions;
    private readonly bool _forceWrite;

    public SettingsViewModel(UserSettings settings)
    {
        if (settings is null)
            throw new ArgumentNullException(nameof(settings));

        var options = settings.Options;
        Level = options.Level;
        Metadata = options.Metadata;
        UseZopfli = options.UseZopfli;
        OptimizeAlpha = options.OptimizeAlpha;
        KeepFileDates = options.KeepFileDates;
        Interlace = options.Interlace;
        TimeoutSeconds = options.TimeoutSeconds;
        FixChecksums = options.FixChecksums;
        ReduceTo8Bit = options.ReduceTo8Bit;
        OutputFolder = settings.OutputFolder;
        SaveToFolder = settings.SaveToFolder && settings.OutputFolder.Length > 0;
        ShowAdvanced = settings.ShowAdvanced;
        LastBrowseFolder = settings.LastBrowseFolder;
        _extraOptions = options.Extra;
        _forceWrite = options.ForceWrite;
        CommandLineFlags = string.Join(" ", OxipngArguments.CommandLineFlags(options));
    }

    public event Action? Changed;

    public static IReadOnlyList<Choice<MetadataMode>> MetadataChoices { get; } =
    [
        new(MetadataMode.Keep, "Keep all"),
        new(MetadataMode.StripSafe, "Strip safely"),
        new(MetadataMode.StripAll, "Strip all"),
    ];

    public static IReadOnlyList<Choice<InterlaceMode>> InterlaceChoices { get; } =
    [
        new(InterlaceMode.Remove, "Remove (default)"),
        new(InterlaceMode.Keep, "Keep"),
        new(InterlaceMode.Add, "Add (Adam7)"),
    ];

    public int Level
    {
        get;
        set
        {
            ChangeSetting(ref field, value);
            Raise(nameof(LevelDescription));
        }
    }

    public string LevelDescription => LevelDescriptions[Level];

    public MetadataMode Metadata { get; set => ChangeSetting(ref field, value); }

    public bool UseZopfli { get; set => ChangeSetting(ref field, value); }

    public bool OptimizeAlpha { get; set => ChangeSetting(ref field, value); }

    public bool KeepFileDates { get; set => ChangeSetting(ref field, value); }

    public InterlaceMode Interlace { get; set => ChangeSetting(ref field, value); }

    public int TimeoutSeconds { get; set => ChangeSetting(ref field, value); }

    public bool FixChecksums { get; set => ChangeSetting(ref field, value); }

    public bool ReduceTo8Bit { get; set => ChangeSetting(ref field, value); }

    public bool SaveToFolder
    {
        get;
        set
        {
            ChangeSetting(ref field, value);
            Raise(nameof(OverwriteOriginals));
        }
    }

    public bool OverwriteOriginals
    {
        get => !SaveToFolder;
        set => SaveToFolder = !value;
    }

    public string OutputFolder { get; set => ChangeSetting(ref field, value); }

    public bool ShowAdvanced { get; set => ChangeSetting(ref field, value); }

    public string LastBrowseFolder { get; set => ChangeSetting(ref field, value); }

    public string CommandLineFlags { get; }

    public bool CanChangeMetadata => !_extraOptions.ControlsMetadata;

    public bool CanChangeZopfli => _extraOptions.RequiredZopfli is null;

    public UserSettings ToUserSettings() => new(
        new OptimizationOptions(
            level: Level,
            metadata: Metadata,
            useZopfli: UseZopfli,
            optimizeAlpha: OptimizeAlpha,
            keepFileDates: KeepFileDates,
            interlace: Interlace,
            timeoutSeconds: TimeoutSeconds,
            fixChecksums: FixChecksums,
            reduceTo8Bit: ReduceTo8Bit,
            extra: _extraOptions,
            forceWrite: _forceWrite),
        saveToFolder: SaveToFolder,
        outputFolder: OutputFolder,
        showAdvanced: ShowAdvanced,
        lastBrowseFolder: LastBrowseFolder);

    private void ChangeSetting<T>(ref T field, T value, [CallerMemberName] string propertyName = "")
    {
        if (Set(ref field, value, propertyName))
            Changed?.Invoke();
    }
}
