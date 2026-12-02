namespace Audio;

public enum Offset
{
    MC6840_0 = 0,
    MC6840_1 = 1,
    MC6840_2 = 2,
    MC6840_3 = 3,
    Speech = 4,
    MC6840_5 = 5,
    EffectsLatch = 6,
    MC6840_7 = 7,
}

/// <summary>
/// Berzerk I/O ports $40-$47. Offsets 0, 1, 2, 3, 5, and 7 are the MC6840.
/// Offset 4 is the speech chip (S14001A). Offset 6 is the effects latch, selected by data bits 7-6.
/// </summary>
public sealed class BerzerkAudio
{
    const float EffectsGain = 0.33f;

    readonly ExidySound _effects;
    readonly S14001A _speech;

    private static byte VolumeAndClock(int divisorSelect) => (byte)(0x40 | (7 << 3) | (divisorSelect & 0x07));

    public BerzerkAudio(int sampleRate = 44100)
    {
        _effects = new ExidySound(sampleRate);
        _speech = new S14001A(BerzerkSpeechRom.GetSpeechROMs(), sampleRate);
    }

    public void Write(Offset offset, byte data, int divisorSelect = 1)
    {
        switch ((int)offset & 7)
        {
            case 4:
                _speech.WritePort44(VolumeAndClock(divisorSelect));
                _speech.WritePort44(data);
                break;
            case 6:
                _effects.SfxControlWrite(data >> 6, data);
                break;
            default:
                _effects.Write6840((int)offset, data);
                break;
        }
    }

    public byte Read(Offset offset)
    {
        return ((int)offset & 7) switch
        {
            4 => _speech.IsBusy ? (byte)0x00 : (byte)0x40,
            6 => 0,
            _ => _effects.Read6840((int)offset)
        };
    }

    public bool SpeechBusy => (Read(Offset.Speech) & 0x40) == 0;

    public void RenderSamples(short[] buffer, int offset, int count)
    {
        _effects.RenderSamples(buffer, offset, count);

        for (int i = 0; i < count; i++)
        {
            int scaled = (int)Math.Round(buffer[offset + i] * EffectsGain);
            buffer[offset + i] = (short)Math.Clamp(scaled, short.MinValue, short.MaxValue);
        }

        _speech.RenderSamples(buffer, offset, count, mixWithExisting: true);
    }
}