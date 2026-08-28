using ConnectMixer.Core.Mixing;

namespace ConnectMixer.App.Audio;

/// <summary>キャプチャ・ミックス・レンダーを束ねる常駐オーディオエンジン。</summary>
public sealed class AudioEngineHost : IDisposable
{
    private const int BlockSize = 256;

    /// この残量を下回ったバスがあればミックスを 1 ブロック進める。
    /// Bluetooth 出力の書き込み余裕を確保するため、有線向けの理論最小値より広めに取っている。
    private static readonly TimeSpan TargetBuffer = TimeSpan.FromMilliseconds(60);

    /// 再生が停滞したバス（デバイス切断など）へ書き続けて遅延が伸びるのを防ぐ上限。
    private static readonly TimeSpan MaxBuffer = TimeSpan.FromMilliseconds(300);

    private readonly AudioDeviceService _devices;
    private readonly InputChannelCapture?[] _captures;
    private readonly OutputBusPlayer?[] _players;
    private readonly float[]?[] _inputBuffers;
    private readonly float[][] _outputBuffers;
    private readonly object _sync = new();

    private CancellationTokenSource? _cancellation;
    private Thread? _mixThread;
    private bool _disposed;

    public AudioEngineHost(MixerEngine engine, AudioDeviceService devices)
    {
        Engine = engine;
        _devices = devices;
        _captures = new InputChannelCapture[engine.InputCount];
        _players = new OutputBusPlayer[engine.BusCount];
        _inputBuffers = new float[]?[engine.InputCount];
        _outputBuffers = [.. Enumerable.Range(0, engine.BusCount).Select(_ => new float[BlockSize])];
    }

    public MixerEngine Engine { get; }

    /// <summary>チャンネル／バスで発生したデバイスエラー。UI での状態表示に使う。</summary>
    public event EventHandler<AudioEngineError>? DeviceFailed;

    public void Start()
    {
        if (_mixThread is not null) return;

        _cancellation = new CancellationTokenSource();
        _mixThread = new Thread(() => RunMixLoop(_cancellation.Token))
        {
            IsBackground = true,
            Name = "ConnectMixer Mix",
            Priority = ThreadPriority.Highest,
        };
        _mixThread.Start();
    }

    public void SetInputDevice(int channel, string? deviceId)
    {
        lock (_sync)
        {
            _captures[channel]?.Dispose();
            _captures[channel] = null;
            _inputBuffers[channel] = null;
            Engine.Channels[channel].DeviceId = deviceId;

            var device = _devices.FindDevice(deviceId);
            if (device is null) return;

            try
            {
                var capture = InputChannelCapture.Start(device);
                capture.Stopped += (_, message) =>
                    DeviceFailed?.Invoke(this, new AudioEngineError(AudioEndpointKind.Input, channel, message));
                _captures[channel] = capture;
                _inputBuffers[channel] = new float[BlockSize];
            }
            catch (Exception ex)
            {
                device.Dispose();
                DeviceFailed?.Invoke(this, new AudioEngineError(AudioEndpointKind.Input, channel, ex.Message));
            }
        }
    }

    public void SetOutputDevice(int bus, string? deviceId)
    {
        lock (_sync)
        {
            _players[bus]?.Dispose();
            _players[bus] = null;
            Engine.Buses[bus].DeviceId = deviceId;

            var device = _devices.FindDevice(deviceId);
            if (device is null) return;

            try
            {
                var player = OutputBusPlayer.Start(device);
                player.Stopped += (_, message) =>
                    DeviceFailed?.Invoke(this, new AudioEngineError(AudioEndpointKind.Output, bus, message));
                _players[bus] = player;
            }
            catch (Exception ex)
            {
                device.Dispose();
                DeviceFailed?.Invoke(this, new AudioEngineError(AudioEndpointKind.Output, bus, ex.Message));
            }
        }
    }

    private void RunMixLoop(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            bool produced;
            lock (_sync)
            {
                produced = MixOneBlock();
            }

            if (!produced)
            {
                // どの出力もバッファに余裕がない（または出力未設定）ので少し待つ。
                Thread.Sleep(2);
            }
        }
    }

    private bool MixOneBlock()
    {
        bool anyHungry = false;
        for (int b = 0; b < _players.Length; b++)
        {
            if (_players[b] is { } player && player.BufferedDuration < TargetBuffer)
            {
                anyHungry = true;
                break;
            }
        }
        if (!anyHungry) return false;

        for (int i = 0; i < _captures.Length; i++)
        {
            var buffer = _inputBuffers[i];
            if (buffer is null) continue;
            _captures[i]?.Read(buffer, BlockSize);
        }

        Engine.ProcessBlock(_inputBuffers, _outputBuffers, BlockSize);

        for (int b = 0; b < _players.Length; b++)
        {
            // 停滞しているバスへは書かない。捨てた分そのバスだけ音が途切れるが、
            // 他のバスの遅延が引きずられて増えるのを避ける。
            if (_players[b] is { } player && player.BufferedDuration < MaxBuffer)
            {
                player.Write(_outputBuffers[b], BlockSize);
            }
        }
        return true;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        _cancellation?.Cancel();
        _mixThread?.Join(TimeSpan.FromSeconds(1));
        _cancellation?.Dispose();

        lock (_sync)
        {
            foreach (var capture in _captures) capture?.Dispose();
            foreach (var player in _players) player?.Dispose();
        }
    }
}

public enum AudioEndpointKind
{
    Input,
    Output,
}

public sealed record AudioEngineError(AudioEndpointKind Kind, int Index, string Message);
