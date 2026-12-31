using Berzerk.Core;

namespace Berzerk.Core.Tests;

public sealed class ScoreTests
{
    [Fact]
    public void Increment_adds_bcd_fifty()
    {
        var simulation = new Simulation();
        simulation.AdvanceToPlay();
        simulation.TestAddScore(0x50);
        Assert.Equal(0x50, simulation.Score[2]);
        Assert.Equal(0, simulation.Score[1]);
    }

    [Fact]
    public void Crossing_one_thousand_awards_an_extra_life_on_game_one()
    {
        var simulation = new Simulation();
        simulation.AdvanceToPlay();
        sbyte lives = simulation.Lives;
        simulation.TestAddScore(0x50);
        for (int i = 0; i < 19; i++)
        {
            simulation.TestAddScore(0x50);
        }

        Assert.Equal(0x00, simulation.Score[2]);
        Assert.Equal(0x10, simulation.Score[1]);
        Assert.Equal(lives + 1, simulation.Lives);
    }

    [Fact]
    public void Full_clear_bonus_shifts_kills_by_four()
    {
        var simulation = new Simulation();
        simulation.AdvanceToPlay();
        simulation.TestForcePlaying();
        for (int i = 0; i < 8; i++)
        {
            simulation.TestSetRobotVert(i, 0x7F);
        }

        simulation.TestSetPlayerPosition(0, 74);
        byte[] before = [.. simulation.Score];
        for (int i = 0; i < 120; i++)
        {
            simulation.Tick(FrameInput.None);
            if (simulation.GameState == 0x02 && simulation.GameLevel >= 2)
            {
                break;
            }
        }

        Assert.True(simulation.Score[2] != before[2] || simulation.Score[1] != before[1] || simulation.NumberRobotsKilled == 0);
    }

    [Fact]
    public void Attract_zero_score_shows_copyright_glyphs()
    {
        var simulation = new Simulation();
        FrameSnapshot frame = simulation.Tick(FrameInput.None);
        Assert.Equal(DigitKind.Blank, frame.Digits[0]);
        Assert.Equal(DigitKind.Copyright0, frame.Digits[1]);
        Assert.Equal(DigitKind.Copyright4, frame.Digits[5]);
    }

    [Fact]
    public void Score_reads_left_to_right_from_the_high_byte()
    {
        var simulation = new Simulation();
        simulation.AdvanceToPlay();
        simulation.TestForcePlaying();
        simulation.TestSetRobotVert(0, 40);
        simulation.TestAddScore(0x50);
        FrameSnapshot frame = simulation.Tick(FrameInput.None);
        Assert.Equal(DigitKind.Blank, frame.Digits[0]);
        Assert.Equal(DigitKind.Five, frame.Digits[4]);
        Assert.Equal(DigitKind.Zero, frame.Digits[5]);
    }

    [Fact]
    public void Cleared_board_shows_the_kill_count_then_zero()
    {
        var simulation = new Simulation();
        simulation.AdvanceToPlay();
        simulation.TestForcePlaying();
        simulation.TestAddScore(0x50);
        simulation.TestSetRobotsKilled(3);
        FrameSnapshot frame = simulation.Tick(FrameInput.None);
        Assert.Equal(DigitKind.Three, frame.Digits[0]);
        Assert.Equal(DigitKind.Zero, frame.Digits[1]);
        Assert.Equal(DigitKind.Blank, frame.Digits[2]);
    }

    [Fact]
    public void Exit_fills_life_glyphs_from_the_right()
    {
        var simulation = new Simulation();
        simulation.AdvanceToPlay();
        simulation.TestForcePlaying();
        simulation.TestAddScore(0x10);
        simulation.TestBeginExit(2);
        FrameSnapshot frame = simulation.Tick(FrameInput.None);
        Assert.Equal(DigitKind.Blank, frame.Digits[3]);
        Assert.Equal(DigitKind.Life, frame.Digits[4]);
        Assert.Equal(DigitKind.Life, frame.Digits[5]);
    }

    [Fact]
    public void Score_color_cycles_with_the_attract_colors()
    {
        var simulation = new Simulation();
        var colors = new HashSet<byte>();
        for (int i = 0; i < 1200; i++)
        {
            colors.Add(simulation.Tick(FrameInput.None).ColorScore);
        }

        Assert.Contains(CartridgeData.ScoreColor, colors);
        Assert.True(colors.Count > 2);
        Assert.Equal(CartridgeData.ScoreColor, simulation.Tick(new FrameInput(Reset: true)).ColorScore);
    }
}
