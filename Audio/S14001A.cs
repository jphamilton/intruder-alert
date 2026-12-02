namespace Audio;

public class S14001A
{
    private readonly byte[] _speechRom;
    private readonly int _sampleRate;

    private enum State
    {
        Idle,
        WordWait,
        CwarMsb,
        CwarLsb,
        DarMsb,
        CtrlBits,
        Play,
        Delay
    }

    // Two-phase registers. Phase 2 is the copy used by the next phase 1, which is also what the DAC holds.
    private bool _phase1;
    private State _stateP1 = State.Idle;
    private State _stateP2 = State.Idle;
    private int _dar13To05P1;
    private int _dar13To05P2;
    private int _dar04To00P1;
    private int _dar04To00P2;
    private int _cwarP1;
    private int _cwarP2;
    private bool _stopP1;
    private bool _stopP2;
    private bool _voicedP1;
    private bool _voicedP2;
    private bool _silenceP1;
    private bool _silenceP2;
    private int _lengthP1;
    private int _lengthP2;
    private int _xRepeatP1;
    private int _xRepeatP2;
    private int _deltaOldP1;
    private int _deltaOldP2;
    private bool _dar04To00CarryP2;
    private bool _ppqCarryP2;
    private bool _repeatCarryP2;
    private bool _lengthCarryP2;
    private int _romAddrP1;
    private int _romAddrP2;
    private bool _busyP1;
    private bool _start;
    private byte _word;
    private int _outputP1 = 7;
    private int _outputP2 = 7;
    private bool _capturedControl;

    private double _clockRate;
    private double _volume;
    private double _sampleAccumulator;

    // 10 MHz master / 4. The VSU-1000 then divides by (9..16) and by 8.
    private const double SpeechSourceClock = 2_500_000.0;

    // PLA magnitude indexed [currentDelta, oldDelta]. Sign is a separate add/subtract.
    private static readonly byte[,] Increments =
    {
        { 3, 3, 1, 1 },
        { 1, 1, 0, 0 },
        { 0, 0, 1, 1 },
        { 1, 1, 3, 3 }
    };

    /// <summary>
    /// Initializes the TSI S14001A speech synthesizer.
    /// </summary>
    /// <param name="speechRom">Berzerk/Frenzy speech ROM. Addresses are 12-bit.</param>
    /// <param name="sampleRate">Output PCM sample rate (typically 44100).</param>
    public S14001A(byte[] speechRom, int sampleRate = 44100)
    {
        if (speechRom == null || speechRom.Length == 0)
        {
            throw new ArgumentException("Speech ROM data cannot be empty.", nameof(speechRom));
        }

        _speechRom = speechRom;
        _sampleRate = sampleRate;

        // Same write the game performs at reset: volume 0, slowest clock.
        ApplyVolumeAndClock(0x00);
    }

    /// <summary>
    /// True while a word is latched or the chip is speaking. Cleared when the sequencer returns to Idle.
    /// </summary>
    public bool IsBusy => _busyP1;

    /// <summary>
    /// First control byte latched for the current word. Zero until that byte has been read.
    /// </summary>
    internal byte FirstControlByte { get; private set; }

    /// <summary>
    /// Latches a 6-bit word and pulses START.
    /// </summary>
    public void Speak(byte wordIndex)
    {
        _word = (byte)(wordIndex & 0x3F);
        _stateP1 = State.WordWait;
        _start = false;
        _busyP1 = true;
        _capturedControl = false;
        FirstControlByte = 0;
    }

    /// <summary>
    /// Latches a Berzerk word and pulses START. Pitch is a separate port $44 write.
    /// </summary>
    public void Speak(BerzerkWord word) => Speak((byte)word);

    /// <summary>
    /// Emulates a Z80 write to Berzerk I/O port $44.
    /// Bits 7-6 select the command: 00 speaks the word in bits 5-0, 01 sets volume (bits 5-3) and clock (bits 2-0).
    /// Commands 10 and 11 are not connected on the VSU-1000.
    /// </summary>
    public void WritePort44(byte data)
    {
        switch ((data >> 6) & 0x03)
        {
            case 0:
                Speak((byte)(data & 0x3F));
                break;
            case 1:
                ApplyVolumeAndClock(data);
                break;
        }
    }

