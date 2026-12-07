using Berzerk.Core;

namespace Berzerk.Core.Tests;

public sealed class SoundTests
{
    [Fact]
    public void Fire_stores_audc0_to_ten()
    {
        var simulation = new Simulation();
        simulation.AdvanceToPlay();
        simulation.TestForcePlaying();
        simulation.Tick(new FrameInput(Fire: true, Right: true));
        Assert.Equal(10, simulation.AudC0);
        Assert.Equal(0x7F, simulation.AudV0);
        Assert.Equal(0, simulation.AudF0);
    }

    [Fact]
    public void Fire_tone_goes_silent_while_the_missile_is_still_flying()
    {
        var simulation = new Simulation();
        simulation.AdvanceToPlay();
        simulation.TestForcePlaying();
        simulation.TestSetPlayerPosition(40, 20);
        simulation.Tick(new FrameInput(Fire: true, Right: true));
        bool silenced = false;
        for (int i = 0; i < 40 && simulation.PlayerMissileFlightTime != 0; i++)
        {
            simulation.Tick(FrameInput.None);
            if ((simulation.AudV0 & 0x0F) == 0)
            {
                silenced = true;
                break;
            }
        }

        Assert.True(silenced);
        Assert.NotEqual(0, simulation.PlayerMissileFlightTime);
        Assert.Equal(10, simulation.AudC0);
        while ((simulation.FrameCount & 7) != 0)
        {
            simulation.Tick(FrameInput.None);
        }

        Assert.Equal(0, simulation.AudV0 & 0x0F);
        Assert.Equal(10, simulation.AudC0);
    }

    [Fact]
    public void Select_mutes_both_channels()
    {
        var simulation = new Simulation();
        simulation.AdvanceToPlay();
        simulation.TestForcePlaying();
        simulation.Tick(new FrameInput(Select: true));
        Assert.Equal(0, simulation.AudV0);
        Assert.Equal(0, simulation.AudV1);
    }

    [Fact]
    public void Death_stores_audc0_to_eight()
    {
        var simulation = new Simulation();
        simulation.AdvanceToPlay();
        simulation.TestForcePlaying();
        simulation.TestSetPlayerPosition(4, 16);
        simulation.Tick(FrameInput.None);
        simulation.Tick(FrameInput.None);
        Assert.Equal(8, simulation.AudC0);
        Assert.Equal(14, simulation.AudV0);
    }

    [Fact]
    public void Death_exit_mutes_channel_zero()
    {
        var simulation = new Simulation();
        simulation.AdvanceToPlay();
        simulation.TestForcePlaying();
        simulation.TestSetPlayerPosition(4, 16);
        simulation.Tick(FrameInput.None);
        simulation.Tick(FrameInput.None);
        Assert.Equal(14, simulation.AudV0);
        int guard = 0;
        while ((simulation.GameState & 0x80) == 0 && guard++ < 200)
        {
            simulation.Tick(FrameInput.None);
        }

        Assert.True((simulation.GameState & 0x80) != 0);
        Assert.Equal(0, simulation.AudV0);
        while ((simulation.GameState & 0x80) != 0 && guard++ < 400)
        {
            simulation.Tick(FrameInput.None);
            Assert.Equal(0, simulation.AudV0);
        }

        Assert.Equal(0, simulation.AudV0);
    }

