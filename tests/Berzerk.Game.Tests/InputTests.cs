using Berzerk.Core;

using Microsoft.Xna.Framework.Input;

namespace Berzerk.Game.Tests;

public sealed class InputTests
{
    [Fact]
    public void Opposite_directions_cancel()
    {
        FrameInput input = BerzerkGame.ReadInput(new KeyboardState(Keys.Left, Keys.Right, Keys.Up, Keys.Space));
        Assert.Equal(new FrameInput(Up: true, Fire: true), input);
        input = BerzerkGame.ReadInput(new KeyboardState(Keys.W, Keys.Down, Keys.D));
        Assert.Equal(new FrameInput(Right: true), input);
    }
}
