namespace Berzerk.Core;

public readonly record struct FrameInput(
    bool Up = false,
    bool Down = false,
    bool Left = false,
    bool Right = false,
    bool Fire = false,
    bool Select = false,
    bool Reset = false)
{
    public static FrameInput None { get; } = default;

    public byte JoystickBits
    {
        get
        {
            byte bits = 0;
            if (Right)
            {
                bits |= 0x08;
            }

            if (Left)
            {
                bits |= 0x04;
            }

            if (Down)
            {
                bits |= 0x02;
            }

            if (Up)
            {
                bits |= 0x01;
            }

            return bits;
        }
    }
}
