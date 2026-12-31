using System.Diagnostics;

using Microsoft.Xna.Framework.Audio;

namespace Berzerk.Game;

internal sealed class TiaAudio : IDisposable
{
    internal const int OutputRate = 44100;
    internal const int SamplesPerUpdate = OutputRate / 60;
    internal const int QueueAhead = 3;
    internal const int BufferCount = QueueAhead + 1;

    private const int TiaClock = 31440;
    private const int LevelScale = short.MaxValue / 30;

    private readonly DynamicSoundEffectInstance _voice = new(OutputRate, AudioChannels.Mono);
    private readonly byte[][] _buffers = new byte[BufferCount][];
    private readonly TiaChannel _ch0 = new();
    private readonly TiaChannel _ch1 = new();
    private readonly Stopwatch _clock = new();
    private int _clockError;
    private int _nextBuffer;
    private long _samplesSubmitted;
    private bool _started;

    public TiaAudio()
    {
        for (int i = 0; i < _buffers.Length; i++)
        {
            _buffers[i] = new byte[SamplesPerUpdate * 2];
        }
    }

    public void Update(byte c0, byte f0, byte v0, byte c1, byte f1, byte v1)
    {
        _ch0.Control = (byte)(c0 & 0x0F);
        _ch0.Frequency = (byte)(f0 & 0x1F);
        _ch0.Volume = (byte)(v0 & 0x0F);
        _ch1.Control = (byte)(c1 & 0x0F);
        _ch1.Frequency = (byte)(f1 & 0x1F);
        _ch1.Volume = (byte)(v1 & 0x0F);

        if (!_started)
        {
            _clock.Restart();
        }

        AudioQueueStep step = Plan(_clock.ElapsedTicks, Stopwatch.Frequency, _samplesSubmitted);
        int free = BufferCount - _voice.PendingBufferCount;
        int remaining = WholeSamples(step.SamplesToWrite, free);
        int written = 0;
        while (remaining > 0)
        {
            byte[] buffer = _buffers[_nextBuffer];
            _nextBuffer = (_nextBuffer + 1) % _buffers.Length;
            Fill(buffer);
            _voice.SubmitBuffer(buffer);
            written += SamplesPerUpdate;
            remaining -= SamplesPerUpdate;
        }

        _samplesSubmitted = step.SamplesSubmitted + written;
        if (!_started && written > 0)
        {
            _voice.Play();
            _started = true;
        }
    }

    public void Dispose() => _voice.Dispose();

    internal static AudioQueueStep Plan(long elapsedTicks, long ticksPerSecond, long samplesSubmitted)
    {
        long expected = elapsedTicks * OutputRate / ticksPerSecond;
        if (samplesSubmitted < expected)
        {
            samplesSubmitted = expected;
        }

        long queued = samplesSubmitted - expected;
        long target = (long)QueueAhead * SamplesPerUpdate;
        long due = target - queued;
        if (due < 0)
        {
            due = 0;
        }

        return new AudioQueueStep(samplesSubmitted, (int)due);
    }

    internal static int WholeSamples(int samplesDue, int freeSlots)
    {
        if (samplesDue < SamplesPerUpdate || freeSlots <= 0)
        {
            return 0;
        }

        int buffers = Math.Min(samplesDue / SamplesPerUpdate, freeSlots);
        return buffers * SamplesPerUpdate;
    }

    internal static short Mix(int level0, int level1) => (short)((level0 + level1) * LevelScale);

    private void Fill(byte[] buffer)
    {
        for (int i = 0; i < SamplesPerUpdate; i++)
        {
            _clockError += TiaClock;
            if (_clockError >= OutputRate)
            {
                _clockError -= OutputRate;
                _ch0.Clock();
                _ch1.Clock();
            }

            short sample = Mix(_ch0.Output * _ch0.Volume, _ch1.Output * _ch1.Volume);
            int offset = i * 2;
            buffer[offset] = (byte)sample;
            buffer[offset + 1] = (byte)(sample >> 8);
        }
    }
}

internal readonly record struct AudioQueueStep(long SamplesSubmitted, int SamplesToWrite);

internal sealed class TiaChannel
{
    private int _divider;
    private int _div6;
    private int _div15;
    private int _div31;
    private int _div93;
    private int _poly4 = 0x0F;
    private int _poly5 = 0x1F;
    private int _poly9 = 0x1FF;

    public byte Control { get; set; }
    public byte Frequency { get; set; }
    public byte Volume { get; set; }
    public int Output { get; private set; }

    public void Clock()
    {
        if (_divider > 0)
        {
            _divider--;
            return;
        }

        _divider = Frequency;
        switch (Control)
        {
            case 0:
            case 11:
                Output = 1;
                break;
            case 1:
                Output = Poly4();
                break;
            case 2:
                if (++_div15 >= 15)
                {
                    _div15 = 0;
                    Output = Poly4();
                }

                break;
            case 3:
                if (Poly5() != 0)
                {
                    Output = Poly4();
                }

                break;
            case 4:
            case 5:
                Output ^= 1;
                break;
            case 6:
            case 10:
                Output = _div31 < 18 ? 1 : 0;
                _div31 = _div31 == 30 ? 0 : _div31 + 1;
                break;
            case 7:
                if (Poly5() != 0)
                {
                    Output ^= 1;
                }

                break;
            case 8:
                Output = Poly9();
                break;
            case 9:
                Output = Poly5();
                break;
            case 12:
            case 13:
                if (++_div6 >= 3)
                {
                    _div6 = 0;
                    Output ^= 1;
                }

                break;
            case 14:
                Output = _div93 < 54 ? 1 : 0;
                _div93 = _div93 == 92 ? 0 : _div93 + 1;
                break;
            case 15:
                if (++_div6 >= 3)
                {
                    _div6 = 0;
                    Output = Poly5();
                }

                break;
        }
    }

    private int Poly4()
    {
        int feedback = ((_poly4 >> 1) ^ _poly4) & 1;
        _poly4 = ((_poly4 >> 1) | (feedback << 3)) & 0x0F;
        return _poly4 & 1;
    }

    private int Poly5()
    {
        int feedback = ((_poly5 >> 2) ^ _poly5) & 1;
        _poly5 = ((_poly5 >> 1) | (feedback << 4)) & 0x1F;
        return _poly5 & 1;
    }

    private int Poly9()
    {
        int feedback = ((_poly9 >> 4) ^ _poly9) & 1;
        _poly9 = ((_poly9 >> 1) | (feedback << 8)) & 0x1FF;
        return _poly9 & 1;
    }
}
