using ConnectMixer.Core.Dsp;

namespace ConnectMixer.Core.Model;

public sealed class ChannelState
{
    public string? DeviceId { get; set; }
    public string Label { get; set; } = string.Empty;
    public float GainDb { get; set; }
    public bool Mute { get; set; }
    public bool Solo { get; set; }
    public bool CompressorEnabled { get; set; } = true;
    public CompressorSettings Compressor { get; set; } = CompressorSettings.Gekitsuyo;
}
