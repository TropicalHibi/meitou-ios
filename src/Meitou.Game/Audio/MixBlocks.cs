namespace Meitou.Game.Audio;

/// <summary>
/// The mixer's finished blocks, for any output: <paramref name="fill"/> adds interleaved stereo samples to a cleared array and gets its frame count;
/// a fault in it silences the sound for good, and the peak limiter runs on each block. <paramref name="label"/> names the output in
/// the log.
/// </summary>
internal sealed class MixBlocks(int sampleRate, Action<float[], int> fill, string label = "output")
{
    /// <summary>
    /// The limiter's ceiling (about −1 dB) and its release time (seconds).
    /// </summary>
    const float LimitCeiling = 0.89f, LimitRelease = 0.15f;

    /// <summary>
    /// The limiter's envelope carried from one block to the next (0 after a non-finite one).
    /// </summary>
    float _limitEnvelope;

    /// <summary>
    /// Set once the mixer has thrown: from then on the blocks are silence.
    /// </summary>
    bool _failed;

    /// <summary>
    /// Writes the next block over <paramref name="mix"/>, which holds two samples a frame.
    /// </summary>
    public void Next(float[] mix)
    {
        Array.Clear(mix);

        if (!_failed)
        {
            // A fault in the mixer stops the sound, never the host: report it once and play silence from then on.
            try
            {
                fill(mix, mix.Length / 2);
            }
            catch (Exception e)
            {
                _failed = true;
                Array.Clear(mix);
                Console.Error.WriteLine($"audio     {label} stopped: {e.GetType().Name}: {e.Message}");
            }
        }

        Limit(mix);
    }

    /// <summary>
    /// A peak limiter on the finished block (Meitou's, in both modes; docs/audio.md "Voice cap"): the louder of the two sides is followed with an
    /// instant attack and a <see cref="LimitRelease"/> release, and the gain keeps it at <see cref="LimitCeiling"/>, so a big fight's sum is turned
    /// down smoothly instead of clipped hard by the 16-bit conversion. Below the ceiling it changes nothing.
    /// </summary>
    void Limit(float[] mix)
    {
        float release = MathF.Exp(-1f / (LimitRelease * sampleRate)), envelope = _limitEnvelope;
        for (int i = 0; i + 1 < mix.Length; i += 2)
        {
            float peak = MathF.Max(MathF.Abs(mix[i]), MathF.Abs(mix[i + 1]));
            envelope = peak > envelope ? peak : envelope * release + peak * (1 - release);
            if (envelope <= LimitCeiling) continue;
            float gain = LimitCeiling / envelope;
            mix[i] *= gain;
            mix[i + 1] *= gain;
        }
        _limitEnvelope = float.IsFinite(envelope) ? envelope : 0;
    }
}