    [Fact]
    public void Extra_life_exit_plays_frequency_table_on_channel_zero()
    {
        var simulation = new Simulation();
        simulation.AdvanceToPlay();
        simulation.TestForcePlaying();
        for (int i = 0; i < 20; i++)
        {
            simulation.TestAddScore(CartridgeData.ShootingRobotScore);
        }

        Assert.Equal(3, simulation.GameState);
        simulation.TestBeginExit(2);
        FrameSnapshot frame = simulation.Tick(FrameInput.None);
        Assert.Equal(13, frame.AudC0);
        Assert.Equal(13, frame.AudV0);
        while (simulation.FrameCount != 8)
        {
            frame = simulation.Tick(FrameInput.None);
        }

        Assert.Equal(CartridgeData.AudioFrequencyTable[5], frame.AudF0);
        byte[] heard = new byte[5];
        heard[0] = frame.AudF0;
        for (int note = 1; note < 5; note++)
        {
            byte target = (byte)(8 * (note + 1));
            while (simulation.FrameCount != target)
            {
                frame = simulation.Tick(FrameInput.None);
            }

            heard[note] = frame.AudF0;
            Assert.Equal(13, frame.AudC0);
            Assert.Equal(13, frame.AudV0);
        }

        Assert.Equal(CartridgeData.AudioFrequencyTable[5], heard[0]);
        Assert.Equal(CartridgeData.AudioFrequencyTable[4], heard[1]);
        Assert.Equal(CartridgeData.AudioFrequencyTable[3], heard[2]);
        Assert.Equal(CartridgeData.AudioFrequencyTable[2], heard[3]);
        Assert.Equal(CartridgeData.AudioFrequencyTable[1], heard[4]);
    }

    [Fact]
    public void Exit_without_extra_life_stays_silent()
    {
        var simulation = new Simulation();
        simulation.AdvanceToPlay();
        simulation.TestForcePlaying();
        simulation.TestBeginExit(2);
        for (int i = 0; i < 50; i++)
        {
            FrameSnapshot frame = simulation.Tick(FrameInput.None);
            Assert.Equal(0, frame.AudV0);
            if ((simulation.GameState & 0x80) == 0)
            {
                break;
            }
        }
    }

    [Fact]
    public void Robot_removed_plays_descending_channel_one()
    {
        var simulation = new Simulation();
        simulation.AdvanceToPlay();
        simulation.TestForcePlaying();
        simulation.TestSetRobotHoriz(0, 40);
        simulation.TestSetRobotVert(0, 40);
        simulation.TestSetRobotAnimation(0, (byte)(CartridgeData.RobotDeathAnim + 3));
        FrameSnapshot frame = simulation.Tick(FrameInput.None);
        Assert.Equal(8, frame.AudC1);
        Assert.Equal(0x0F, frame.AudV1);
        Assert.Equal(0, frame.AudF1);
        frame = simulation.Tick(FrameInput.None);
        Assert.Equal(0x0E, frame.AudV1);
        Assert.Equal(0x01, frame.AudF1);
    }

    [Fact]
    public void Slow_robot_shot_holds_each_tone_between_steps()
    {
        var simulation = new Simulation();
        simulation.AdvanceToPlay();
        simulation.TestForcePlaying();
        simulation.TestSetLevel(2);
        simulation.TestFireRobotMissile(4, 80, 20);
        FrameSnapshot frame = simulation.Tick(FrameInput.None);
        Assert.Equal(0x0E, frame.AudC1);
        byte first = frame.AudF1;
        int held = 1;
        for (int i = 0; i < 3; i++)
        {
            frame = simulation.Tick(FrameInput.None);
            Assert.Equal(0x0E, frame.AudC1);
            Assert.Equal(first, frame.AudF1);
            held++;
        }

        Assert.True(held >= 4);
        var pitches = new List<byte> { first };
        for (int i = 0; i < 36; i++)
        {
            frame = simulation.Tick(FrameInput.None);
            Assert.Equal(0x0E, frame.AudC1);
            if (frame.AudF1 != pitches[^1])
            {
                pitches.Add(frame.AudF1);
            }
        }

        Assert.True(pitches.Count >= 5, $"held tones: {string.Join(',', pitches)}");
    }

    [Fact]
    public void Robot_removed_during_the_opening_hold_still_plays_channel_one()
    {
        var simulation = new Simulation();
        simulation.AdvanceToPlay();
        simulation.TestForcePlaying();
        simulation.TestSetInitRobotDelay(0);
        simulation.TestSetRobotHoriz(0, 40);
        simulation.TestSetRobotVert(0, 40);
        simulation.TestSetRobotAnimation(0, (byte)(CartridgeData.RobotDeathAnim + 3));
        FrameSnapshot frame = simulation.Tick(FrameInput.None);
        Assert.Equal(8, frame.AudC1);
        Assert.Equal(0x0F, frame.AudV1);
        Assert.Equal(0, frame.AudF1);
    }
}
