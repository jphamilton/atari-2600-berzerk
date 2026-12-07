using Berzerk.Core;

using Microsoft.Xna.Framework;

namespace Berzerk.Game.Tests;

public sealed class SpriteScaleTests
{
    [Fact]
    public void South_entry_player_reaches_the_doubled_sprite_height()
    {
        var frame = new FrameSnapshot
        {
            PlayerVisible = true,
            PlayerHoriz = 73,
            PlayerVert = 142,
            ColorPlayer = CartridgeData.PlayerColor,
            ColorPlayfield = CartridgeData.PlayfieldColor,
            PlayerStartingLocation = 1,
        };
        var pixels = new Color[FrameSnapshot.RasterWidth * FrameSnapshot.RasterHeight];
        Rasterizer.Draw(frame, pixels);

        Color player = NtscPalette.Get(CartridgeData.PlayerColor);
        int x = Playfield.SpriteColorClock(73) + 3;
        int lastRow = 142 + (10 * Playfield.ScanlinesPerGraphicRow);
        Assert.Equal(player, At(pixels, x, lastRow));
        Assert.Equal(player, At(pixels, x, lastRow + 1));
    }

    [Fact]
    public void Launched_otto_does_not_replace_the_player_sprite()
    {
        var frame = new FrameSnapshot
        {
            PlayerVisible = true,
            PlayerHoriz = 20,
            PlayerVert = 20,
            OttoVisible = true,
            OttoHoriz = 100,
            OttoVert = 80,
            ColorPlayer = CartridgeData.PlayerColor,
        };
        var pixels = new Color[FrameSnapshot.RasterWidth * FrameSnapshot.RasterHeight];
        Rasterizer.Draw(frame, pixels);

        Color sprite = NtscPalette.Get(CartridgeData.PlayerColor);
        Assert.Equal(sprite, At(pixels, Playfield.SpriteColorClock(20) + 3, 20 + Playfield.ScanlinesPerGraphicRow));
        Assert.Equal(sprite, At(pixels, Playfield.SpriteColorClock(100) + 3, 80 + Playfield.ScanlinesPerGraphicRow));
    }

    [Fact]
    public void Vertical_missile_is_six_scanlines_and_one_clock()
    {
        var frame = new FrameSnapshot
        {
            PlayerMissileActive = true,
            PlayerMissileHoriz = 40,
            PlayerMissileVert = 40,
            PlayerMissileWide = false,
            ColorPlayer = CartridgeData.PlayerColor,
        };
        var pixels = new Color[FrameSnapshot.RasterWidth * FrameSnapshot.RasterHeight];
        Rasterizer.Draw(frame, pixels);

        Color shot = NtscPalette.Get(CartridgeData.PlayerColor);
        int x = Playfield.SpriteColorClock(40);
        int top = 40 * 2;
        Assert.Equal(shot, At(pixels, x, top));
        Assert.Equal(shot, At(pixels, x, top + 5));
        Assert.NotEqual(shot, At(pixels, x, top + 6));
        Assert.NotEqual(shot, At(pixels, x + 1, top));
    }

    [Fact]
    public void Horizontal_missile_is_two_scanlines_and_four_clocks()
    {
        var frame = new FrameSnapshot
        {
            PlayerMissileActive = true,
            PlayerMissileHoriz = 40,
            PlayerMissileVert = 40,
            PlayerMissileWide = true,
            ColorPlayer = CartridgeData.PlayerColor,
        };
        var pixels = new Color[FrameSnapshot.RasterWidth * FrameSnapshot.RasterHeight];
        Rasterizer.Draw(frame, pixels);

        Color shot = NtscPalette.Get(CartridgeData.PlayerColor);
        int x = Playfield.SpriteColorClock(40);
        int top = 40 * 2;
        Assert.Equal(shot, At(pixels, x, top));
        Assert.Equal(shot, At(pixels, x + 3, top));
        Assert.Equal(shot, At(pixels, x, top + 1));
        Assert.NotEqual(shot, At(pixels, x, top + 2));
        Assert.NotEqual(shot, At(pixels, x + 4, top));
    }

    private static Color At(Color[] pixels, int x, int y)
        => pixels[y * FrameSnapshot.RasterWidth + x];
}
