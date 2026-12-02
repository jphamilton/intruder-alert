using Audio;

namespace TestHarness;

public class FXSequencer(BerzerkAudio audio, int sampleRate, int bufferSamples)
{
    private BerzerkSoundScript _script = new();
    private double _samplesPerNmi = BerzerkSoundScript.SamplesPerNmi(sampleRate);
    private double _samplesIntoNmi = 0;
    private int _silenceSamples = 0;

    public void Start(Func<BerzerkEffect> getEffect)
    {
        BerzerkEffect effect = getEffect();
        Console.WriteLine($"[FX] {effect.Name()}");
        _script.Start(effect);
    }

    public bool Play(short[] buffer)
    {
        int position = 0;
        while (position < buffer.Length)
        {
            if (_samplesIntoNmi >= _samplesPerNmi)
            {
                bool wasRunning = _script.IsRunning;

                if (wasRunning)
                {
                    _script.StepNmi(audio);
                }

                _samplesIntoNmi -= _samplesPerNmi;

                if (wasRunning && !_script.IsRunning)
                {
                    _silenceSamples = sampleRate / 2;
                }

                continue;
            }

            if (!_script.IsRunning && _silenceSamples == 0)
            {
                audio.RenderSamples(buffer, position, buffer.Length - position);
                return true;
            }

            int samples = (int)Math.Floor(_samplesPerNmi - _samplesIntoNmi);

            if (samples < 1)
            {
                samples = 1;
            }

            samples = Math.Min(samples, buffer.Length - position);

            if (!_script.IsRunning && _silenceSamples > 0)
            {
                samples = Math.Min(samples, _silenceSamples);
            }

            audio.RenderSamples(buffer, position, samples);

            position += samples;
            _samplesIntoNmi += samples;

            if (!_script.IsRunning)
            {
                _silenceSamples = Math.Max(0, _silenceSamples - samples);
            }
        }

        return !_script.IsRunning && _silenceSamples == 0;
    }
}
