using Berzerk.Core;

using Microsoft.Xna.Framework;

namespace Berzerk.Game.Tests;

public sealed class NtscPaletteTests
{
    [Fact]
    public void Named_cartridge_colors_have_their_hue()
    {
        Color blue = NtscPalette.Get(CartridgeData.PlayfieldColor);
        Assert.True(blue.B > blue.R && blue.B > blue.G);
        Color green = NtscPalette.Get(0xCA);
        Assert.True(green.G > green.R && green.G > green.B);
        Color red = NtscPalette.Get(0x46);
        Assert.True(red.R > red.G && red.R > red.B);
        Assert.Equal(Color.Black, NtscPalette.Get(0));
    }
}
