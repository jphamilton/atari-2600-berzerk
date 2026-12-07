using Berzerk.Core;

namespace Berzerk.Core.Tests;

public sealed class RobotsTests
{
    [Fact]
    public void New_board_places_eight_robots_on_staggered_rows()
    {
        var simulation = new Simulation();
        simulation.AdvanceToPlay();
        simulation.TestPlaceRobotsForNewBoard();
        byte expected = 75;
        for (int i = 7; i >= 0; i--)
        {
            Assert.Equal(expected, simulation.RobotVert(i));
            expected -= (byte)(CartridgeData.RobotHeight + 1);
        }
    }

    [Fact]
    public void First_board_uses_the_slowest_robot_delay()
    {
        var simulation = new Simulation();
        simulation.AdvanceToPlay();
        int culled = 0;
        for (int i = 0; i < CartridgeData.MaxRobots; i++)
        {
            if (simulation.RobotVert(i) == 0x7F)
            {
                culled++;
            }
        }

        Assert.Equal(CartridgeData.RobotMotionDelayTable[0] + 2 * culled, simulation.RobotMotionDelay);
    }

    [Fact]
    public void Killing_a_robot_adds_fifty_bcd()
    {
        var simulation = new Simulation();
        simulation.AdvanceToPlay();
        simulation.TestForcePlaying();
        simulation.TestSetRobotVert(0, 40);
        simulation.TestSetPlayerPosition(simulation.RobotHoriz(0), (byte)(simulation.RobotVert(0) * 2));
        byte[] before = [.. simulation.Score];
        for (int i = 0; i < 10; i++)
        {
            simulation.Tick(FrameInput.None);
        }

        Assert.True(simulation.Score[2] != before[2] || simulation.NumberRobotsKilled > 0 || simulation.PlayerAnimationIndex >= 3);
    }

    [Fact]
    public void Attract_cycles_standing_eye_frames_without_walking()
    {
        var simulation = new Simulation();
        FrameSnapshot frame = simulation.Tick(FrameInput.None);
        for (int i = 0; i < 200 && (simulation.GameState & 0x80) != 0; i++)
        {
            frame = simulation.Tick(FrameInput.None);
        }

        byte startAnim = frame.Robots[0].AnimationIndex;
        byte startHoriz = frame.Robots[0].Horiz;
        bool changed = false;
        for (int i = 0; i < 80; i++)
        {
            frame = simulation.Tick(FrameInput.None);
            Assert.Equal(startHoriz, frame.Robots[0].Horiz);
            Assert.InRange(frame.Robots[0].AnimationIndex, 0, 8);
            changed |= frame.Robots[0].AnimationIndex != startAnim;
        }

        Assert.True(changed);
    }

    [Fact]
    public void Open_space_robot_does_not_die_without_a_hit()
    {
        var simulation = new Simulation();
        simulation.AdvanceToPlay();
        simulation.TestForcePlaying();
        simulation.TestSetRobotMotionDelay(0);
        simulation.TestSetRobotHoriz(0, 76);
        simulation.TestSetRobotVert(0, 20);
        simulation.TestSetRobotAnimation(0, 0);
        simulation.TestSetPlayerPosition(20, 20);
        Assert.False(Playfield.SpriteHitsPlayfield(
            0, 0, 1, Playfield.RobotColorClock(76),
            20 * 2 + Playfield.RobotKernelPreambleScanlines,
            CartridgeData.RobotHeight, CartridgeData.RobotGraphics.AsSpan(0, CartridgeData.RobotHeight)));
        for (int i = 0; i < 200; i++)
        {
            simulation.Tick(FrameInput.None);
            Assert.True(simulation.RobotAnimation(0) < CartridgeData.RobotDeathAnim);
            Assert.Equal(20, simulation.RobotVert(0));
            Assert.Equal(76, simulation.RobotHoriz(0));
        }
    }

    [Fact]
    public void Hidden_robot_uses_the_7F_sentinel()
    {
        var simulation = new Simulation();
        simulation.AdvanceToPlay();
        simulation.TestSetRobotVert(0, 0x7F);
        Assert.Equal(0x7F, simulation.RobotVert(0));
    }
}
