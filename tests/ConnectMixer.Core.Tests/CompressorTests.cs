using ConnectMixer.Core.Dsp;
using Xunit;

namespace ConnectMixer.Core.Tests;

public class CompressorTests
{
    private static readonly CompressorSettings Instant = new()
    {
        ThresholdDb = -20f,
        Ratio = 4f,
        AttackMs = 0f,
        ReleaseMs = 0f,
        MakeupGainDb = 0f,
    };

    [Fact]
    public void SignalBelowThresholdIsUnchanged()
    {
        var compressor = new Compressor { Settings = Instant };
        float input = Compressor.DbToLinear(-40f);

        float output = compressor.ProcessSample(input);

        Assert.Equal(input, output, 5);
        Assert.Equal(0f, compressor.GainReductionDb, 5);
    }

    [Fact]
    public void GainReductionMatchesRatioAboveThreshold()
    {
        var compressor = new Compressor { Settings = Instant };
        float input = Compressor.DbToLinear(-4f);

        compressor.ProcessSample(input);

        // 16dB over threshold at 4:1 leaves 4dB over, so 12dB of reduction.
        Assert.Equal(-12f, compressor.GainReductionDb, 1);
    }

    [Fact]
    public void MakeupGainIsApplied()
    {
        var compressor = new Compressor { Settings = Instant with { MakeupGainDb = 6f } };
        float input = Compressor.DbToLinear(-40f);

        float output = compressor.ProcessSample(input);

        Assert.Equal(Compressor.LinearToDb(input) + 6f, Compressor.LinearToDb(output), 1);
    }

    [Fact]
    public void AttackRampsGainReductionGraduallyAndMonotonically()
    {
        var compressor = new Compressor
        {
            Settings = Instant with { AttackMs = 20f, ReleaseMs = 200f },
        };
        float loud = Compressor.DbToLinear(-4f);

        float previous = 0f;
        for (int i = 0; i < 2000; i++)
        {
            compressor.ProcessSample(loud);
            Assert.True(compressor.GainReductionDb <= previous + 1e-4f);
            previous = compressor.GainReductionDb;
        }

        Assert.True(previous < 0f);
        Assert.True(previous > -12f);
    }

    [Fact]
    public void ReleaseRecoversTowardUnityAfterSignalDrops()
    {
        var compressor = new Compressor
        {
            Settings = Instant with { AttackMs = 1f, ReleaseMs = 50f },
        };
        float loud = Compressor.DbToLinear(-4f);
        for (int i = 0; i < 5000; i++) compressor.ProcessSample(loud);
        float compressed = compressor.GainReductionDb;

        float quiet = Compressor.DbToLinear(-60f);
        for (int i = 0; i < 5000; i++) compressor.ProcessSample(quiet);

        Assert.True(compressed < -8f);
        Assert.Equal(0f, compressor.GainReductionDb, 2);
    }

    [Fact]
    public void ResetClearsGainReduction()
    {
        var compressor = new Compressor { Settings = Instant };
        compressor.ProcessSample(Compressor.DbToLinear(-4f));

        compressor.Reset();

        Assert.Equal(0f, compressor.GainReductionDb, 5);
    }
}
