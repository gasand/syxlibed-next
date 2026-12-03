namespace SyxLibEd.Next.Api;

/// <summary>
/// A SysEx file in the API lists (metadata, without the bytes). Only the fields this program uses are here.
/// </summary>
public sealed record SysexMessageResponse(
    int Id,
    DeviceReference Device,
    SysexTypeResponse? Type,
    string? Description,
    DateTimeOffset? UploadedOn,
    int DownloadCount,
    bool IsPrivate);
