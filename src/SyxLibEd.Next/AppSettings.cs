using System.Text.Json;

namespace SyxLibEd.Next;

/// <summary>
/// Settings read from appsettings.json next to the executable.
/// </summary>
public sealed class AppSettings
{
    public const string FileName = "appsettings.json";

    private const string DefaultSiteAddress = "https://www.sysexdb.com";
    private const string DefaultClientId = "syxlibed-next";
    private const int DefaultDelayBetweenMessagesInMilliseconds = 50;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    public string SiteAddress { get; init; } = DefaultSiteAddress;

    public string ClientId { get; init; } = DefaultClientId;

    public int DelayBetweenMessagesInMilliseconds { get; init; } = DefaultDelayBetweenMessagesInMilliseconds;

    /// <summary>
    /// With the trailing slash, relative addresses ("api/v1/devices") are appended to the site
    /// address instead of replacing its last segment.
    /// </summary>
    public Uri SiteUri => new(SiteAddress.TrimEnd('/') + "/");

    /// <summary>
    /// Synchronous on purpose: it runs in Main, which must stay synchronous because WinForms
    /// needs an STA thread, before any window exists.
    /// </summary>
    /// <exception cref="JsonException">The file exists but is not valid JSON.</exception>
    /// <exception cref="InvalidDataException">SiteAddress is not an absolute address.</exception>
    public static AppSettings Load(string directory)
    {
        string path = Path.Combine(directory, FileName);
        if (!File.Exists(path))
        {
            return new AppSettings();
        }

        string json = File.ReadAllText(path);
        AppSettings settings = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions) ?? new AppSettings();
        if (!Uri.TryCreate(settings.SiteAddress, UriKind.Absolute, out _))
        {
            throw new InvalidDataException($"SiteAddress \"{settings.SiteAddress}\" is not a valid web address.");
        }

        return settings;
    }
}
