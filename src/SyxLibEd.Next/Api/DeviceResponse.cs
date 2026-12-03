namespace SyxLibEd.Next.Api;

/// <summary>
/// A device of the catalog (GET /api/v1/devices). Only the fields this program uses are here.
/// </summary>
public sealed record DeviceResponse(int Id, string Name, ManufacturerReference Manufacturer, string? Type, int PublicSysexCount);
