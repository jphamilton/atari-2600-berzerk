using Microsoft.Xna.Framework;

namespace Berzerk.Game.Tests;

public sealed class DestinationRectangleTests
{
    [Theory]
    [InlineData(640, 480, 0, 16, 640, 448)]
    [InlineData(1920, 1080, 240, 36, 1440, 1008)]
    [InlineData(600, 900, 0, 240, 600, 420)]
    public void Raster_is_centered_with_borders_above_and_below(
        int clientWidth, int clientHeight, int x, int y, int width, int height)
        => Assert.Equal(new Rectangle(x, y, width, height), BerzerkGame.DestinationRectangle(clientWidth, clientHeight));
}
