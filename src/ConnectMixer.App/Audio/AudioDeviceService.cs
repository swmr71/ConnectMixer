using NAudio.CoreAudioApi;

namespace ConnectMixer.App.Audio;

public sealed class AudioDeviceService : IDisposable
{
    private readonly MMDeviceEnumerator _enumerator = new();

    public IReadOnlyList<AudioDeviceInfo> GetCaptureDevices() => Enumerate(DataFlow.Capture);

    public IReadOnlyList<AudioDeviceInfo> GetRenderDevices() => Enumerate(DataFlow.Render);

    public MMDevice? FindDevice(string? id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        try
        {
            return _enumerator.GetDevice(id);
        }
        catch (Exception)
        {
            // デバイスが抜かれた／プロファイルが切り替わった場合は未選択扱いにする。
            return null;
        }
    }

    private List<AudioDeviceInfo> Enumerate(DataFlow flow)
    {
        var devices = new List<AudioDeviceInfo>();
        foreach (var device in _enumerator.EnumerateAudioEndPoints(flow, DeviceState.Active))
        {
            using (device)
            {
                devices.Add(new AudioDeviceInfo(device.ID, device.FriendlyName));
            }
        }
        return devices;
    }

    public void Dispose() => _enumerator.Dispose();
}
