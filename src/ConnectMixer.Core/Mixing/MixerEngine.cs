using ConnectMixer.Core.Dsp;
using ConnectMixer.Core.Model;
using ConnectMixer.Core.Routing;

namespace ConnectMixer.Core.Mixing;

/// <summary>入力ch → コンプ → ルーティング行列 → 出力バスのミキシング本体。</summary>
public sealed class MixerEngine
{
    private readonly Compressor[] _compressors;
    private readonly float[] _inputPeaks;
    private readonly float[] _busPeaks;
    private float[] _scratch = new float[1024];

    public MixerEngine(int sampleRate = MixerConstants.SampleRate,
                       int inputCount = MixerConstants.InputChannelCount,
                       int busCount = MixerConstants.OutputBusCount)
    {
        SampleRate = sampleRate;
        InputCount = inputCount;
        BusCount = busCount;
        Routing = new RoutingMatrix(inputCount, busCount);

        Channels = new ChannelState[inputCount];
        _compressors = new Compressor[inputCount];
        _inputPeaks = new float[inputCount];
        for (int i = 0; i < inputCount; i++)
        {
            Channels[i] = new ChannelState { Label = $"In {i + 1}" };
            _compressors[i] = new Compressor(sampleRate);
        }

        Buses = new BusState[busCount];
        _busPeaks = new float[busCount];
        for (int b = 0; b < busCount; b++)
        {
            Buses[b] = new BusState { Label = $"Bus {(char)('A' + b)}" };
        }
    }

    public int SampleRate { get; }
    public int InputCount { get; }
    public int BusCount { get; }
    public ChannelState[] Channels { get; }
    public BusState[] Buses { get; }
    public RoutingMatrix Routing { get; }

    public float GetInputPeak(int channel) => _inputPeaks[channel];
    public float GetBusPeak(int bus) => _busPeaks[bus];
    public float GetGainReductionDb(int channel) => _compressors[channel].GainReductionDb;

    /// <summary>コンプ設定を DSP 側へ反映する。GUI からパラメータを変更した後に呼ぶ。</summary>
    public void SyncCompressorSettings()
    {
        for (int i = 0; i < InputCount; i++)
        {
            _compressors[i].Settings = Channels[i].Compressor;
        }
    }

    /// <param name="inputs">入力ch数ぶんのモノラルバッファ。null の要素は無音として扱う。</param>
    /// <param name="outputs">出力バス数ぶんのモノラルバッファ。呼び出しごとに上書きされる。</param>
    public void ProcessBlock(IReadOnlyList<float[]?> inputs, IReadOnlyList<float[]> outputs, int sampleCount)
    {
        foreach (var output in outputs)
        {
            Array.Clear(output, 0, sampleCount);
        }
        Array.Clear(_busPeaks);

        if (_scratch.Length < sampleCount)
        {
            _scratch = new float[sampleCount];
        }

        bool anySolo = false;
        for (int i = 0; i < InputCount; i++)
        {
            if (Channels[i].Solo) { anySolo = true; break; }
        }

        for (int i = 0; i < InputCount; i++)
        {
            var channel = Channels[i];
            var source = i < inputs.Count ? inputs[i] : null;
            if (source is null)
            {
                _inputPeaks[i] = 0f;
                continue;
            }

            float channelGain = channel.Mute || (anySolo && !channel.Solo)
                ? 0f
                : Compressor.DbToLinear(channel.GainDb);

            var block = _scratch.AsSpan(0, sampleCount);
            float peak = 0f;
            for (int n = 0; n < sampleCount; n++)
            {
                float sample = source[n];
                float magnitude = MathF.Abs(sample);
                if (magnitude > peak) peak = magnitude;
                block[n] = sample * channelGain;
            }
            _inputPeaks[i] = peak;

            if (channel.CompressorEnabled)
            {
                _compressors[i].Process(block);
            }
            else
            {
                _compressors[i].Reset();
            }

            for (int b = 0; b < BusCount; b++)
            {
                float send = Routing.GetSendGain(i, b);
                if (send <= 0f) continue;

                var destination = outputs[b];
                for (int n = 0; n < sampleCount; n++)
                {
                    destination[n] += block[n] * send;
                }
            }
        }

        for (int b = 0; b < BusCount; b++)
        {
            var bus = Buses[b];
            float busGain = bus.Mute ? 0f : Compressor.DbToLinear(bus.GainDb);
            var destination = outputs[b];
            float peak = 0f;
            for (int n = 0; n < sampleCount; n++)
            {
                float sample = Math.Clamp(destination[n] * busGain, -1f, 1f);
                destination[n] = sample;
                float magnitude = MathF.Abs(sample);
                if (magnitude > peak) peak = magnitude;
            }
            _busPeaks[b] = peak;
        }
    }

    public MixerPreset CapturePreset(string name) => new()
    {
        Name = name,
        Channels = [.. Channels],
        Buses = [.. Buses],
        Routing = Routing.ToJagged(),
    };

    public void ApplyPreset(MixerPreset preset)
    {
        for (int i = 0; i < Math.Min(InputCount, preset.Channels.Count); i++)
        {
            var source = preset.Channels[i];
            var target = Channels[i];
            target.DeviceId = source.DeviceId;
            target.Label = source.Label;
            target.GainDb = source.GainDb;
            target.Mute = source.Mute;
            target.Solo = source.Solo;
            target.CompressorEnabled = source.CompressorEnabled;
            target.Compressor = source.Compressor;
        }

        for (int b = 0; b < Math.Min(BusCount, preset.Buses.Count); b++)
        {
            var source = preset.Buses[b];
            var target = Buses[b];
            target.DeviceId = source.DeviceId;
            target.Label = source.Label;
            target.GainDb = source.GainDb;
            target.Mute = source.Mute;
        }

        Routing.LoadFrom(preset.Routing);
        SyncCompressorSettings();
    }
}
