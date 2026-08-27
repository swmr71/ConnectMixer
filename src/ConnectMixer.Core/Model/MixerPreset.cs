namespace ConnectMixer.Core.Model;

public sealed class MixerPreset
{
    public int Version { get; set; } = 1;
    public string Name { get; set; } = "Preset";
    public List<ChannelState> Channels { get; set; } = [];
    public List<BusState> Buses { get; set; } = [];
    public bool[][] Routing { get; set; } = [];
}
