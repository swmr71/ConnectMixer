using System.Collections.ObjectModel;
using System.IO;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ConnectMixer.App.Audio;
using ConnectMixer.Core.Dsp;
using ConnectMixer.Core.Mixing;
using ConnectMixer.Core.Model;
using ConnectMixer.Core.Persistence;
using Microsoft.Win32;

namespace ConnectMixer.App.ViewModels;

public sealed partial class MainViewModel : ObservableObject, IDisposable
{
    private readonly Dispatcher _dispatcher = Dispatcher.CurrentDispatcher;
    private readonly AudioDeviceService _deviceService = new();
    private readonly AudioEngineHost _host;
    private readonly DispatcherTimer _meterTimer;

    [ObservableProperty] private ChannelViewModel? _selectedChannel;
    [ObservableProperty] private string _statusMessage = "準備完了";

    public MainViewModel()
    {
        Engine = new MixerEngine();
        _host = new AudioEngineHost(Engine, _deviceService);
        _host.DeviceFailed += OnDeviceFailed;

        Channels = [.. Engine.Channels.Select((state, index) => new ChannelViewModel(index, state, this))];
        Buses = [.. Engine.Buses.Select((state, index) => new BusViewModel(index, state, this))];
        SelectedChannel = Channels[0];

        RefreshDevices();
        RestoreLastSession();
        _host.Start();

        _meterTimer = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromMilliseconds(50),
        };
        _meterTimer.Tick += UpdateMeters;
        _meterTimer.Start();
    }

    public MixerEngine Engine { get; }
    public ObservableCollection<ChannelViewModel> Channels { get; }
    public ObservableCollection<BusViewModel> Buses { get; }
    public ObservableCollection<AudioDeviceInfo> CaptureDevices { get; } = [];
    public ObservableCollection<AudioDeviceInfo> RenderDevices { get; } = [];

    internal void ChangeInputDevice(int channel, string? deviceId) => _host.SetInputDevice(channel, deviceId);

    internal void ChangeOutputDevice(int bus, string? deviceId) => _host.SetOutputDevice(bus, deviceId);

    [RelayCommand]
    public void RefreshDevices()
    {
        Replace(CaptureDevices, _deviceService.GetCaptureDevices());
        Replace(RenderDevices, _deviceService.GetRenderDevices());
        StatusMessage = $"デバイス再取得: 入力 {CaptureDevices.Count} / 出力 {RenderDevices.Count}";
    }

    [RelayCommand]
    private void ApplyCompressorPreset(string presetName)
    {
        if (SelectedChannel is null) return;

        SelectedChannel.CompressorEnabled = presetName != "off";
        if (presetName == "gekitsuyo") SelectedChannel.ApplyCompressorPreset(CompressorSettings.Gekitsuyo);
        if (presetName == "standard") SelectedChannel.ApplyCompressorPreset(CompressorSettings.Standard);
        StatusMessage = $"{SelectedChannel.Label}: コンプ設定を「{presetName}」に変更";
    }

    [RelayCommand]
    private void SavePreset()
    {
        var dialog = new SaveFileDialog
        {
            Filter = "ConnectMixer プリセット (*.json)|*.json",
            FileName = "preset.json",
            InitialDirectory = DefaultPresetDirectory(),
        };
        if (dialog.ShowDialog() != true) return;

        try
        {
            PresetStore.Save(Engine.CapturePreset(Path.GetFileNameWithoutExtension(dialog.FileName)), dialog.FileName);
            StatusMessage = $"プリセットを保存しました: {dialog.FileName}";
        }
        catch (Exception ex)
        {
            StatusMessage = $"保存に失敗しました: {ex.Message}";
        }
    }

    [RelayCommand]
    private void LoadPreset()
    {
        var dialog = new OpenFileDialog
        {
            Filter = "ConnectMixer プリセット (*.json)|*.json",
            InitialDirectory = DefaultPresetDirectory(),
        };
        if (dialog.ShowDialog() != true) return;

        try
        {
            ApplyPreset(PresetStore.Load(dialog.FileName));
            StatusMessage = $"プリセットを読み込みました: {dialog.FileName}";
        }
        catch (Exception ex)
        {
            StatusMessage = $"読み込みに失敗しました: {ex.Message}";
        }
    }

    private void ApplyPreset(MixerPreset preset)
    {
        Engine.ApplyPreset(preset);

        foreach (var channel in Channels)
        {
            channel.RefreshFromState();
            _host.SetInputDevice(channel.Index, Engine.Channels[channel.Index].DeviceId);
        }
        foreach (var bus in Buses)
        {
            bus.RefreshFromState();
            _host.SetOutputDevice(bus.Index, Engine.Buses[bus.Index].DeviceId);
        }
    }

    /// <summary>常時起動運用向けに、前回終了時の状態をそのまま復元する。</summary>
    private void RestoreLastSession()
    {
        var path = LastSessionPath();
        if (!File.Exists(path)) return;

        try
        {
            ApplyPreset(PresetStore.Load(path));
            StatusMessage = "前回の設定を復元しました";
        }
        catch (Exception ex)
        {
            // 復元に失敗しても初期状態で起動できればよい。
            StatusMessage = $"前回の設定を復元できませんでした: {ex.Message}";
        }
    }

    private void SaveLastSession()
    {
        try
        {
            PresetStore.Save(Engine.CapturePreset("last-session"), LastSessionPath());
        }
        catch (Exception)
        {
            // 終了処理なので保存失敗は握りつぶす。
        }
    }

    private static string LastSessionPath() => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "ConnectMixer",
        "last-session.json");

    private void UpdateMeters(object? sender, EventArgs e)
    {
        foreach (var channel in Channels)
        {
            channel.PeakLevel = Engine.GetInputPeak(channel.Index);
            channel.GainReductionDb = Engine.GetGainReductionDb(channel.Index);
        }
        foreach (var bus in Buses)
        {
            bus.PeakLevel = Engine.GetBusPeak(bus.Index);
        }
    }

    private void OnDeviceFailed(object? sender, AudioEngineError error)
    {
        // キャプチャ／再生の停止通知はオーディオ側のスレッドから届くため UI スレッドへ渡す。
        if (!_dispatcher.CheckAccess())
        {
            _dispatcher.BeginInvoke(() => OnDeviceFailed(sender, error));
            return;
        }

        if (error.Kind == AudioEndpointKind.Input)
        {
            Channels[error.Index].ErrorMessage = error.Message;
        }
        else
        {
            Buses[error.Index].ErrorMessage = error.Message;
        }
        StatusMessage = $"デバイスエラー ({error.Kind} {error.Index + 1}): {error.Message}";
    }

    private static string DefaultPresetDirectory()
    {
        var directory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "ConnectMixer",
            "Presets");
        Directory.CreateDirectory(directory);
        return directory;
    }

    private static void Replace<T>(ObservableCollection<T> target, IReadOnlyList<T> source)
    {
        target.Clear();
        foreach (var item in source)
        {
            target.Add(item);
        }
    }

    public void Dispose()
    {
        _meterTimer.Stop();
        SaveLastSession();
        _host.DeviceFailed -= OnDeviceFailed;
        _host.Dispose();
        _deviceService.Dispose();
    }
}
