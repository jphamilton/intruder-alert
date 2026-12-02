namespace Audio;

/// <summary>
/// Berzerk effects generator. This is the base Exidy sound device: an MC6840 and a 128-bit noise
/// shift register. The 6840 clock is 3.579545 MHz / 4, matching MAME's exidy_sound_device.
/// </summary>
public sealed class ExidySound
{
    const double CrystalHz = 3_579_545;
    const int BaseVolume = 32767 / 6;

    readonly TimerChannel[] _channels = [new TimerChannel(), new TimerChannel(), new TimerChannel()];
    readonly int[] _volume = new int[3];
    readonly uint _clocksPerSample;

    uint _clockFraction;
    byte _msbLatch;
    byte _lsbLatch;
    byte _sfxControl;
    uint _lfsrOldXor;
    uint _lfsr0 = 0xffffffff;
    uint _lfsr1 = 0xffffffff;
    uint _lfsr2 = 0xffffffff;
    uint _lfsr3 = 0xffffffff;

    public ExidySound(int sampleRate = 44100)
    {
        if (sampleRate <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(sampleRate));
        }

        _clocksPerSample = (uint)(CrystalHz / 4.0 / sampleRate * (1 << 24));
        Reset();
    }

    public void Reset()
    {
        foreach (TimerChannel channel in _channels)
        {
            channel.Control = 0;
            channel.State = 0;
            channel.Leftovers = 0;
            channel.Timer = 0;
            channel.Clocks = 0;
            channel.Counter = 0;
        }

        _volume[0] = 0;
        _volume[1] = 0;
        _volume[2] = 0;
        _clockFraction = 0;
        _msbLatch = 0;
        _lsbLatch = 0;
        _sfxControl = 0;
        _lfsrOldXor = 0;
        _lfsr0 = 0xffffffff;
        _lfsr1 = 0xffffffff;
        _lfsr2 = 0xffffffff;
        _lfsr3 = 0xffffffff;
    }

    public byte Read6840(int offset)
    {
        switch (offset & 7)
        {
            case 0:
            case 1:
                return 0;
            case 2:
            case 4:
            case 6:
                TimerChannel channel = _channels[((offset & 7) >> 1) - 1];
                _lsbLatch = channel.CounterLow;
                return channel.CounterHigh;
            default:
                return _lsbLatch;
        }
    }

    public void Write6840(int offset, byte data)
    {
        switch (offset & 7)
        {
            case 0:
                if ((_channels[1].Control & 0x01) != 0)
                {
                    _channels[0].Control = data;
                }
                else
                {
                    _channels[2].Control = data;
                }

                RejectUnsupportedMode((_channels[1].Control & 0x01) != 0 ? 0 : 2, data);
                break;

            case 1:
                _channels[1].Control = data;
                RejectUnsupportedMode(1, data);
                break;

            case 2:
            case 4:
            case 6:
                _msbLatch = data;
                break;

            case 3:
            case 5:
            case 7:
                {
                    int index = ((offset & 7) - 3) / 2;
                    TimerChannel channel = _channels[index];
                    channel.Timer = (ushort)((_msbLatch << 8) | data);
                    if ((channel.Control & 0x10) == 0)
                    {
                        channel.Counter = channel.Timer;
                    }

                    break;
                }
        }
    }

    /// <summary>
    /// Effects latch. Offset 0 is the noise-source and channel-0 mute byte.
    /// Offsets 1-3 are the three channel volumes, using bits 2-0.
    /// </summary>
    public void SfxControlWrite(int offset, byte data)
    {
        switch (offset & 3)
        {
            case 0:
                _sfxControl = data;
                break;
            case 1:
            case 2:
            case 3:
                _volume[(offset & 3) - 1] = ((data & 7) * BaseVolume) / 7;
                break;
        }
    }

    /// <summary>
    /// Writes one effects sample per buffer entry at the MAME stream level, before the 0.33 route gain.
    /// </summary>
    public void RenderSamples(short[] buffer, int offset, int count)
    {
        for (int sampleIndex = 0; sampleIndex < count; sampleIndex++)
        {
            _clockFraction += _clocksPerSample;
            int clocksThisSample = (int)(_clockFraction >> 24);
            _clockFraction &= (1u << 24) - 1;

            int sample = 0;
            // MC6840 CR1 bit 0 is the master reset. C.LOAD clears it so the timers run.
            if ((_channels[0].Control & 0x01) == 0)
            {
                bool noisy = (_channels[0].Control & _channels[1].Control & _channels[2].Control & 0x02) == 0;
                int noiseClocks = 0;

                if (noisy && (_sfxControl & 0x01) == 0)
                {
                    noiseClocks = UpdateNoise(clocksThisSample);
                }

                TimerChannel channel = _channels[0];
                uint channelClocks = channel.Clocks;
                ApplyClock(channel, (channel.Control & 0x02) != 0 ? clocksThisSample : noiseClocks);
                if (channel.State != 0 && (_sfxControl & 0x02) == 0 && (channel.Control & 0x80) != 0)
                {
                    sample += _volume[0];
                }

                if (noisy && (_sfxControl & 0x01) != 0)
                {
                    noiseClocks = UpdateNoise((int)(channel.Clocks - channelClocks));
                }

                channel = _channels[1];
                ApplyClock(channel, (channel.Control & 0x02) != 0 ? clocksThisSample : noiseClocks);
                if (channel.State != 0 && (channel.Control & 0x80) != 0)
                {
                    sample += _volume[1];
                }

                channel = _channels[2];
                int clocks = (channel.Control & 0x02) != 0 ? clocksThisSample : noiseClocks;
                if ((channel.Control & 0x01) != 0)
                {
                    clocks += channel.Leftovers;
                    channel.Leftovers = (byte)(clocks % 8);
                    clocks /= 8;
                }

                ApplyClock(channel, clocks);
                if (channel.State != 0 && (channel.Control & 0x80) != 0)
                {
                    sample += _volume[2];
                }
            }

            buffer[offset + sampleIndex] = (short)Math.Clamp(sample, short.MinValue, short.MaxValue);
        }
    }

    static void RejectUnsupportedMode(int channel, byte control)
    {
        if (((control >> 3) & 5) != 0)
        {
            throw new InvalidOperationException($"6840 channel {channel} configured for mode {(control >> 3) & 7}.");
        }
    }

    static void ApplyClock(TimerChannel channel, int clocks)
    {
        if ((channel.Control & 0x04) != 0)
        {
            while (clocks > channel.CounterLow)
            {
                clocks -= channel.CounterLow + 1;
                channel.CounterLow = (byte)channel.Timer;

                byte high = channel.CounterHigh;
                channel.CounterHigh = (byte)(high - 1);
                if (high == 0)
                {
                    channel.State = 0;
                    channel.Counter = channel.Timer;
                }
                else if (channel.CounterHigh == 0)
                {
                    channel.State = 1;
                    channel.Clocks++;
                }
            }

            channel.CounterLow = (byte)(channel.CounterLow - clocks);
            return;
        }

        while (clocks > channel.Counter)
        {
            clocks -= channel.Counter + 1;
            channel.State ^= 1;
            channel.Clocks += channel.State;
            channel.Counter = channel.Timer;
        }

        channel.Counter = (ushort)(channel.Counter - clocks);
    }

    int UpdateNoise(int clocks)
    {
        int noiseClocks = 0;
        for (int i = 0; i < clocks; i++)
        {
            uint newXor = (_lfsr3 ^ _lfsr2) >> 31;
            _lfsr3 = (_lfsr3 << 1) | (_lfsr2 >> 31);
            _lfsr2 = (_lfsr2 << 1) | (_lfsr1 >> 31);
            _lfsr1 = (_lfsr1 << 1) | (_lfsr0 >> 31);
            _lfsr0 = (_lfsr0 << 1) | (newXor ^ _lfsrOldXor);
            _lfsrOldXor = newXor;

            if ((_lfsr2 & 0x03) == 0x01)
            {
                noiseClocks++;
            }
        }

        return noiseClocks;
    }

    sealed class TimerChannel
    {
        public byte Control;
        public byte State;
        public byte Leftovers;
        public ushort Timer;
        public uint Clocks;
        public byte CounterLow;
        public byte CounterHigh;

        public ushort Counter
        {
            get => (ushort)(CounterLow | (CounterHigh << 8));
            set
            {
                CounterLow = (byte)value;
                CounterHigh = (byte)(value >> 8);
            }
        }
    }
}