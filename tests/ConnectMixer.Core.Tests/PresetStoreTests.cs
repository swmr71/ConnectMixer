using ConnectMixer.Core.Dsp;
using ConnectMixer.Core.Mixing;
using ConnectMixer.Core.Persistence;
using Xunit;

namespace ConnectMixer.Core.Tests;

public class PresetStoreTests
{
    [Fact]
    public void PresetRoundTripsThroughJson()
    {
        var engine = new MixerEngine();
        engine.Channels[2].Label = "現場A マイク";
        engine.Channels[2].GainDb = -3.5f;
        engine.Channels[2].Mute = true;
        engine.Channels[2].Compressor = CompressorSettings.Gekitsuyo;
        engine.Buses[1].Label = "イヤホン2";
        engine.Buses[1].GainDb = 2f;
        engine.Routing.SetRouted(2, 1, true);

        var json = PresetStore.Serialize(engine.CapturePreset("現場A"));
        var restored = PresetStore.Deserialize(json);

        var target = new MixerEngine();
        target.ApplyPreset(restored);

        Assert.Equal("現場A", restored.Name);
        Assert.Equal("現場A マイク", target.Channels[2].Label);
        Assert.Equal(-3.5f, target.Channels[2].GainDb);
        Assert.True(target.Channels[2].Mute);
        Assert.Equal(CompressorSettings.Gekitsuyo, target.Channels[2].Compressor);
        Assert.Equal("イヤホン2", target.Buses[1].Label);
        Assert.Equal(2f, target.Buses[1].GainDb);
        Assert.True(target.Routing.IsRouted(2, 1));
    }

    [Fact]
    public void SaveAndLoadUseTheFilesystem()
    {
        var path = Path.Combine(Path.GetTempPath(), $"connectmixer-{Guid.NewGuid():N}", "preset.json");
        var engine = new MixerEngine();
        engine.Routing.SetRouted(5, 3, true);

        try
        {
            PresetStore.Save(engine.CapturePreset("test"), path);
            var loaded = PresetStore.Load(path);

            Assert.True(loaded.Routing[5][3]);
        }
        finally
        {
            var directory = Path.GetDirectoryName(path);
            if (directory is not null && Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
    }

    [Fact]
    public void DeserializingNullJsonThrows()
    {
        Assert.Throws<InvalidDataException>(() => PresetStore.Deserialize("null"));
    }
}
