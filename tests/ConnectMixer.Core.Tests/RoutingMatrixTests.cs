using ConnectMixer.Core;
using ConnectMixer.Core.Routing;
using Xunit;

namespace ConnectMixer.Core.Tests;

public class RoutingMatrixTests
{
    [Fact]
    public void DefaultsToNothingRouted()
    {
        var matrix = new RoutingMatrix();

        for (int i = 0; i < matrix.InputCount; i++)
        {
            for (int b = 0; b < matrix.BusCount; b++)
            {
                Assert.False(matrix.IsRouted(i, b));
            }
        }
    }

    [Fact]
    public void ToggleFlipsSingleCellOnly()
    {
        var matrix = new RoutingMatrix();

        matrix.Toggle(3, 2);

        Assert.True(matrix.IsRouted(3, 2));
        Assert.False(matrix.IsRouted(3, 1));
        Assert.False(matrix.IsRouted(2, 2));
    }

    [Fact]
    public void OneInputCanFeedMultipleBuses()
    {
        var matrix = new RoutingMatrix();

        matrix.SetRouted(0, 0, true);
        matrix.SetRouted(0, 3, true);

        Assert.True(matrix.IsRouted(0, 0));
        Assert.True(matrix.IsRouted(0, 3));
    }

    [Fact]
    public void JaggedRoundTripPreservesRouting()
    {
        var matrix = new RoutingMatrix();
        matrix.SetRouted(1, 1, true);
        matrix.SetRouted(11, 3, true);

        var restored = new RoutingMatrix();
        restored.LoadFrom(matrix.ToJagged());

        Assert.True(restored.IsRouted(1, 1));
        Assert.True(restored.IsRouted(11, 3));
        Assert.False(restored.IsRouted(0, 0));
    }

    [Fact]
    public void LoadFromTruncatesOversizedInput()
    {
        var matrix = new RoutingMatrix();
        var oversized = new bool[MixerConstants.InputChannelCount + 5][];
        for (int i = 0; i < oversized.Length; i++)
        {
            oversized[i] = new bool[MixerConstants.OutputBusCount + 2];
            oversized[i][0] = true;
        }

        matrix.LoadFrom(oversized);

        Assert.True(matrix.IsRouted(0, 0));
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(MixerConstants.InputChannelCount, 0)]
    [InlineData(0, MixerConstants.OutputBusCount)]
    public void OutOfRangeAccessThrows(int input, int bus)
    {
        var matrix = new RoutingMatrix();

        Assert.Throws<ArgumentOutOfRangeException>(() => matrix.IsRouted(input, bus));
    }
}
