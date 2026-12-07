using Berzerk.Core;

namespace Berzerk.Core.Tests;

public sealed class MazeTests
{
    [Fact]
    public void New_screen_picks_one_of_four_templates()
    {
        var simulation = new Simulation();
        simulation.AdvanceToPlay();
        Assert.InRange(simulation.MazeNumber, 0, 3);
        Assert.Equal(CartridgeData.MazeOffsetTable[simulation.MazeNumber], simulation.MazeOffset);
    }

    [Fact]
    public void Room_change_does_not_repeat_the_same_maze_number()
    {
        var simulation = new Simulation();
        simulation.AdvanceToPlay();
        byte first = simulation.MazeNumber;
        simulation.TestExit(2);
        Assert.NotEqual(first, simulation.MazeNumber);
    }

    [Fact]
    public void East_or_west_entry_sets_door_playfield_bit()
    {
        var simulation = new Simulation();
        simulation.AdvanceToPlay();
        simulation.TestExit(2);
        Assert.Equal(0x20, simulation.MazePF0Value);
    }

    [Fact]
    public void West_door_sprite_clears_the_side_post()
    {
        ReadOnlySpan<byte> death = CartridgeData.PlayerSprites.AsSpan(
            CartridgeData.PlayerHorizAnimationTable[3], CartridgeData.PlayerHeight);
        Assert.True(Playfield.SpriteHitsPlayfield(0, 0x20, 2, 6, 74, CartridgeData.PlayerHeight, death));
        Assert.False(Playfield.SpriteHitsPlayfield(
            0, 0x20, 2, Playfield.SpriteColorClock(6), 74, CartridgeData.PlayerHeight, death));
    }

    [Fact]
    public void Maze_zero_has_a_solid_playfield_column()
    {
        Assert.True(Playfield.IsSolid(0, 0, 1, 4, 16));
        Assert.False(Playfield.IsSolid(0, 0, 1, 80, 80));
    }

    [Fact]
    public void North_exit_posts_meet_the_top_border()
    {
        const int postClock = 14 * 4;
        Assert.True(Playfield.IsSolid(42, 0, 1, postClock, 3));
        Assert.True(Playfield.IsSolid(42, 0, 1, postClock, 4));
        Assert.True(Playfield.IsSolid(84, 0, 1, postClock, 4));
    }

    [Fact]
    public void Sprite_row_occupies_two_kernel_scanlines()
    {
        byte[] topRow = [0x80, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0];
        Assert.False(Playfield.IsSolid(0, 0, 1, 20, 171));
        Assert.True(Playfield.IsSolid(0, 0, 1, 20, 172));
        Assert.True(Playfield.SpriteHitsPlayfield(0, 0, 1, 20, 171, CartridgeData.PlayerHeight, topRow));
    }
}
