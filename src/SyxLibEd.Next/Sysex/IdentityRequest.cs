namespace SyxLibEd.Next.Sysex;

/// <summary>
/// Universal Identity Request: F0 7E 7F 06 01 F7. Device ID 7F because we do not know which
/// device ID the instrument is set to: this way every instrument answers.
/// </summary>
public static class IdentityRequest
{
    public static byte[] CreateMessage()
    {
        return
        [
            MidiBytes.SysexStart,
            MidiBytes.UniversalNonRealTime,
            MidiBytes.AllDevices,
            MidiBytes.GeneralInformation,
            MidiBytes.IdentityRequestSubId,
            MidiBytes.SysexEnd,
        ];
    }
}
