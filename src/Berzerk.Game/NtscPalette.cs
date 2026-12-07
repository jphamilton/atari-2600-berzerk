using Microsoft.Xna.Framework;

namespace Berzerk.Game;

internal static class NtscPalette
{
    private static readonly Color[] Colors = Build();

    public static Color Get(byte tiaColor) => Colors[tiaColor >> 1];

    private static Color[] Build()
    {
        var colors = new Color[128];
        ReadOnlySpan<int> hues =
        [
            0, 33, 26, 19, 12, 5, 359, 353, 347, 340, 335, 327, 21, 13, 9, 2,
        ];
        for (int color = 0; color < 16; color++)
        {
            for (int lum = 0; lum < 8; lum++)
            {
                float l = 0.12f + lum * 0.11f;
                if (color == 0)
                {
                    byte g = (byte)Math.Clamp((int)(l * 255), 0, 255);
                    colors[color * 8 + lum] = new Color(g, g, g);
                    continue;
                }

                float h = hues[color];
                colors[color * 8 + lum] = FromHsl(h, 0.72f, l);
            }
        }

        return colors;
    }

    private static Color FromHsl(float h, float s, float l)
    {
        h = (h % 360 + 360) % 360;
        float c = (1 - Math.Abs(2 * l - 1)) * s;
        float x = c * (1 - Math.Abs(h / 60 % 2 - 1));
        float m = l - c / 2;
        float r, g, b;
        if (h < 60)
        {
            (r, g, b) = (c, x, 0);
        }
        else if (h < 120)
        {
            (r, g, b) = (x, c, 0);
        }
        else if (h < 180)
        {
            (r, g, b) = (0, c, x);
        }
        else if (h < 240)
        {
            (r, g, b) = (0, x, c);
        }
        else if (h < 300)
        {
            (r, g, b) = (x, 0, c);
        }
        else
        {
            (r, g, b) = (c, 0, x);
        }

        return new Color(
            (byte)Math.Clamp((int)((r + m) * 255), 0, 255),
            (byte)Math.Clamp((int)((g + m) * 255), 0, 255),
            (byte)Math.Clamp((int)((b + m) * 255), 0, 255));
    }
}
