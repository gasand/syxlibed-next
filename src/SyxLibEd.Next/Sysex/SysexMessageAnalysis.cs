namespace SyxLibEd.Next.Sysex;

/// <summary>
/// What can be understood about a single F0 ... F7 message.
/// </summary>
/// <param name="Manufacturer">Null when there is no readable Manufacturer ID after F0.</param>
/// <param name="IdentityReply">Set only if the message is the reply to an Identity Request.</param>
public sealed record SysexMessageAnalysis(
    int Length,
    bool IsComplete,
    ManufacturerId? Manufacturer,
    ChecksumStatus RolandChecksumStatus,
    IdentityReply? IdentityReply);
