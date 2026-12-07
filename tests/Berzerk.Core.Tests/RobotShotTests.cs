using Berzerk.Core;

namespace Berzerk.Core.Tests;

public sealed class RobotShotTests
{
    [Fact]
    public void First_board_does_not_fire_a_robot_missile()
    {
        var simulation = new Simulation();
        simulation.AdvanceToPlay();
        simulation.TestForcePlaying();
        for (int i = 0; i < 300; i++)
        {
            FrameSnapshot frame = simulation.Tick(FrameInput.None);
            Assert.False(frame.RobotMissileActive);
        }
    }

    [Fact]
    public void Aligned_robot_fires_an_axis_shot_after_the_first_board()
    {
        var simulation = new Simulation();
        simulation.AdvanceToPlay();
        simulation.TestForcePlaying();
        simulation.TestSetLevel(2);
        simulation.TestSetRobotMotionDelay(0);
        simulation.TestSetRobotHoriz(0, 96);
        simulation.TestSetRobotVert(0, 20);
        simulation.TestSetPlayerPosition(96, 100);
        bool fired = false;
        for (int i = 0; i < 400; i++)
        {
            FrameSnapshot frame = simulation.Tick(FrameInput.None);
            if (frame.RobotMissileActive)
            {
                fired = true;
                Assert.True(frame.RobotMissileDirection is 1 or 2 or 4 or 8);
                break;
            }
        }

        Assert.True(fired);
    }

    [Fact]
    public void Downward_shot_does_not_kill_the_shooter()
    {
        var simulation = new Simulation();
        simulation.AdvanceToPlay();
        simulation.TestForcePlaying();
        simulation.TestSetLevel(2);
        simulation.TestSetRobotMotionDelay(0);
        simulation.TestSetRobotHoriz(0, 96);
        simulation.TestSetRobotVert(0, 30);
        simulation.TestSetPlayerPosition(96, 150);

        bool fired = false;
        for (int i = 0; i < 400; i++)
        {
            FrameSnapshot frame = simulation.Tick(FrameInput.None);
            if (frame.RobotMissileDirection != 4)
            {
                continue;
            }

            fired = true;
            Assert.Equal(100, frame.RobotMissileHoriz);
            Assert.Equal(37, frame.RobotMissileVert);
            for (int step = 0; step < 12; step++)
            {
                simulation.Tick(FrameInput.None);
                Assert.True(simulation.RobotAnimation(0) < CartridgeData.RobotDeathAnim);
                Assert.Equal(30, simulation.RobotVert(0));
            }

            break;
        }

        Assert.True(fired);
    }

    [Fact]
    public void Robot_missile_kills_a_robot_whose_pixels_it_crosses()
    {
        var simulation = new Simulation();
        simulation.AdvanceToPlay();
        simulation.TestForcePlaying();
        simulation.TestSetLevel(2);
        simulation.TestSetRobotMotionDelay(0);
        simulation.TestSetRobotHoriz(0, 40);
        simulation.TestSetRobotVert(0, 30);
        simulation.TestSetRobotHoriz(1, 48);
        simulation.TestSetRobotVert(1, 30);
        simulation.TestSetPlayerPosition(110, 60);

        bool killed = false;
        for (int i = 0; i < 400 && !killed; i++)
        {
            simulation.Tick(FrameInput.None);
            if (simulation.RobotAnimation(1) >= CartridgeData.RobotDeathAnim)
            {
                killed = true;
            }
        }

        Assert.True(killed);
        Assert.True(simulation.RobotAnimation(0) < CartridgeData.RobotDeathAnim);
    }

    [Fact]
    public void Rightward_shot_does_not_kill_the_shooter()
    {
        Assert.False(ShooterDiesFromAxisShot(robotHoriz: 40, robotVert: 40, playerHoriz: 120, playerVert: 80, direction: 1));
    }

    [Fact]
    public void Leftward_shot_does_not_kill_the_shooter()
    {
        Assert.False(ShooterDiesFromAxisShot(robotHoriz: 96, robotVert: 30, playerHoriz: 40, playerVert: 60, direction: 2));
    }

    [Fact]
    public void Upward_shot_does_not_kill_the_shooter()
    {
        Assert.False(ShooterDiesFromAxisShot(robotHoriz: 96, robotVert: 50, playerHoriz: 96, playerVert: 20, direction: 8));
    }

    [Fact]
    public void Standing_shooter_pixels_miss_every_axis_launch()
    {
        const byte robotHoriz = 96;
        const byte robotVert = 40;
        int robotX = Playfield.RobotColorClock(robotHoriz);
        int robotTop = robotVert * 2 + Playfield.RobotKernelPreambleScanlines;
        Assert.False(Hits(1, 7, 4, 2), "left after step");
        Assert.False(Hits(11, 7, 4, 2), "right after step");
        Assert.False(Hits(4, 7, 1, 6), "down after step");
        Assert.False(Hits(4, 0, 1, 6), "up after step");

        bool Hits(int xOffset, int yOffset, int width, int height) =>
            Playfield.MissileHitsSprite(
                Playfield.SpriteColorClock(robotHoriz + xOffset), (robotVert + yOffset) * 2, width, height,
                robotX, robotTop, CartridgeData.RobotHeight, CartridgeData.RobotGraphics.AsSpan(0, CartridgeData.RobotHeight));
    }

    private static bool ShooterDiesFromAxisShot(byte robotHoriz, byte robotVert, byte playerHoriz, byte playerVert, byte direction)
    {
        var simulation = new Simulation();
        simulation.AdvanceToPlay();
        simulation.TestForcePlaying();
        simulation.TestSetLevel(2);
        simulation.TestSetRobotMotionDelay(0);
        simulation.TestSetRobotHoriz(0, robotHoriz);
        simulation.TestSetRobotVert(0, robotVert);
        simulation.TestSetPlayerPosition(playerHoriz, playerVert);

        for (int i = 0; i < 400; i++)
        {
            FrameSnapshot frame = simulation.Tick(FrameInput.None);
            if (frame.RobotMissileDirection != direction)
            {
                continue;
            }

            for (int step = 0; step < 12; step++)
            {
                simulation.Tick(FrameInput.None);
                if (simulation.RobotAnimation(0) >= CartridgeData.RobotDeathAnim)
                {
                    return true;
                }
            }

            return false;
        }

        return false;
    }
}
