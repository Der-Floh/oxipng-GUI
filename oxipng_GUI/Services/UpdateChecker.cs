using System.Net.Http;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;

namespace OxipngGui.Services;

public sealed class UpdateChecker : IUpdateChecker
{
    public const string DownloadPageUrl = "https://github.com/Der-Floh/oxipng-GUI/releases/latest";

    private const string LatestReleaseUrl = "https://api.github.com/repos/Der-Floh/oxipng-GUI/releases/latest";
    private const string UserAgent = "oxipng-GUI";
    private const char TagPrefix = 'v';
    private const char PrereleaseSeparator = '-';
    private const string UploadedState = "uploaded";
    private static readonly Version UnreleasedVersion = new(0, 0, 0);

    private readonly Version _appVersion;
    private readonly bool _isPrerelease;

    public UpdateChecker(string appVersion)
    {
        if (appVersion is null)
            throw new ArgumentNullException(nameof(appVersion));

        var parts = appVersion.Split([PrereleaseSeparator], 2);
        _appVersion = Version.TryParse(parts[0], out var version) ? version : UnreleasedVersion;
        _isPrerelease = parts.Length > 1;
    }

    public async Task<Version?> FindNewerVersionAsync()
    {
        if (_appVersion == UnreleasedVersion)
            return null;

        try
        {
            var release = await GetLatestReleaseAsync();
            return release is { IsDownloadable: true, Version: { } version } && IsNewer(version) ? version : null;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or SerializationException)
        {
            return null;
        }
    }

    private bool IsNewer(Version version) => version > _appVersion || (_isPrerelease && version == _appVersion);

    private static async Task<Release?> GetLatestReleaseAsync()
    {
        using var client = new HttpClient();
        client.DefaultRequestHeaders.UserAgent.ParseAdd(UserAgent);
        using var json = new MemoryStream(await client.GetByteArrayAsync(LatestReleaseUrl));
        return new DataContractJsonSerializer(typeof(Release)).ReadObject(json) as Release;
    }

    [DataContract]
    private sealed class Release
    {
        [DataMember(Name = "tag_name")]
        public string? Tag { get; set; }

        [DataMember(Name = "assets")]
        public Asset[]? Assets { get; set; }

        public Version? Version => Version.TryParse(Tag?.TrimStart(TagPrefix), out var version) ? version : null;

        /// <summary>The exe is only built and uploaded once the release is out, which takes a minute or two.</summary>
        public bool IsDownloadable => Assets?.Any(asset => string.Equals(asset.State, UploadedState, StringComparison.Ordinal)) == true;
    }

    [DataContract]
    private sealed class Asset
    {
        [DataMember(Name = "state")]
        public string? State { get; set; }
    }
}