    /// <summary>
    /// Advances the speech synthesizer and writes 16-bit PCM into the buffer.
    /// </summary>
    public void RenderSamples(short[] buffer, int offset, int count, bool mixWithExisting = true)
    {
        double clocksPerSample = _clockRate / _sampleRate;

        for (int i = 0; i < count; i++)
        {
            _sampleAccumulator += clocksPerSample;
            while (_sampleAccumulator >= 1.0)
            {
                _sampleAccumulator -= 1.0;
                Clock();
            }

            double normalized = (_outputP2 - 7) / 8.0 * _volume;
            short sample = (short)Math.Clamp(Math.Round(normalized * short.MaxValue), short.MinValue, short.MaxValue);

            if (mixWithExisting)
            {
                int mixed = buffer[offset + i] + sample;
                buffer[offset + i] = (short)Math.Clamp(mixed, short.MinValue, short.MaxValue);
            }
            else
            {
                buffer[offset + i] = sample;
            }
        }
    }

    private void ApplyVolumeAndClock(byte data)
    {
        _volume = ((data >> 3) & 0x07) / 7.0;
        int divisor = 16 - (data & 0x07);
        _clockRate = SpeechSourceClock / divisor / 8.0;
    }

    private void Clock()
    {
        if (_phase1)
        {
            _phase1 = false;

            _stateP2 = _stateP1;
            _dar13To05P2 = _dar13To05P1;
            _dar04To00P2 = _dar04To00P1;
            _cwarP2 = _cwarP1;
            _stopP2 = _stopP1;
            _voicedP2 = _voicedP1;
            _silenceP2 = _silenceP1;
            _lengthP2 = _lengthP1;
            _xRepeatP2 = _xRepeatP1;
            _deltaOldP2 = _deltaOldP1;
            _outputP2 = _outputP1;
            _romAddrP2 = _romAddrP1;

            _dar04To00CarryP2 = _dar04To00P2 == 0x1F;
            _ppqCarryP2 = _dar04To00CarryP2 && (_lengthP2 & 0x03) == 0x03;
            _repeatCarryP2 = _ppqCarryP2 && (_lengthP2 & 0x0C) == 0x0C;
            _lengthCarryP2 = _repeatCarryP2 && _lengthP2 == 0x7F;
            return;
        }

        _phase1 = true;

        switch (_stateP1)
        {
            case State.Idle:
                _outputP1 = 7;
                if (_start)
                {
                    _stateP1 = State.WordWait;
                }

                _busyP1 = false;
                break;

            case State.WordWait:
                // Word number is placed in DAR bits 3..8, which is the word index times two.
                _dar13To05P1 = (_word & 0x3C) >> 2;
                _dar04To00P1 = (_word & 0x03) << 3;
                _romAddrP1 = (_dar13To05P1 << 3) | (_dar04To00P1 >> 2);
                _outputP1 = 7;
                _stateP1 = _start ? State.WordWait : State.CwarMsb;
                _busyP1 = true;
                break;

            case State.CwarMsb:
                _cwarP1 = ReadMem(_romAddrP2) << 4;
                _dar04To00P1 += 4;
                if (_dar04To00P1 >= 32)
                {
                    _dar04To00P1 = 0;
                }

                _romAddrP1 = (_dar13To05P1 << 3) | (_dar04To00P1 >> 2);
                _outputP1 = 7;
                _stateP1 = _start ? State.WordWait : State.CwarLsb;
                break;

            case State.CwarLsb:
                _cwarP1 = _cwarP2 | (ReadMem(_romAddrP2) >> 4);
                _romAddrP1 = _cwarP1;
                _outputP1 = 7;
                _stateP1 = _start ? State.WordWait : State.DarMsb;
                break;

            case State.DarMsb:
                _dar13To05P1 = ReadMem(_romAddrP2) << 1;
                _dar04To00P1 = 0;
                _cwarP1++;
                _romAddrP1 = _cwarP1;
                _outputP1 = 7;
                _stateP1 = _start ? State.WordWait : State.CtrlBits;
                break;

            case State.CtrlBits:
                {
                    byte data = ReadMem(_romAddrP2);
                    if (!_capturedControl)
                    {
                        FirstControlByte = data;
                        _capturedControl = true;
                    }

                    _stopP1 = (data & 0x80) != 0;
                    _voicedP1 = (data & 0x40) != 0;
                    _silenceP1 = (data & 0x20) != 0;
                    _xRepeatP1 = data & 0x03;
                    _lengthP1 = (data & 0x1F) << 2;
                    _dar04To00P1 = 0;
                    _cwarP1++;
                    _romAddrP1 = (_dar13To05P1 << 3) | (_dar04To00P1 >> 2);
                    _outputP1 = 7;
                    _stateP1 = _start ? State.WordWait : State.Play;
                    break;
                }

            case State.Play:
                {
                    int delta = Mux8To2(_voicedP2, _lengthP2 & 0x03, _dar04To00P2 & 0x03, ReadMem(_romAddrP2));
                    CalculateIncrement(
                        _voicedP2,
                        _lengthP2 & 0x03,
                        _dar04To00P2 == 0,
                        delta,
                        _deltaOldP2,
                        out _deltaOldP1,
                        out int increment,
                        out bool add);
                    _outputP1 = CalculateOutput(
                        _voicedP2,
                        _silenceP2,
                        _lengthP2 & 0x03,
                        _dar04To00P2 == 0,
                        _outputP2,
                        increment,
                        add);

                    _dar04To00P1++;
                    if (_dar04To00CarryP2)
                    {
                        _dar04To00P1 = 0;
                        _lengthP1++;
                        if (_lengthP1 >= 0x80)
                        {
                            _lengthP1 = 0;
                        }
                    }

                    if (_voicedP2 && _repeatCarryP2)
                    {
                        _lengthP1 &= 0x70;
                        _lengthP1 |= _xRepeatP1 << 2;
                        _dar13To05P1++;
                        if (_dar13To05P1 >= 0x200)
                        {
                            _dar13To05P1 = 0;
                        }
                    }

                    if (!_voicedP2 && _dar04To00CarryP2)
                    {
                        _dar13To05P1++;
                        if (_dar13To05P1 >= 0x200)
                        {
                            _dar13To05P1 = 0;
                        }
                    }

                    int lowAddress = _dar04To00P1;
                    if (_voicedP2 && (_lengthP1 & 0x01) != 0)
                    {
                        lowAddress ^= 0x1F;
                    }

                    _romAddrP1 = (_dar13To05P1 << 3) | (lowAddress >> 2);

                    if (_start)
                    {
                        _stateP1 = State.WordWait;
                    }
                    else if (_stopP2 && _lengthCarryP2)
                    {
                        _stateP1 = State.Delay;
                    }
                    else if (_lengthCarryP2)
                    {
                        _stateP1 = State.DarMsb;
                        _romAddrP1 = _cwarP1;
                    }
                    else
                    {
                        _stateP1 = State.Play;
                    }

                    break;
                }

            case State.Delay:
                _outputP1 = 7;
                _stateP1 = _start ? State.WordWait : State.Idle;
                break;
        }
    }

