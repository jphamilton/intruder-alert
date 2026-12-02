using Audio;

namespace TestHarness;

static class Program
{
    const int SampleRate = 44100;
    const int BufferSamples = 2048;

    static int Main()
    {
        PlayRandom();
        return 0;
    }

    static void PlayRandom()
    {
        var audio = new BerzerkAudio(SampleRate);
        var speech = new SpeechSequencer(audio, SampleRate, BufferSamples);
        var effects = new FXSequencer(audio, SampleRate, BufferSamples);

        bool playSpeech = Random.Shared.Next(2) == 0;
        Phrase? phrase = null;

        if (playSpeech)
        {
            phrase = Phrases.GetRandomPhrase();
        }
        else
        {
            effects.Start(SoundFX.GetRandomEffect);
        }

        PlayLoop(buffer =>
        {
            bool finished = playSpeech
                ? speech.Play(phrase!, buffer)
                : effects.Play(buffer);

            if (!finished)
            {
                return;
            }

            playSpeech = Random.Shared.Next(2) == 0;

            if (playSpeech)
            {
                phrase = Phrases.GetRandomPhrase();
            }
            else
            {
                effects.Start(SoundFX.GetRandomEffect);
            }
        });
    }

    static void PlayLoop(Action<short[]> fillBuffer)
    {
        using var playback = new StreamingPlayback(SampleRate, BufferSamples, fillBuffer);
        playback.Run();
    }
}
