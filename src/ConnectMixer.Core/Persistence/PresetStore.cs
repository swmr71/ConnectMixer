using System.Text.Json;
using System.Text.Json.Serialization;
using ConnectMixer.Core.Model;

namespace ConnectMixer.Core.Persistence;

public static class PresetStore
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public static string Serialize(MixerPreset preset) => JsonSerializer.Serialize(preset, Options);

    public static MixerPreset Deserialize(string json)
        => JsonSerializer.Deserialize<MixerPreset>(json, Options)
           ?? throw new InvalidDataException("プリセットの読み込みに失敗しました。");

    public static void Save(MixerPreset preset, string path)
    {
        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }
        File.WriteAllText(path, Serialize(preset));
    }

    public static MixerPreset Load(string path) => Deserialize(File.ReadAllText(path));
}
