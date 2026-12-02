namespace Audio;

public static class BerzerkSpeechRom
{
    private const string _speechRoms = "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hqVmf2ZiZmmH1bgvJ5he2Qfh4b9ehH+KQfVor+Rhfp0H4Ho/4Ri+GgbgqK+agL55B6Fpr5pZmJZ2VvQ/eUvQ9K0L4D8+ErQuC4P0P4qC8D8DtKwv0LwtS8C4qD8pjWeZiqC4LyolmphnoekvZmJmZ2Z5mZ6YpiaXNc2J2KKNcyjXNaYonNcpcylzKM2MnWijMpijXHNZnYqGaWaYnYo112MoymWjYnWjKWil1zXKMoopimXKaYyaXKNjWl1zXNcyijWaKYo1yaMyijYo1zKMo1zXNddmd1lmcmF6rsGp6kPgsD4/xdS+HEb0Li/Q+aQ/AuS4P8T4K0LwpfUvmWcXmJ3V9S9mZlaZ2aWnel2XVpnlpmndZ5mFlqZoejuJiqKF5aR6f5hejsD0tC5/wPxoLwPguD91qT0PV4P0P6GltH0fQvQvqC4aDtB/Q/CeSuAfgfTsLz8GqAuCpfgvndguB5PD9D8uR9C4LW0fwi4K0OwqKwvDmdH0bS0+C9A9D4KwtPD4Pf///////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////w==";

    public static byte[] GetSpeechROMs()
    {
        return Convert.FromBase64String(_speechRoms);
    }

    public static bool Verify()
    {
        const int sampleRate = 44100;
        byte[] rom = GetSpeechROMs();
        int failures = 0;

        if (rom.Length != 0x1000 || rom[0] != 0x03 || rom[1] != 0xA0 || rom[2] != 0x04 || rom[3] != 0x40)
        {
            Console.WriteLine($"ROM header mismatch. Length={rom.Length} start={rom[0]:X2} {rom[1]:X2} {rom[2]:X2} {rom[3]:X2}");
            failures++;
        }

        int intruderPointer = ((rom[18 * 2] << 8) | rom[18 * 2 + 1]) >> 4;
        byte intruderAddress = rom[intruderPointer];
        byte intruderControl = rom[intruderPointer + 1];
        bool intruderStop = (intruderControl & 0x80) != 0;
        bool intruderVoiced = (intruderControl & 0x40) != 0;
        bool intruderSilence = (intruderControl & 0x20) != 0;
        Console.WriteLine($"Word 18 pointer={intruderPointer:X3} syllable={intruderAddress:X2} {intruderControl:X2} voiced={intruderVoiced} silence={intruderSilence} stop={intruderStop}");

        if (intruderPointer != 0x0F8 || intruderAddress != 0x87 || intruderControl != 0x49 || !intruderVoiced || intruderSilence || intruderStop)
        {
            Console.WriteLine("Word 18 does not decode to control byte 0x49 (voiced, not silence, not last).");
            failures++;
        }

        var speech = new S14001A(rom, sampleRate);
        var intruder = RenderWord(speech, BerzerkWord.Intruder, divisorSelect: 0, sampleRate);
        Console.WriteLine($"Intruder control={intruder.FirstControl:X2} duration={intruder.Duration:F3}s rms={intruder.Rms:F4} peak={intruder.Peak} pitchGaps={intruder.PitchGaps} zeroFraction={intruder.ZeroFraction:F3}");

        if (intruder.FirstControl != 0x49)
        {
            Console.WriteLine("Chip latched a control byte other than 0x49 for Intruder.");
            failures++;
        }

        if ((intruder.FirstControl & 0xE0) != 0x40)
        {
            Console.WriteLine("Intruder control byte is not voiced, sounding, and non-final.");
            failures++;
        }

        if (intruder.Duration < 0.35 || intruder.Duration > 3.5 || intruder.Rms < 0.02 || intruder.PitchGaps < 8)
        {
            Console.WriteLine("Intruder waveform does not look like pitched speech.");
            failures++;
        }

        var alert = RenderWord(speech, BerzerkWord.Alert, divisorSelect: 5, sampleRate);
        Console.WriteLine($"Alert control={alert.FirstControl:X2} duration={alert.Duration:F3}s rms={alert.Rms:F4} peak={alert.Peak} pitchGaps={alert.PitchGaps} zeroFraction={alert.ZeroFraction:F3}");

        if (alert.FirstControl != 0x59)
        {
            Console.WriteLine("Chip latched a control byte other than 0x59 for Alert.");
            failures++;
        }

        if (alert.Duration < 0.25 || alert.Duration > 3.0 || alert.Rms < 0.02 || alert.PitchGaps < 4)
        {
            Console.WriteLine("Alert waveform does not look like pitched speech.");
            failures++;
        }

        if (alert.Duration >= intruder.Duration)
        {
            Console.WriteLine("Alert was not shorter than Intruder at the higher clock.");
            failures++;
        }

        Console.WriteLine(failures == 0 ? "VERIFY PASS" : $"VERIFY FAIL ({failures})");

        return failures == 0;
    }

    private static WordRender RenderWord(S14001A speech, BerzerkWord word, int divisorSelect, int sampleRate)
    {
        speech.WritePort44((byte)(0x40 | (7 << 3) | (divisorSelect & 0x07)));
        speech.Speak(word);

        var samples = new List<short>(sampleRate * 4);
        short[] chunk = new short[256];
        int guard = sampleRate * 6;

        while (samples.Count < guard)
        {
            speech.RenderSamples(chunk, 0, chunk.Length, mixWithExisting: false);
            samples.AddRange(chunk);
            if (samples.Count > chunk.Length && !speech.IsBusy)
            {
                break;
            }
        }

        int voicedEnd = samples.Count;
        while (voicedEnd > 0 && samples[voicedEnd - 1] == 0)
        {
            voicedEnd--;
        }

        double sumSquares = 0;
        int peak = 0;
        int zeros = 0;
        int run = 0;
        int pitchGaps = 0;
        for (int i = 0; i < voicedEnd; i++)
        {
            int sample = samples[i];
            sumSquares += sample * (double)sample;
            peak = Math.Max(peak, Math.Abs(sample));
            if (sample == 0)
            {
                zeros++;
                run++;
            }
            else
            {
                if (run >= 120)
                {
                    pitchGaps++;
                }

                run = 0;
            }
        }

        double rms = voicedEnd == 0 ? 0 : Math.Sqrt(sumSquares / voicedEnd) / short.MaxValue;

        return new WordRender(
            speech.FirstControlByte,
            voicedEnd / (double)sampleRate,
            rms,
            peak,
            pitchGaps,
            voicedEnd == 0 ? 1 : zeros / (double)voicedEnd);
    }

    readonly record struct WordRender(byte FirstControl, double Duration, double Rms, int Peak, int PitchGaps, double ZeroFraction);
}