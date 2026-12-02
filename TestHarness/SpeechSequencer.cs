using Audio;

namespace TestHarness;

public class SpeechSequencer(BerzerkAudio audio, int sampleRate, int bufferSamples)
{
    private int _silenceSamplesRemaining;
    private bool _wasSpeaking;

    public bool Play(Phrase phrase, short[] buffer)
    {
        bool finished = false;

        if (!audio.SpeechBusy && _silenceSamplesRemaining == 0)
        {
            if (!phrase.HasNextWord())
            {
                _silenceSamplesRemaining = sampleRate;
            }
            else
            {
                var (word, divisorSelect) = phrase.NextWord();
                audio.Write(Offset.Speech, (byte)word, divisorSelect);
            }
        }

        bool speaking = audio.SpeechBusy;

        if (speaking != _wasSpeaking)
        {
            _wasSpeaking = speaking;

            if (speaking)
            {
                Console.WriteLine($"[S14001A] BUSY = 1 Speaking: {phrase}");
            }
            else
            {
                Console.WriteLine("[S14001A] BUSY = 0 (Done)");
            }
        }

        if (!audio.SpeechBusy && _silenceSamplesRemaining > 0)
        {
            _silenceSamplesRemaining = Math.Max(0, _silenceSamplesRemaining - bufferSamples);

            if (_silenceSamplesRemaining == 0)
            {
                finished = true;
            }
        }

        audio.RenderSamples(buffer, 0, buffer.Length);

        return finished;
    }
}
