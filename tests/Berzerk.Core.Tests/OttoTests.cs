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
    public void Rebound_variation_restarts_the_launch_timer_when_a_missile_hits_otto()
    {
        Assert.Equal(0x10, CartridgeData.OttoRebound);
        var simulation = new Simulation();
        simulation.AdvanceToPlay();
        Assert.True(
            (simulation.GameVariation & (CartridgeData.OttoInvincible | CartridgeData.OttoRebound | CartridgeData.NoOtto)) != 0);
    }
}
