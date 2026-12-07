using Berzerk.Core;

using Microsoft.Xna.Framework;

namespace Berzerk.Game;

internal static class Rasterizer
{
    public static void Draw(FrameSnapshot frame, Color[] pixels)
    {
        Array.Fill(pixels, NtscPalette.Get(frame.ColorBackground));
        DrawMaze(frame, pixels);
        DrawRobots(frame, pixels);
        if (frame.PlayerVisible)
        {
            DrawSprite(pixels, Playfield.SpriteColorClock(frame.PlayerHoriz), frame.PlayerVert, CartridgeData.PlayerHeight, CartridgeData.PlayerSprites, frame.PlayerGraphicOffset, NtscPalette.Get(frame.ColorPlayer), frame.PlayerReflect);
        }

        if (frame.OttoVisible)
        {
            DrawSprite(pixels, Playfield.SpriteColorClock(frame.OttoHoriz), frame.OttoVert, 12, CartridgeData.EvilOttoSprites, frame.OttoGraphicOffset, NtscPalette.Get(frame.ColorPlayer), false);
        }

        if (frame.PlayerMissileActive)
        {
            DrawMissile(pixels, Playfield.SpriteColorClock(frame.PlayerMissileHoriz), frame.PlayerMissileVert * 2, frame.PlayerMissileWide, NtscPalette.Get(frame.ColorPlayer));
        }

        if (frame.RobotMissileActive)
        {
            DrawMissile(pixels, Playfield.SpriteColorClock(frame.RobotMissileHoriz), frame.RobotMissileVert * 2, frame.RobotMissileWide, NtscPalette.Get(frame.ColorRobot));
        }

        DrawDigits(frame, pixels);
    }

    private static void DrawMaze(FrameSnapshot frame, Color[] pixels)
    {
        Color wall = NtscPalette.Get(frame.ColorPlayfield);
        int upper = frame.GameState >= 0x80 ? frame.UpperPlayfieldLimit : 0;
        int lower = frame.GameState >= 0x80 ? frame.LowerPlayfieldLimit : 88;
        for (int y = 0; y < CartridgeData.KernelHeight; y++)
        {
            int twoLine = y / 2;
            if (twoLine < upper || twoLine >= lower)
            {
                continue;
            }

            for (int x = 0; x < FrameSnapshot.RasterWidth; x++)
            {
                if (Playfield.IsSolid(frame.MazeOffset, frame.MazePF0Value, frame.PlayerStartingLocation, x, y))
                {
                    pixels[y * FrameSnapshot.RasterWidth + x] = wall;
                }
            }
        }
    }

    private static void DrawRobots(FrameSnapshot frame, Color[] pixels)
    {
        Color color = NtscPalette.Get(frame.ColorRobot);
        foreach (RobotView robot in frame.Robots)
        {
            if (!robot.Visible)
            {
                continue;
            }

            byte anim = Math.Min(robot.AnimationIndex, (byte)(CartridgeData.RobotGraphicOffsets.Length - 1));
            int offset = CartridgeData.RobotGraphicOffsets[anim];
            DrawSprite(pixels, Playfield.RobotColorClock(robot.Horiz), robot.Vert * 2 + Playfield.RobotKernelPreambleScanlines, CartridgeData.RobotHeight, CartridgeData.RobotGraphics, offset, color, false);
        }
    }

    private static void DrawSprite(Color[] pixels, int x, int y, int height, byte[] graphics, int offset, Color color, bool reflect)
    {
        for (int row = 0; row < height; row++)
        {
            int src = offset + row;
            if ((uint)src >= (uint)graphics.Length)
            {
                break;
            }

            byte bits = graphics[src];
            int rowTop = y + row * Playfield.ScanlinesPerGraphicRow;
            for (int dy = 0; dy < Playfield.ScanlinesPerGraphicRow; dy++)
            {
                int py = rowTop + dy;
                if ((uint)py >= FrameSnapshot.RasterHeight)
                {
                    continue;
                }

                for (int col = 0; col < 8; col++)
                {
                    int bit = reflect ? col : 7 - col;
                    if ((bits & (1 << bit)) == 0)
                    {
                        continue;
                    }

                    int px = x + col;
                    if ((uint)px >= FrameSnapshot.RasterWidth)
                    {
                        continue;
                    }

                    pixels[py * FrameSnapshot.RasterWidth + px] = color;
                }
            }
        }
    }

    private static void DrawMissile(Color[] pixels, int x, int y, bool wide, Color color)
    {
        int width = Playfield.MissileWidth(wide);
        int height = Playfield.MissileHeight(wide);
        for (int row = 0; row < height; row++)
        {
            int py = y + row;
            if ((uint)py >= FrameSnapshot.RasterHeight)
            {
                continue;
            }

            for (int col = 0; col < width; col++)
            {
                int px = x + col;
                if ((uint)px >= FrameSnapshot.RasterWidth)
                {
                    continue;
                }

                pixels[py * FrameSnapshot.RasterWidth + px] = color;
            }
        }
    }

    private static void DrawDigits(FrameSnapshot frame, Color[] pixels)
    {
        Color color = NtscPalette.Get(CartridgeData.ScoreColor);
        const int scoreTop = 180;
        const int left = 50;
        for (int i = 0; i < frame.Digits.Length; i++)
        {
            ReadOnlySpan<byte> glyph = Glyph(frame.Digits[i]);
            int x = left + i * 8;
            for (int row = 0; row < CartridgeData.FontHeight; row++)
            {
                byte bits = glyph[CartridgeData.FontHeight - 1 - row];
                for (int col = 0; col < 8; col++)
                {
                    if ((bits & (0x80 >> col)) == 0)
                    {
                        continue;
                    }

                    int px = x + col;
                    int py = scoreTop + row;
                    if ((uint)px < FrameSnapshot.RasterWidth && (uint)py < FrameSnapshot.RasterHeight)
                    {
                        pixels[py * FrameSnapshot.RasterWidth + px] = color;
                    }
                }
            }
        }
    }

    private static ReadOnlySpan<byte> Glyph(DigitKind kind)
    {
        return kind switch
        {
            <= DigitKind.Nine => CartridgeData.NumberFonts.AsSpan((int)kind * 7, 7),
            DigitKind.Life => CartridgeData.LivesIndicator,
            DigitKind.Copyright0 => CartridgeData.CopyrightGlyphs.AsSpan(0, 7),
            DigitKind.Copyright1 => CartridgeData.CopyrightGlyphs.AsSpan(7, 7),
            DigitKind.Copyright2 => CartridgeData.CopyrightGlyphs.AsSpan(14, 7),
            DigitKind.Copyright3 => CartridgeData.CopyrightGlyphs.AsSpan(21, 7),
            DigitKind.Copyright4 => CartridgeData.CopyrightGlyphs.AsSpan(28, 7),
            _ => CartridgeData.BlankGlyph,
        };
    }
}
