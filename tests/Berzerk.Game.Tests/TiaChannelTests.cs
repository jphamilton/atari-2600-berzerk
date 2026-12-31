namespace Berzerk.Game.Tests;

public sealed class TiaChannelTests
{
    [Fact]
    public void Mode_ten_is_a_thirty_one_step_wave()
    {
        var channel = new TiaChannel { Control = 10 };
        int highs = 0;
        for (int i = 0; i < 31; i++)
        {
            channel.Clock();
            highs += channel.Output;
        }

        Assert.Equal(18, highs);
        channel.Clock();
        Assert.Equal(1, channel.Output);
    }

    [Fact]
    public void Mode_zero_holds_high()
    {
        var channel = new TiaChannel();
        for (int i = 0; i < 20; i++)
        {
            channel.Clock();
            Assert.Equal(1, channel.Output);
        }
    }

    [Fact]
    public void Mode_thirteen_steps_every_third_clock()
    {
        var channel = new TiaChannel { Control = 13 };
        channel.Clock();
        Assert.Equal(0, channel.Output);
        channel.Clock();
        Assert.Equal(0, channel.Output);
        channel.Clock();
        Assert.Equal(1, channel.Output);
    }

    [Fact]
    public void Divider_holds_the_pattern_for_audf_plus_one_clocks()
    {
        var channel = new TiaChannel { Control = 4, Frequency = 1 };
        channel.Clock();
        Assert.Equal(1, channel.Output);
        channel.Clock();
        Assert.Equal(1, channel.Output);
        channel.Clock();
        Assert.Equal(0, channel.Output);
    }
}

public sealed class TiaAudioQueueTests
{
    [Fact]
    public void Cold_start_fills_the_queue()
    {
        AudioQueueStep step = TiaAudio.Plan(0, TiaAudio.OutputRate, 0);
        Assert.Equal(TiaAudio.QueueAhead * TiaAudio.SamplesPerUpdate, step.SamplesToWrite);
    }

    [Fact]
    public void A_short_remainder_waits_until_it_fills_a_buffer()
    {
        Assert.Equal(0, TiaAudio.WholeSamples(TiaAudio.SamplesPerUpdate - 1, TiaAudio.BufferCount));
        Assert.Equal(TiaAudio.SamplesPerUpdate, TiaAudio.WholeSamples(TiaAudio.SamplesPerUpdate + 1, TiaAudio.BufferCount));
        Assert.Equal(0, TiaAudio.WholeSamples(TiaAudio.SamplesPerUpdate * 2, 0));
    }

    [Fact]
    public void The_next_frame_replaces_what_the_device_consumed()
    {
        long queued = (long)TiaAudio.QueueAhead * TiaAudio.SamplesPerUpdate;
        AudioQueueStep step = TiaAudio.Plan(TiaAudio.SamplesPerUpdate, TiaAudio.OutputRate, queued);
        Assert.Equal(TiaAudio.SamplesPerUpdate, step.SamplesToWrite);
    }

    [Fact]
    public void A_pause_refills_the_queue_instead_of_playing_the_gap_faster()
    {
        long queued = (long)TiaAudio.QueueAhead * TiaAudio.SamplesPerUpdate;
        long elapsed = (long)TiaAudio.OutputRate * 5;
        AudioQueueStep step = TiaAudio.Plan(elapsed, TiaAudio.OutputRate, queued);
        Assert.Equal(elapsed, step.SamplesSubmitted);
        Assert.Equal(TiaAudio.QueueAhead * TiaAudio.SamplesPerUpdate, step.SamplesToWrite);
    }

    [Fact]
    public void A_refresh_slower_than_the_sample_rate_keeps_the_queue_full()
    {
        const long ticksPerSecond = 10_000_000;
        long frameTicks = ticksPerSecond * 1001 / 60_000;
        long target = (long)TiaAudio.QueueAhead * TiaAudio.SamplesPerUpdate;
        long elapsed = 0;
        long submitted = 0;
        for (int frame = 0; frame < 8000; frame++)
        {
            elapsed += frameTicks;
            AudioQueueStep step = TiaAudio.Plan(elapsed, ticksPerSecond, submitted);
            submitted = step.SamplesSubmitted + step.SamplesToWrite;
        }

        long queued = submitted - elapsed * TiaAudio.OutputRate / ticksPerSecond;
        Assert.InRange(queued, target - 1, target);
    }

    [Fact]
    public void Two_loud_channels_mix_without_clipping()
    {
        Assert.Equal(TiaAudio.Mix(15, 0) * 2, TiaAudio.Mix(15, 15));
        Assert.True(TiaAudio.Mix(15, 15) > TiaAudio.Mix(15, 14));
        Assert.Equal(0, TiaAudio.Mix(0, 0));
    }
}
