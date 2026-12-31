namespace Berzerk.Core;

public static class Playfield
{
    public const int SpriteColorClockBias = 2;
    public const int RobotKernelHorizShift = 4;
    public const int ScanlinesPerGraphicRow = 2;
    public const int RobotKernelPreambleScanlines = ScanlinesPerGraphicRow * 2;

    public static int SpriteColorClock(int coordinate) => coordinate + SpriteColorClockBias;

    public static int RobotColorClock(int coordinate) => SpriteColorClock(coordinate) + RobotKernelHorizShift;

    public static int DisplayHeight(int storedRows) => storedRows * ScanlinesPerGraphicRow;

    public static int MissileWidth(bool wide) => wide ? 4 : 1;

    public static int MissileHeight(bool wide) => wide ? ScanlinesPerGraphicRow : ScanlinesPerGraphicRow * 3;

    public static bool IsSolid(byte mazeOffset, byte mazePF0Value, byte playerStartingLocation, int colorClock, int kernelScanline)
    {
        if (colorClock is < 0 or >= 160 || kernelScanline is < 0 or >= CartridgeData.KernelHeight)
        {
            return false;
        }

        int twoLineY = kernelScanline / 2;
        if (twoLineY <= 1 || twoLineY >= 86)
        {
            return BorderSolid(playerStartingLocation, colorClock, twoLineY);
        }

        int index = mazeOffset + (twoLineY >> 1) + 1;
        byte pf0 = (byte)(Read(CartridgeData.MazePF0Data, index) | mazePF0Value);
        byte pf1 = Read(CartridgeData.MazePF1Data, index);
        byte pf2 = Read(CartridgeData.MazePF2Data, index);
        int pfPixel = colorClock / 4;
        return PlayfieldBit(pf0, pf1, pf2, pfPixel);
    }

    public static bool SpriteHitsPlayfield(
        byte mazeOffset,
        byte mazePF0Value,
        byte playerStartingLocation,
        int horiz,
        int kernelTop,
        int height,
        ReadOnlySpan<byte> graphic,
        bool reflect = false)
    {
        for (int row = 0; row < height; row++)
        {
            byte bits = row < graphic.Length ? graphic[row] : (byte)0;
            if (bits == 0)
            {
                continue;
            }

            int rowTop = kernelTop + row * ScanlinesPerGraphicRow;
            for (int dy = 0; dy < ScanlinesPerGraphicRow; dy++)
            {
                int y = rowTop + dy;
                for (int col = 0; col < 8; col++)
                {
                    int mask = reflect ? 1 << col : 0x80 >> col;
                    if ((bits & mask) == 0)
                    {
                        continue;
                    }

                    if (IsSolid(mazeOffset, mazePF0Value, playerStartingLocation, horiz + col, y))
                    {
                        return true;
                    }
                }
            }
        }

        return false;
    }

    public static bool MissileHitsSprite(
        int missileX,
        int missileTop,
        int missileWidth,
        int missileHeight,
        int spriteX,
        int spriteTop,
        int storedRows,
        ReadOnlySpan<byte> graphic,
        bool reflect = false)
    {
        int top = Math.Max(missileTop, spriteTop);
        int bottom = Math.Min(missileTop + missileHeight, spriteTop + storedRows * ScanlinesPerGraphicRow);
        for (int y = top; y < bottom; y++)
        {
            int row = (y - spriteTop) / ScanlinesPerGraphicRow;
            if ((uint)row >= (uint)graphic.Length)
            {
                continue;
            }

            byte bits = graphic[row];
            if (bits == 0)
            {
                continue;
            }

            for (int col = 0; col < missileWidth; col++)
            {
                int pixel = missileX + col - spriteX;
                if ((uint)pixel >= 8)
                {
                    continue;
                }

                int mask = reflect ? 1 << pixel : 0x80 >> pixel;
                if ((bits & mask) != 0)
                {
                    return true;
                }
            }
        }

        return false;
    }

    public static bool SpritesOverlap(
        int ax, int aTop, ReadOnlySpan<byte> aGraphic, bool aReflect,
        int bx, int bTop, ReadOnlySpan<byte> bGraphic)
    {
        for (int row = 0; row < aGraphic.Length; row++)
        {
            byte bits = aGraphic[row];
            for (int col = 0; col < 8; col++)
            {
                int mask = aReflect ? 1 << col : 0x80 >> col;
                if ((bits & mask) != 0
                    && MissileHitsSprite(
                        ax + col, aTop + row * ScanlinesPerGraphicRow, 1, ScanlinesPerGraphicRow,
                        bx, bTop, bGraphic.Length, bGraphic))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static bool BorderSolid(byte playerStartingLocation, int colorClock, int twoLineY)
    {
        byte pf0 = 0xE0;
        byte pf1 = 0xFF;
        byte pf2 = playerStartingLocation == 0 && twoLineY <= 1 ? (byte)0xFF : (byte)0x07;
        return PlayfieldBit(pf0, pf1, pf2, colorClock / 4);
    }

    private static byte Read(byte[] table, int index)
    {
        if ((uint)index >= (uint)table.Length)
        {
            return 0;
        }

        return table[index];
    }

    private static bool PlayfieldBit(byte pf0, byte pf1, byte pf2, int pfPixel)
    {
        if (pfPixel is < 0 or >= 40)
        {
            return false;
        }

        int bit = pfPixel < 20 ? pfPixel : 39 - pfPixel;
        return bit switch
        {
            < 4 => (pf0 & (0x10 << bit)) != 0,
            < 12 => (pf1 & (0x80 >> (bit - 4))) != 0,
            _ => (pf2 & (0x01 << (bit - 12))) != 0,
        };
    }
}
