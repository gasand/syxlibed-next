using NAudio.Midi;

namespace SyxLibEd.Next.Midi;

/// <summary>
/// Lists the installed MIDI ports. On a machine without ports the lists are simply empty.
/// </summary>
public static class MidiPorts
{
    public static IReadOnlyList<MidiPort> GetOutputPorts()
    {
        var ports = new List<MidiPort>();
        for (int index = 0; index < MidiOut.NumberOfDevices; index++)
        {
            ports.Add(new MidiPort(index, MidiOut.DeviceInfo(index).ProductName));
        }

        return ports;
    }

    public static IReadOnlyList<MidiPort> GetInputPorts()
    {
        var ports = new List<MidiPort>();
        for (int index = 0; index < MidiIn.NumberOfDevices; index++)
        {
            ports.Add(new MidiPort(index, MidiIn.DeviceInfo(index).ProductName));
        }

        return ports;
    }
}
