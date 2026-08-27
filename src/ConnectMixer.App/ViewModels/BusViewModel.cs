using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using ConnectMixer.App.Audio;
using ConnectMixer.Core.Model;

namespace ConnectMixer.App.ViewModels;

public sealed partial class BusViewModel : ObservableObject
{
    private readonly BusState _state;
    private readonly MainViewModel _owner;

    [ObservableProperty] private AudioDeviceInfo? _selectedDevice;
    [ObservableProperty] private float _peakLevel;
    [ObservableProperty] private string? _errorMessage;

    public BusViewModel(int index, BusState state, MainViewModel owner)
    {
        Index = index;
        _state = state;
        _owner = owner;
    }

    public int Index { get; }
    public string Label => _state.Label;
    public ObservableCollection<AudioDeviceInfo> AvailableDevices => _owner.RenderDevices;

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

    public void RefreshFromState()
    {
        SelectedDevice = AvailableDevices.FirstOrDefault(d => d.Id == _state.DeviceId);
        OnPropertyChanged(string.Empty);
    }

    partial void OnSelectedDeviceChanged(AudioDeviceInfo? value)
    {
        ErrorMessage = null;
        _owner.ChangeOutputDevice(Index, value?.Id);
    }
}
