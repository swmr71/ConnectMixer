using ConnectMixer.Core;
using ConnectMixer.Core.Mixing;
using Xunit;

namespace ConnectMixer.Core.Tests;

public class MixerEngineTests
{
    private const int BlockSize = 64;

    private static MixerEngine CreateEngineWithCompressorsOff()
    {
        var engine = new MixerEngine();
        foreach (var channel in engine.Channels)
        {
            channel.CompressorEnabled = false;
        }
        return engine;
    }

    private static float[] Constant(float value)
    {
        var buffer = new float[BlockSize];
        Array.Fill(buffer, value);
        return buffer;
    }

    private static float[]?[] Inputs(params (int Channel, float Value)[] sources)
    {
        var inputs = new float[]?[MixerConstants.InputChannelCount];
        foreach (var (channel, value) in sources)
        {
            inputs[channel] = Constant(value);
        }
        return inputs;
    }

    private static float[][] Outputs()
        => [.. Enumerable.Range(0, MixerConstants.OutputBusCount).Select(_ => new float[BlockSize])];

    [Fact]
    public void UnroutedInputProducesSilence()
    {
        var engine = CreateEngineWithCompressorsOff();
        var outputs = Outputs();

        engine.ProcessBlock(Inputs((0, 0.5f)), outputs, BlockSize);

        Assert.All(outputs, bus => Assert.All(bus, sample => Assert.Equal(0f, sample)));
    }

    [Fact]
    public void RoutedInputReachesOnlyItsBus()
    {
        var engine = CreateEngineWithCompressorsOff();
        engine.Routing.SetRouted(0, 1, true);
        var outputs = Outputs();

        engine.ProcessBlock(Inputs((0, 0.5f)), outputs, BlockSize);

        Assert.Equal(0.5f, outputs[1][0], 4);
        Assert.Equal(0f, outputs[0][0]);
        Assert.Equal(0f, outputs[2][0]);
    }

    [Fact]
    public void MultipleInputsSumIntoTheSameBus()
    {
        var engine = CreateEngineWithCompressorsOff();
        engine.Routing.SetRouted(0, 0, true);
        engine.Routing.SetRouted(1, 0, true);
        var outputs = Outputs();

        engine.ProcessBlock(Inputs((0, 0.2f), (1, 0.3f)), outputs, BlockSize);

        Assert.Equal(0.5f, outputs[0][0], 4);
    }

    [Fact]
    public void MuteSilencesOnlyTheMutedChannel()
    {
        var engine = CreateEngineWithCompressorsOff();
        engine.Routing.SetRouted(0, 0, true);
        engine.Routing.SetRouted(1, 0, true);
        engine.Channels[0].Mute = true;
        var outputs = Outputs();

        engine.ProcessBlock(Inputs((0, 0.2f), (1, 0.3f)), outputs, BlockSize);

        Assert.Equal(0.3f, outputs[0][0], 4);
    }

    [Fact]
    public void SoloMutesEveryOtherChannel()
    {
        var engine = CreateEngineWithCompressorsOff();
        engine.Routing.SetRouted(0, 0, true);
        engine.Routing.SetRouted(1, 0, true);
        engine.Channels[1].Solo = true;
        var outputs = Outputs();

        engine.ProcessBlock(Inputs((0, 0.2f), (1, 0.3f)), outputs, BlockSize);

        Assert.Equal(0.3f, outputs[0][0], 4);
    }

    [Fact]
    public void BusGainScalesTheMix()
    {
        var engine = CreateEngineWithCompressorsOff();
        engine.Routing.SetRouted(0, 0, true);
        engine.Buses[0].GainDb = -6f;
        var outputs = Outputs();

        engine.ProcessBlock(Inputs((0, 0.5f)), outputs, BlockSize);

        Assert.Equal(0.25f, outputs[0][0], 2);
    }

    [Fact]
    public void BusMuteSilencesTheBus()
    {
        var engine = CreateEngineWithCompressorsOff();
        engine.Routing.SetRouted(0, 0, true);
        engine.Buses[0].Mute = true;
        var outputs = Outputs();

        engine.ProcessBlock(Inputs((0, 0.5f)), outputs, BlockSize);

        Assert.Equal(0f, outputs[0][0]);
    }

    [Fact]
    public void BusOutputIsClampedToUnity()
    {
        var engine = CreateEngineWithCompressorsOff();
        for (int i = 0; i < 4; i++)
        {
            engine.Routing.SetRouted(i, 0, true);
        }
        var outputs = Outputs();

        engine.ProcessBlock(Inputs((0, 0.9f), (1, 0.9f), (2, 0.9f), (3, 0.9f)), outputs, BlockSize);

        Assert.Equal(1f, outputs[0][0], 4);
    }

    [Fact]
    public void PeakMetersTrackInputAndBusLevels()
    {
        var engine = CreateEngineWithCompressorsOff();
        engine.Routing.SetRouted(0, 0, true);
        var outputs = Outputs();

        engine.ProcessBlock(Inputs((0, 0.5f)), outputs, BlockSize);

        Assert.Equal(0.5f, engine.GetInputPeak(0), 3);
        Assert.Equal(0.5f, engine.GetBusPeak(0), 3);
        Assert.Equal(0f, engine.GetInputPeak(1));
    }

    [Fact]
    public void OutputsAreClearedBetweenBlocks()
    {
        var engine = CreateEngineWithCompressorsOff();
        engine.Routing.SetRouted(0, 0, true);
        var outputs = Outputs();
        engine.ProcessBlock(Inputs((0, 0.5f)), outputs, BlockSize);

        engine.ProcessBlock(Inputs(), outputs, BlockSize);

        Assert.Equal(0f, outputs[0][0]);
    }
}
