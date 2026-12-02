using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;

namespace TestHarness;

/// <summary>
/// Plays <see cref="BerzerkAudio"/> through a MonoGame dynamic sound instance.
/// Queues a few buffers before playback starts, then keeps that queue filled.
/// </summary>
sealed class StreamingPlayback : IDisposable
{
    const int QueueDepth = 3;

    readonly DynamicSoundEffectInstance _sound;
    readonly short[] _pcm;
    readonly byte[] _bytes;
    readonly Action<short[]> _fillBuffer;

    public StreamingPlayback(int sampleRate, int bufferSamples, Action<short[]> fillBuffer)
    {
        _fillBuffer = fillBuffer;
        _sound = new DynamicSoundEffectInstance(sampleRate, AudioChannels.Mono);
        _pcm = new short[bufferSamples];
        _bytes = new byte[bufferSamples * sizeof(short)];
    }

    public void Run()
    {
        FrameworkDispatcher.Update();

        for (int i = 0; i < QueueDepth; i++)
        {
            SubmitChunk();
        }

        _sound.Play();

        while (true)
        {
            FrameworkDispatcher.Update();

            while (_sound.PendingBufferCount < QueueDepth)
            {
                SubmitChunk();
            }

            Thread.Sleep(10);
        }
    }

    public void Dispose() => _sound.Dispose();

    void SubmitChunk()
    {
        _fillBuffer(_pcm);
        Buffer.BlockCopy(_pcm, 0, _bytes, 0, _bytes.Length);
        _sound.SubmitBuffer(_bytes);
    }
}
