namespace Berzerk.Core;

public enum DigitKind : byte
{
    Zero = 0,
    One,
    Two,
    Three,
    Four,
    Five,
    Six,
    Seven,
    Eight,
    Nine,
    Blank,
    Life,
    Copyright0,
    Copyright1,
    Copyright2,
    Copyright3,
    Copyright4,
}

public readonly struct RobotView
{
    public RobotView(byte horiz, byte vert, byte animationIndex, bool visible)
    {
        Horiz = horiz;
        Vert = vert;
        AnimationIndex = animationIndex;
        Visible = visible;
    }

    public byte Horiz { get; }
    public byte Vert { get; }
    public byte AnimationIndex { get; }
    public bool Visible { get; }
}

public sealed class FrameSnapshot
{
    public const int RasterWidth = 160;
    public const int RasterHeight = 192;
    public const int DigitCount = 6;

    public byte MazeNumber { get; init; }
    public byte MazeOffset { get; init; }
    public byte MazePF0Value { get; init; }
    public byte GameState { get; init; }
    public byte GameSelection { get; init; }
    public byte GameVariation { get; init; }
    public byte GameLevel { get; init; }
    public sbyte Lives { get; init; }
    public byte FrameCount { get; init; }
    public byte PlayerHoriz { get; init; }
    public byte PlayerVert { get; init; }
    public byte PlayerDirection { get; init; }
    public byte PlayerAnimationIndex { get; init; }
    public byte PlayerGraphicOffset { get; init; }
    public bool PlayerReflect { get; init; }
    public bool PlayerVisible { get; init; }
    public byte PlayerMissileHoriz { get; init; }
    public byte PlayerMissileVert { get; init; }
    public bool PlayerMissileActive { get; init; }
    public bool PlayerMissileWide { get; init; }
    public byte RobotMissileHoriz { get; init; }
    public byte RobotMissileVert { get; init; }
    public byte RobotMissileDirection { get; init; }
    public bool RobotMissileActive { get; init; }
    public bool RobotMissileWide { get; init; }
    public byte OttoHoriz { get; init; }
    public byte OttoVert { get; init; }
    public byte OttoGraphicOffset { get; init; }
    public bool OttoVisible { get; init; }
    public byte UpperPlayfieldLimit { get; init; }
    public byte LowerPlayfieldLimit { get; init; }
    public byte PlayerStartingLocation { get; init; }
    public byte ColorPlayer { get; init; }
    public byte ColorRobot { get; init; }
    public byte ColorPlayfield { get; init; }
    public byte ColorBackground { get; init; }
    public byte ColorScore { get; init; } = CartridgeData.ScoreColor;
    public byte AudC0 { get; init; }
    public byte AudF0 { get; init; }
    public byte AudV0 { get; init; }
    public byte AudC1 { get; init; }
    public byte AudF1 { get; init; }
    public byte AudV1 { get; init; }
    public byte InitRobotDelay { get; init; }
    public byte NumberRobotsKilled { get; init; }
    public byte[] Score { get; init; } = [0, 0, 0];
    public DigitKind[] Digits { get; init; } = new DigitKind[DigitCount];
    public RobotView[] Robots { get; init; } = new RobotView[CartridgeData.MaxRobots];
    public bool Attract { get; init; }
}
