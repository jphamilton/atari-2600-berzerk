using Microsoft.Xna.Framework;

namespace Berzerk.Game.Tests;

public sealed class ScoreGlyphTests
{
    [Fact]
    public void One_is_drawn_top_row_first_in_the_score_block()
    {
        var frame = new Berzerk.Core.FrameSnapshot
        {
            Digits =
            [
                Berzerk.Core.DigitKind.One,
                Berzerk.Core.DigitKind.Blank,
                Berzerk.Core.DigitKind.Blank,
                Berzerk.Core.DigitKind.Blank,
                Berzerk.Core.DigitKind.Blank,
                Berzerk.Core.DigitKind.Blank,
            ],
        };
        var pixels = new Color[Berzerk.Core.FrameSnapshot.RasterWidth * Berzerk.Core.FrameSnapshot.RasterHeight];
        Rasterizer.Draw(frame, pixels);

        Color blank = At(pixels, 0, 180);
        Assert.NotEqual(blank, At(pixels, 52, 180));
        Assert.Equal(blank, At(pixels, 51, 180));
        Assert.Equal(blank, At(pixels, 52, 186));
        Assert.NotEqual(blank, At(pixels, 53, 186));
        Assert.Equal(blank, At(pixels, 10, 180));
        Assert.Equal(blank, At(pixels, 58, 180));
    }

    private static Color At(Color[] pixels, int x, int y)
        => pixels[y * Berzerk.Core.FrameSnapshot.RasterWidth + x];
}
