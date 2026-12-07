using Berzerk.Core;

namespace Berzerk.Core.Tests;

public sealed class HumanTests
{
    [Fact]
    public void Fractional_motion_steps_on_carry_from_0x70()
    {
        var simulation = new Simulation();
        simulation.AdvanceToPlay();
        simulation.TestForcePlaying();
        byte startX = simulation.PlayerHoriz;
        int steps = 0;
        byte last = startX;
        for (int i = 0; i < 16; i++)
        {
            simulation.Tick(new FrameInput(Right: true));
            if (simulation.PlayerHoriz != last)
            {
                steps++;
                last = simulation.PlayerHoriz;
            }
        }

        Assert.Equal(7, steps);
    }

    [Fact]
    public void Fire_spawns_a_player_missile()
    {
        var simulation = new Simulation();
        simulation.AdvanceToPlay();
        simulation.TestForcePlaying();
        simulation.Tick(new FrameInput(Fire: true, Right: true));
        Assert.NotEqual(0, simulation.PlayerMissileFlightTime);
        Assert.Equal(10, simulation.AudC0);
    }

    [Fact]
    public void Idle_joystick_resets_the_motion_accumulator()
    {
        var simulation = new Simulation();
        simulation.AdvanceToPlay();
        simulation.TestForcePlaying();
        simulation.Tick(new FrameInput(Right: true));
        simulation.Tick(FrameInput.None);
        Assert.Equal(0, simulation.PlayerAnimationIndex);
        Assert.Equal(CartridgeData.PlayerFractionalDelay, simulation.PlayerMotion);
    }

    [Fact]
    public void Left_reflects_the_player_and_right_does_not()
    {
        var simulation = new Simulation();
        simulation.AdvanceToPlay();
        simulation.TestForcePlaying();
        FrameSnapshot right = simulation.Tick(new FrameInput(Right: true));
        Assert.False(right.PlayerReflect);
        FrameSnapshot left = simulation.Tick(new FrameInput(Left: true));
        Assert.True(left.PlayerReflect);
        FrameSnapshot downRight = simulation.Tick(new FrameInput(Down: true, Right: true));
        Assert.False(downRight.PlayerReflect);
        FrameSnapshot downLeft = simulation.Tick(new FrameInput(Down: true, Left: true));
        Assert.True(downLeft.PlayerReflect);
    }

    [Fact]
    public void North_exit_spawns_at_the_south_door()
    {
        var simulation = new Simulation();
        simulation.AdvanceToPlay();
        simulation.TestForcePlaying();
        simulation.TestExit(0);
        Assert.Equal(73, simulation.PlayerHoriz);
        Assert.Equal(142, simulation.PlayerVert);
        Assert.Equal(1, simulation.Tick(FrameInput.None).PlayerStartingLocation);
    }

    [Fact]
    public void Kernel_y_127_stays_visible_and_can_fire()
    {
        var simulation = new Simulation();
        simulation.AdvanceToPlay();
        simulation.TestForcePlaying();
        simulation.TestSetPlayerPosition(73, 0x7F);
        FrameSnapshot frame = simulation.Tick(new FrameInput(Fire: true, Right: true));
        Assert.Equal(0x7F, frame.PlayerVert);
        Assert.True(frame.PlayerVisible);
        Assert.NotEqual(0, simulation.PlayerMissileFlightTime);
    }

    [Fact]
    public void South_step_from_151_exits_the_room()
    {
        var simulation = new Simulation();
        simulation.AdvanceToPlay();
        simulation.TestForcePlaying();
        HideRobots(simulation);
        simulation.TestSetPlayerPosition(73, 151);
        byte last = simulation.PlayerVert;
        int guard = 0;
        while (simulation.PlayerVert == last && (simulation.GameState & 0x80) == 0 && guard++ < 16)
        {
            simulation.Tick(new FrameInput(Down: true));
        }

        Assert.True((simulation.GameState & 0x80) != 0 || simulation.PlayerVert == 0x7F);
    }

    [Fact]
    public void West_entry_stands_clear_of_the_side_post()
    {
        var simulation = new Simulation();
        simulation.AdvanceToPlay();
        simulation.TestForcePlaying();
        simulation.TestExit(3);
        Assert.Equal(6, simulation.PlayerHoriz);
        Assert.Equal(0x20, simulation.MazePF0Value);
        HideRobots(simulation);
        for (int i = 0; i < 16; i++)
        {
            simulation.Tick(FrameInput.None);
        }

        Assert.True(simulation.PlayerAnimationIndex < CartridgeData.PlayerDeathAnim);
    }

    [Fact]
    public void Death_respawn_is_not_inside_the_side_post()
    {
        var simulation = new Simulation();
        simulation.AdvanceToPlay();
        simulation.TestForcePlaying();
        sbyte lives = simulation.Lives;
        simulation.TestSetPlayerPosition(4, 16);
        int guard = 0;
        while (simulation.Lives == lives && guard++ < 400)
        {
            simulation.Tick(FrameInput.None);
        }

        Assert.Equal(lives - 1, simulation.Lives);
        guard = 0;
        while ((simulation.GameState & 0x80) != 0 && guard++ < 80)
        {
            simulation.Tick(FrameInput.None);
        }

        HideRobots(simulation);
        for (int i = 0; i < 16; i++)
        {
            simulation.Tick(FrameInput.None);
        }

        Assert.Equal(lives - 1, simulation.Lives);
        Assert.True(simulation.PlayerAnimationIndex < CartridgeData.PlayerDeathAnim);
    }

    [Fact]
    public void Playfield_overlap_starts_death()
    {
        var simulation = new Simulation();
        simulation.AdvanceToPlay();
        simulation.TestForcePlaying();
        simulation.TestSetPlayerPosition(4, 16);
        simulation.Tick(FrameInput.None);
        simulation.Tick(FrameInput.None);
        Assert.True(simulation.PlayerAnimationIndex >= CartridgeData.PlayerDeathAnim);
    }

    private static void HideRobots(Simulation simulation)
    {
        for (int i = 0; i < CartridgeData.MaxRobots; i++)
        {
            simulation.TestSetRobotVert(i, 0x7F);
        }
    }
}
