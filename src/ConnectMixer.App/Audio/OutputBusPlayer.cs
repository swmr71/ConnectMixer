using ConnectMixer.Core;
using NAudio.CoreAudioApi;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace ConnectMixer.App.Audio;

/// <summary>ミキサーが書き込んだバス出力を 1 台のレンダーデバイスへ流す。</summary>
public sealed class OutputBusPlayer : IDisposable
{
    // Bluetooth（HFP/A2DP）は無線区間のバッファリングがあるため、有線相当の
    // 20ms 目標では書き込みが追い付かずアンダーランして音がプチプチ切れる。
    // 実測でクラックリングが出たため、無線デバイスも安定する値まで引き上げている。
    private const int LatencyMs = 100;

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
            BufferDuration = TimeSpan.FromMilliseconds(500),
            DiscardOnBufferOverflow = true,
            ReadFully = true,
        };

        ISampleProvider chain = new MonoToStereoSampleProvider(buffer.ToSampleProvider());

        var output = new WasapiOut(device, AudioClientShareMode.Shared, useEventSync: true, LatencyMs);
        output.Init(chain);

        var instance = new OutputBusPlayer(output, buffer);
        output.PlaybackStopped += instance.OnPlaybackStopped;
        output.Play();
        return instance;
    }

    /// <summary>デバイス切断などで再生が止まったときに通知する。</summary>
    public event EventHandler<string>? Stopped;

    /// <summary>バッファ済みの再生待ち時間。ミックススレッドの供給ペース調整に使う。</summary>
    public TimeSpan BufferedDuration => _disposed ? TimeSpan.Zero : _buffer.BufferedDuration;

    public void Write(float[] samples, int sampleCount)
    {
        if (_disposed) return;

        Buffer.BlockCopy(samples, 0, _transferBuffer, 0, sampleCount * sizeof(float));
        _buffer.AddSamples(_transferBuffer, 0, sampleCount * sizeof(float));
    }

    private void OnPlaybackStopped(object? sender, StoppedEventArgs e)
    {
        if (_disposed) return;

        Stopped?.Invoke(this, e.Exception?.Message ?? "再生が停止しました（デバイス切断の可能性）");
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        _output.PlaybackStopped -= OnPlaybackStopped;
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
