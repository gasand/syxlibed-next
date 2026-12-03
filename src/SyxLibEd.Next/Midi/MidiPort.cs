namespace SyxLibEd.Next.Midi;

/// <summary>
/// A Windows MIDI port: the number NAudio opens it with and the name the user sees.
/// </summary>
public sealed record MidiPort(int Index, string Name)
{
    // ComboBoxes show ToString(): the user must see the name only.
    public override string ToString()
    {
        return Name;
    }
}
