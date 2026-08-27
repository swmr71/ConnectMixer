using ConnectMixer.Core;
using NAudio.CoreAudioApi;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace ConnectMixer.App.Audio;

/// <summary>ミキサーが書き込んだバス出力を 1 台のレンダーデバイスへ流す。</summary>
public sealed class OutputBusPlayer : IDisposable
{
    private const int LatencyMs = 40;

    private readonly WasapiOut _output;
    private readonly BufferedWaveProvider _buffer;
    private readonly byte[] _transferBuffer;
    private bool _disposed;

    private OutputBusPlayer(WasapiOut output, BufferedWaveProvider buffer)
    {
        _output = output;
        _buffer = buffer;
        _transferBuffer = new byte[MixerConstants.SampleRate * sizeof(float)];
    }

    public static OutputBusPlayer Start(MMDevice device)
    {
        var format = WaveFormat.CreateIeeeFloatWaveFormat(MixerConstants.SampleRate, 1);
        var buffer = new BufferedWaveProvider(format)
        {
            BufferDuration = TimeSpan.FromMilliseconds(400),
            DiscardOnBufferOverflow = true,
            ReadFully = true,
        };

        ISampleProvider chain = new MonoToStereoSampleProvider(buffer.ToSampleProvider());

        var output = new WasapiOut(device, AudioClientShareMode.Shared, useEventSync: true, LatencyMs);
        output.Init(chain);
        output.Play();
        return new OutputBusPlayer(output, buffer);
    }

    /// <summary>バッファ済みの再生待ち時間。ミックススレッドの供給ペース調整に使う。</summary>
    public TimeSpan BufferedDuration => _disposed ? TimeSpan.Zero : _buffer.BufferedDuration;

    public void Write(float[] samples, int sampleCount)
    {
        if (_disposed) return;

        Buffer.BlockCopy(samples, 0, _transferBuffer, 0, sampleCount * sizeof(float));
        _buffer.AddSamples(_transferBuffer, 0, sampleCount * sizeof(float));
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        try
        {
            _output.Stop();
        }
        catch (Exception)
        {
            // 切断済みデバイスの停止失敗は無視して破棄を続行する。
        }
        _output.Dispose();
    }
}