    private static int Mux8To2(bool voiced, int quarter, int deltaAddress, int romData)
    {
        if (voiced && (quarter & 0x01) != 0)
        {
            deltaAddress ^= 0x03;
        }

        int shift = (~deltaAddress << 1) & 0x06;
        return (romData >> shift) & 0x03;
    }

    private static void CalculateIncrement(
        bool voiced,
        int quarter,
        bool quarterStart,
        int delta,
        int deltaOld,
        out int deltaOldNext,
        out int increment,
        out bool add)
    {
        // The old delta presented to the PLA is forced to 2 at the start of each pitch period.
        if (quarter == 0 && quarterStart)
        {
            deltaOld = 2;
        }

        bool mirror = (quarter & 0x01) != 0;
        if (!voiced || !mirror)
        {
            increment = Increments[delta, deltaOld];
            add = delta >= 0x02;
        }
        else
        {
            increment = Increments[deltaOld, delta];
            add = deltaOld < 0x02;
        }

        deltaOldNext = delta;
        if (voiced && quarterStart && mirror)
        {
            increment = 0;
        }
    }

    private static int CalculateOutput(bool voiced, bool silence, int quarter, bool quarterStart, int lastOutput, int increment, bool add)
    {
        // Voiced quarters 2 and 3 hold the DAC at rest. That silent half is the pitch period.
        if (silence || (voiced && (quarter & 0x02) != 0))
        {
            return 7;
        }

        if (quarter == 0 && quarterStart)
        {
            lastOutput = 7;
        }

        int value = lastOutput;
        if (!add)
        {
            value ^= 0x0F;
        }

        value += increment;
        if (value > 15)
        {
            value = 15;
        }

        if (!add)
        {
            value ^= 0x0F;
        }

        return value;
    }

    private byte ReadMem(int offset)
    {
        offset &= 0x0FFF;
        return (uint)offset < (uint)_speechRom.Length ? _speechRom[offset] : (byte)0xFF;
    }
}