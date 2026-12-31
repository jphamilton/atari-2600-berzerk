using Berzerk.Core;

namespace Berzerk.Core.Tests;

public sealed class OttoTests
{
    [Fact]
    public void Otto_stays_parked_until_the_launch_timer_reaches_three()
    {
        var simulation = new Simulation();
        simulation.AdvanceToPlay();
        simulation.TestForcePlaying();
        Assert.Equal(0, simulation.EvilOttoLaunchTimer);
        Assert.False(simulation.OttoVisible);
    }

    [Fact]
    public void Launched_otto_kills_the_player_on_an_overlapping_even_frame()
    {
        var simulation = new Simulation();
        simulation.AdvanceToPlay();
        simulation.TestForcePlaying();
        simulation.TestSetPlayerPosition(40, 40);
        simulation.TestSetOtto(40, 40, 3);
        if ((simulation.FrameCount & 1) != 0)
        {
            simulation.Tick(FrameInput.None);
        }

        simulation.Tick(FrameInput.None);
        Assert.True(simulation.PlayerAnimationIndex >= CartridgeData.PlayerDeathAnim);
    }

    [Fact]
    public void Launched_otto_steps_only_on_even_frames()
    {
        Simulation simulation = WithOtto(selection: 3);
        int steps = 0;
        for (int i = 0; i < 60; i++)
        {
            byte before = simulation.OttoHoriz;
            byte beforeVert = simulation.OttoVert;
            bool odd = (simulation.FrameCount & 1) != 0;
            simulation.Tick(FrameInput.None);
            if (odd)
            {
                Assert.Equal(before, simulation.OttoHoriz);
                Assert.Equal(beforeVert, simulation.OttoVert);
            }

            steps += Math.Abs(simulation.OttoHoriz - before);
        }

        Assert.InRange(steps, 20, 30);
    }

    [Fact]
    public void Otto_squashes_at_the_bottom_of_a_bounce_without_chasing()
    {
        Simulation simulation = WithOtto(selection: 3);
        int squashes = 0;
        byte previousGraphic = 1;
        for (int i = 0; i < 100; i++)
        {
            byte before = simulation.OttoHoriz;
            FrameSnapshot frame = simulation.Tick(FrameInput.None);
            if (frame.OttoGraphicOffset == 14 && previousGraphic != 14)
            {
                squashes++;
                Assert.Equal(before, frame.OttoHoriz);
            }

            previousGraphic = frame.OttoGraphicOffset;
        }

        Assert.True(squashes > 1);
    }

    [Fact]
    public void Rebound_variation_restarts_the_launch_timer_when_a_missile_hits_otto()
        => Assert.Equal(2, TimerAfterShootingOtto(selection: 2));

    [Fact]
    public void Invincible_otto_ignores_a_missile()
        => Assert.Equal(3, TimerAfterShootingOtto(selection: 3));

    private static byte TimerAfterShootingOtto(int selection)
    {
        Simulation simulation = WithOtto(selection);
        simulation.TestSetPlayerPosition(40, 40);
        simulation.TestSetOtto(60, 40, 3);
        simulation.Tick(new FrameInput(Right: true, Fire: true));
        Assert.NotEqual(0, simulation.PlayerMissileFlightTime);
        for (int i = 0; i < 40 && simulation.PlayerMissileFlightTime != 0; i++)
        {
            simulation.Tick(FrameInput.None);
        }

        Assert.Equal(0, simulation.PlayerMissileFlightTime);
        Assert.InRange(simulation.PlayerMissileHoriz, 50, 70);
        return simulation.EvilOttoLaunchTimer;
    }

    private static Simulation WithOtto(int selection)
    {
        var simulation = new Simulation();
        simulation.AdvanceToPlay();
        for (int i = 0; i < 2000 && simulation.GameSelection != selection; i++)
        {
            simulation.Tick(new FrameInput(Select: true));
        }

        simulation.Tick(new FrameInput(Reset: true));
        simulation.AdvanceToPlay();
        simulation.TestForcePlaying();
        simulation.TestSetPlayerPosition(120, 100);
        simulation.TestSetOtto(30, 20, 3);
        return simulation;
    }
}
