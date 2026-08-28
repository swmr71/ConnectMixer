namespace ConnectMixer.Core.Model;

public sealed class BusState
{
    public string? DeviceId { get; set; }
    public string Label { get; set; } = string.Empty;
    public float GainDb { get; set; }
    public bool Mute { get; set; }
}
