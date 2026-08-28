using ConnectMixer.Core;
using NAudio.CoreAudioApi;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace ConnectMixer.App.Audio;

/// <summary>1本のキャプチャデバイスを 48kHz モノラル float の pull ソースとして提供する。</summary>
public sealed class InputChannelCapture : IDisposable
{
    private readonly WasapiCapture _capture;
    private readonly BufferedWaveProvider _buffer;
    private readonly ISampleProvider _output;
    private bool _disposed;

    private InputChannelCapture(WasapiCapture capture, BufferedWaveProvider buffer, ISampleProvider output)
    {
        _capture = capture;
        _buffer = buffer;
        _output = output;
    }

    public string? ErrorMessage { get; private set; }

    /// <summary>デバイス切断などでキャプチャが止まったときに通知する。</summary>
    public event EventHandler<string>? Stopped;

    public static InputChannelCapture Start(MMDevice device)
    {
        var capture = new WasapiCapture(device) { ShareMode = AudioClientShareMode.Shared };

        var buffer = new BufferedWaveProvider(capture.WaveFormat)
        {
            BufferDuration = TimeSpan.FromMilliseconds(500),
            DiscardOnBufferOverflow = true,
            ReadFully = true,
        };

        ISampleProvider chain = buffer.ToSampleProvider();
        if (chain.WaveFormat.Channels > 1)
        {
            chain = new StereoToMonoSampleProvider(chain) { LeftVolume = 0.5f, RightVolume = 0.5f };
        }
        if (chain.WaveFormat.SampleRate != MixerConstants.SampleRate)
        {
            chain = new WdlResamplingSampleProvider(chain, MixerConstants.SampleRate);
        }

        var instance = new InputChannelCapture(capture, buffer, chain);
        capture.DataAvailable += instance.OnDataAvailable;
        capture.RecordingStopped += instance.OnRecordingStopped;
        capture.StartRecording();
        return instance;
    }

    /// <summary>48kHz モノラルで sampleCount ぶん読み出す。データ不足時は無音で埋まる。</summary>
    public void Read(float[] destination, int sampleCount)
    {
        if (_disposed)
        {
            Array.Clear(destination, 0, sampleCount);
            return;
        }

        int read = _output.Read(destination, 0, sampleCount);
        if (read < sampleCount)
        {
            Array.Clear(destination, read, sampleCount - read);
        }
    }

    private void OnDataAvailable(object? sender, WaveInEventArgs e)
    {
        if (_disposed) return;
        try
        {
            _buffer.AddSamples(e.Buffer, 0, e.BytesRecorded);
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    private void OnRecordingStopped(object? sender, StoppedEventArgs e)
    {
        if (_disposed) return;

        ErrorMessage = e.Exception?.Message ?? "キャプチャが停止しました（デバイス切断の可能性）";
        Stopped?.Invoke(this, ErrorMessage);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        _capture.DataAvailable -= OnDataAvailable;
        _capture.RecordingStopped -= OnRecordingStopped;
        try
        {
            _capture.StopRecording();
        }
        catch (Exception)
        {
            // デバイスが既に切断されている場合は停止に失敗するが、破棄は続行する。
        }
        _capture.Dispose();
    }
}
