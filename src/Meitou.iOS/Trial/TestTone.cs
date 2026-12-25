namespace Meitou.Ios.Trial;

/// <summary>
/// A soft half-second tone every two seconds, in place of the game's mixer.
/// </summary>
internal sealed class TestTone(int sampleRate)
{
    /// <summary>
    /// The tone's pitch in Hz and its loudest sample.
    /// </summary>
    private const double Pitch = 440, Loudness = 0.15;

    /// <summary>
    /// Seconds a tone lasts, and seconds from one to the next.
    /// </summary>
    private const double ToneSeconds = 0.5, PeriodSeconds = 2;

    /// <summary>
    /// The frames written so far.
    /// </summary>
    private long _frame;

    /// <summary>
    /// Adds the next frames to a block of interleaved stereo samples.
    /// </summary>
    public void Fill(float[] mix, int frames)
    {
        for (int i = 0; i < frames; i++)
        {
            float sample = SampleAt((double)_frame++ / sampleRate);
            mix[2 * i] += sample;
            mix[(2 * i) + 1] += sample;
        }
    }

    /// <summary>
    /// The sample at a time in seconds. The tone swells and fades, so that it does not click.
    /// </summary>
    private static float SampleAt(double time)
    {
        double at = time % PeriodSeconds;
        if (at >= ToneSeconds) return 0;

        return (float)(Loudness * Math.Sin(Math.PI * at / ToneSeconds) * Math.Sin(Math.Tau * Pitch * at));
    }
}
