namespace ConnectMixer.Core.Routing;

/// <summary>入力ch × 出力バスの送出ゲイン行列。現状は ON/OFF だがセル単位ゲインに拡張可能。</summary>
public sealed class RoutingMatrix
{
    private readonly float[,] _sendGains;

    public RoutingMatrix(int inputCount = MixerConstants.InputChannelCount, int busCount = MixerConstants.OutputBusCount)
    {
        InputCount = inputCount;
        BusCount = busCount;
        _sendGains = new float[inputCount, busCount];
    }

    public int InputCount { get; }
    public int BusCount { get; }

    public bool IsRouted(int input, int bus) => GetSendGain(input, bus) > 0f;

    public void SetRouted(int input, int bus, bool routed) => SetSendGain(input, bus, routed ? 1f : 0f);

    public void Toggle(int input, int bus) => SetRouted(input, bus, !IsRouted(input, bus));

    public float GetSendGain(int input, int bus)
    {
        Validate(input, bus);
        return _sendGains[input, bus];
    }

    public void SetSendGain(int input, int bus, float gain)
    {
        Validate(input, bus);
        _sendGains[input, bus] = Math.Clamp(gain, 0f, 4f);
    }

    public void Clear() => Array.Clear(_sendGains);

    public bool[][] ToJagged()
    {
        var result = new bool[InputCount][];
        for (int i = 0; i < InputCount; i++)
        {
            result[i] = new bool[BusCount];
            for (int b = 0; b < BusCount; b++)
            {
                result[i][b] = IsRouted(i, b);
            }
        }
        return result;
    }

    public void LoadFrom(bool[][]? jagged)
    {
        Clear();
        if (jagged is null) return;
        for (int i = 0; i < Math.Min(InputCount, jagged.Length); i++)
        {
            var row = jagged[i];
            if (row is null) continue;
            for (int b = 0; b < Math.Min(BusCount, row.Length); b++)
            {
                SetRouted(i, b, row[b]);
            }
        }
    }

    private void Validate(int input, int bus)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(input);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(input, InputCount);
        ArgumentOutOfRangeException.ThrowIfNegative(bus);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(bus, BusCount);
    }
}
