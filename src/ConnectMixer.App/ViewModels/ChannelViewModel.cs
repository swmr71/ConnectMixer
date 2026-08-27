using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using ConnectMixer.App.Audio;
using ConnectMixer.Core.Dsp;
using ConnectMixer.Core.Model;

namespace ConnectMixer.App.ViewModels;

public sealed partial class ChannelViewModel : ObservableObject
{
    private readonly ChannelState _state;
    private readonly MainViewModel _owner;

    [ObservableProperty] private AudioDeviceInfo? _selectedDevice;
    [ObservableProperty] private float _peakLevel;
    [ObservableProperty] private float _gainReductionDb;
    [ObservableProperty] private string? _errorMessage;

    public ChannelViewModel(int index, ChannelState state, MainViewModel owner)
    {
        Index = index;
        _state = state;
        _owner = owner;
        Sends = [.. Enumerable.Range(0, owner.Engine.BusCount).Select(bus => new SendViewModel(index, bus, owner))];
    }

    public int Index { get; }
    public string Label => _state.Label;
    public ObservableCollection<AudioDeviceInfo> AvailableDevices => _owner.CaptureDevices;
    public IReadOnlyList<SendViewModel> Sends { get; }

    public float GainDb
    {
        get => _state.GainDb;
        set { if (SetProperty(_state.GainDb, value, _state, (s, v) => s.GainDb = v)) { } }
    }

    public bool Mute
    {
        get => _state.Mute;
        set { if (SetProperty(_state.Mute, value, _state, (s, v) => s.Mute = v)) { } }
    }

    public bool Solo
    {
        get => _state.Solo;
        set { if (SetProperty(_state.Solo, value, _state, (s, v) => s.Solo = v)) { } }
    }

    public bool CompressorEnabled
    {
        get => _state.CompressorEnabled;
        set { if (SetProperty(_state.CompressorEnabled, value, _state, (s, v) => s.CompressorEnabled = v)) { } }
    }

    public float ThresholdDb
    {
        get => _state.Compressor.ThresholdDb;
        set => UpdateCompressor(_state.Compressor with { ThresholdDb = value });
    }

    public float Ratio
    {
        get => _state.Compressor.Ratio;
        set => UpdateCompressor(_state.Compressor with { Ratio = value });
    }

    public float AttackMs
    {
        get => _state.Compressor.AttackMs;
        set => UpdateCompressor(_state.Compressor with { AttackMs = value });
    }

    public float ReleaseMs
    {
        get => _state.Compressor.ReleaseMs;
        set => UpdateCompressor(_state.Compressor with { ReleaseMs = value });
    }

    public float MakeupGainDb
    {
        get => _state.Compressor.MakeupGainDb;
        set => UpdateCompressor(_state.Compressor with { MakeupGainDb = value });
    }

    public void ApplyCompressorPreset(CompressorSettings settings) => UpdateCompressor(settings);

    /// <summary>プリセット読込などでモデル側が差し替わった後に UI を再同期する。</summary>
    public void RefreshFromState()
    {
        SelectedDevice = AvailableDevices.FirstOrDefault(d => d.Id == _state.DeviceId);
        OnPropertyChanged(string.Empty);
        foreach (var send in Sends)
        {
            send.Refresh();
        }
    }

    partial void OnSelectedDeviceChanged(AudioDeviceInfo? value)
    {
        ErrorMessage = null;
        _owner.ChangeInputDevice(Index, value?.Id);
    }

    private void UpdateCompressor(CompressorSettings settings)
    {
        _state.Compressor = settings;
        _owner.Engine.SyncCompressorSettings();
        OnPropertyChanged(nameof(ThresholdDb));
        OnPropertyChanged(nameof(Ratio));
        OnPropertyChanged(nameof(AttackMs));
        OnPropertyChanged(nameof(ReleaseMs));
        OnPropertyChanged(nameof(MakeupGainDb));
    }
}
