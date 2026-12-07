using Berzerk.Core;

namespace Berzerk.Core.Tests;

public sealed class SimulationTests
{
    [Fact]
    public void Tick_returns_a_160_by_192_snapshot()
    {
        var simulation = new Simulation();
        FrameSnapshot frame = simulation.Tick(FrameInput.None);
        Assert.Equal(160, FrameSnapshot.RasterWidth);
        Assert.Equal(192, FrameSnapshot.RasterHeight);
        Assert.Equal(6, frame.Digits.Length);
        Assert.Equal(8, frame.Robots.Length);
    }
}
