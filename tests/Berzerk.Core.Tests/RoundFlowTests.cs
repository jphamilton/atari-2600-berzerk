using Berzerk.Core;

namespace Berzerk.Core.Tests;

public sealed class RoundFlowTests
{
    [Fact]
    public void Cold_start_is_attract_with_negative_lives()
    {
        var simulation = new Simulation();
        simulation.Tick(FrameInput.None);
        Assert.True(simulation.Lives < 0);
    }

    [Fact]
    public void Attract_shows_the_player_on_cycled_playfield_and_background()
    {
        var simulation = new Simulation();
        FrameSnapshot frame = TickUntilAttractBoard(simulation);
        Assert.True(frame.Attract);
        Assert.True(frame.PlayerVisible);
        Assert.NotEqual(0x7F, frame.PlayerVert);
        Assert.Equal(0, frame.ColorPlayer);
        Assert.Equal(0, frame.ColorRobot);
        Assert.Equal((CartridgeData.AttractModeColors[2] ^ 0) & CartridgeData.ColorLightLum, frame.ColorPlayfield);
        Assert.Equal((CartridgeData.AttractModeColors[3] ^ 0) & CartridgeData.ColorLightLum, frame.ColorBackground);
    }

    [Fact]
    public void Attract_applies_color_eor_to_all_four_registers_after_frame_count_wraps()
    {
        var simulation = new Simulation();
        TickUntilAttractBoard(simulation);
        FrameSnapshot frame = TickUntilFrameCount(simulation, 255);
        frame = simulation.Tick(FrameInput.None);
        Assert.Equal(0, frame.FrameCount);
        frame = simulation.Tick(FrameInput.None);
        const byte colorEor = 1;
        Assert.Equal((byte)((CartridgeData.AttractModeColors[0] ^ colorEor) & CartridgeData.ColorLightLum), frame.ColorPlayer);
        Assert.Equal((byte)((CartridgeData.AttractModeColors[1] ^ colorEor) & CartridgeData.ColorLightLum), frame.ColorRobot);
        Assert.Equal((byte)((CartridgeData.AttractModeColors[2] ^ colorEor) & CartridgeData.ColorLightLum), frame.ColorPlayfield);
        Assert.Equal((byte)((CartridgeData.AttractModeColors[3] ^ colorEor) & CartridgeData.ColorLightLum), frame.ColorBackground);
    }

    [Fact]
    public void Last_life_death_returns_to_attract_standing_facing_right()
    {
        var simulation = new Simulation();
        simulation.AdvanceToPlay();
        simulation.TestForcePlaying();
        simulation.TestSetLives(0);
        simulation.TestSetPlayerPosition(4, 16);

        FrameSnapshot frame = simulation.Tick(FrameInput.None);
        int guard = 0;
        while (simulation.Lives >= 0 && guard++ < 400)
        {
            frame = simulation.Tick(FrameInput.None);
        }

        Assert.True(simulation.Lives < 0);
        while ((simulation.GameState & 0x80) != 0 && guard++ < 500)
        {
            frame = simulation.Tick(FrameInput.None);
        }

        frame = simulation.Tick(FrameInput.None);
        Assert.True(frame.Attract);
        Assert.True(frame.PlayerVisible);
        Assert.Equal(CartridgeData.PlayerStandAnim, frame.PlayerAnimationIndex);
        Assert.Equal(CartridgeData.PlayerHorizAnimationTable[0], frame.PlayerGraphicOffset);
        Assert.False(frame.PlayerReflect);
    }

    [Fact]
    public void Reset_after_attract_starts_a_round_with_three_lives()
    {
        var simulation = new Simulation();
        FrameSnapshot frame = simulation.AdvanceToPlay();
        Assert.Equal(2, simulation.Lives);
        Assert.Equal(0x02, simulation.GameState & 0x7F);
        Assert.False(frame.Attract);
    }

    [Fact]
    public void Reset_from_attract_omits_robots_while_the_maze_wipes()
    {
        var simulation = new Simulation();
        TickUntilAttractBoard(simulation);
        FrameSnapshot frame = simulation.Tick(new FrameInput(Reset: true));
        Assert.Equal(2, simulation.Lives);
        Assert.NotEqual(0, simulation.GameState & 0x80);
        Assert.False(frame.PlayerVisible);
        Assert.False(frame.OttoVisible);
        for (int i = 0; i < 200 && (frame.GameState & 0x80) != 0; i++)
        {
            Assert.DoesNotContain(frame.Robots, robot => robot.Visible);
            frame = simulation.Tick(FrameInput.None);
        }

        Assert.Equal(0, frame.GameState & 0x80);
        Assert.Contains(frame.Robots, robot => robot.Visible);
        Assert.DoesNotContain(frame.Robots, robot => robot.Visible && robot.Horiz == 0 && robot.Vert == 0);
    }

    [Fact]
    public void Select_increments_game_selection_in_decimal()
    {
        var simulation = new Simulation();
        for (int i = 0; i < 120; i++)
        {
            simulation.Tick(FrameInput.None);
        }

        byte before = simulation.GameSelection;
        HoldSelectUntilIncrement(simulation);
        Assert.NotEqual(before, simulation.GameSelection);
    }

    [Fact]
    public void Game_one_variation_is_extra_life_1000_no_otto_robot_shooting()
    {
        var simulation = new Simulation();
        simulation.AdvanceToPlay();
        Assert.Equal(CartridgeData.ExtraLife1000 | CartridgeData.NoOtto | CartridgeData.RobotShooting, simulation.GameVariation);
    }

    private static void HoldSelectUntilIncrement(Simulation simulation)
    {
        byte start = simulation.GameSelection;
        for (int i = 0; i < 40 && simulation.GameSelection == start; i++)
        {
            simulation.Tick(new FrameInput(Select: true));
        }
    }

    private static FrameSnapshot TickUntilAttractBoard(Simulation simulation)
    {
        FrameSnapshot frame = simulation.Tick(FrameInput.None);
        for (int i = 0; i < 200 && (simulation.GameState & 0x80) != 0; i++)
        {
            frame = simulation.Tick(FrameInput.None);
        }

        Assert.True(simulation.Lives < 0);
        Assert.Equal(0, simulation.GameState & 0x80);
        return simulation.Tick(FrameInput.None);
    }

    private static FrameSnapshot TickUntilFrameCount(Simulation simulation, byte target)
    {
        FrameSnapshot frame = simulation.Tick(FrameInput.None);
        for (int i = 0; i < 400 && simulation.FrameCount != target; i++)
        {
            frame = simulation.Tick(FrameInput.None);
        }

        Assert.Equal(target, simulation.FrameCount);
        return frame;
    }
}
