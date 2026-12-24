using Meitou.Game.Audio;

namespace Meitou.Tests.Audio;

/// <summary>
/// The blocks every sound output plays: the limiter's curve (docs/audio.md "Voice cap") and a mixer that throws.
/// </summary>
public class MixBlocksTests
{
    /// <summary>
    /// The sample rate of the test's blocks (Hz).
    /// </summary>
    const int SampleRate = 44100;

    /// <summary>
    /// The frames in a block, as <see cref="AudioOutput"/> asks for them.
    /// </summary>
    const int Frames = 1024;

    [Fact]
    public void A_mix_under_the_ceiling_is_left_alone()
    {
        var blocks = new MixBlocks(SampleRate, (mix, frames) =>
        {
            Assert.Equal(Frames, frames);
            for (int i = 0; i < mix.Length; i++) mix[i] = i % 2 == 0 ? 0.88f : -0.3f;
        });

        float[] block = Next(blocks);

        for (int i = 0; i < block.Length; i++) Assert.Equal(i % 2 == 0 ? 0.88f : -0.3f, block[i]);
    }

    [Fact]
    public void A_loud_mix_is_held_at_the_ceiling_and_released_over_the_next_blocks()
    {
        float left = 2f;
        var blocks = new MixBlocks(SampleRate, (mix, _) =>
        {
            for (int i = 0; i < mix.Length; i += 2) (mix[i], mix[i + 1]) = (left, left / 4);
        });

        float[] loud = Next(blocks);
        for (int i = 0; i < loud.Length; i += 2)
        {
            Assert.Equal(0.89f, loud[i], 1e-5f);
            Assert.Equal(0.89f / 4, loud[i + 1], 1e-5f);   // both sides get the louder one's gain
        }

        // The envelope falls from 2 towards 0.5 with a 0.15 s time constant, carried from block to block.
        left = 0.5f;
        for (int block = 0, frame = 0; block < 12; block++)
        {
            float[] quiet = Next(blocks);
            for (int i = 0; i < quiet.Length; i += 2)
            {
                frame++;
                double envelope = 0.5 + 1.5 * Math.Exp(-frame / (0.15 * SampleRate));
                Assert.Equal((float)(0.5 * Math.Min(1, 0.89 / envelope)), quiet[i], 2e-4f);
            }
        }
    }

    [Fact]
    public void A_sample_that_is_no_number_does_not_silence_the_blocks_after_it()
    {
        float first = float.PositiveInfinity;
        var blocks = new MixBlocks(SampleRate, (mix, _) =>
        {
            Array.Fill(mix, 0.5f);
            mix[0] = first;
        });
        Next(blocks);

        first = 0.5f;

        Assert.All(Next(blocks), sample => Assert.Equal(0.5f, sample));
    }

    [Fact]
    public void A_fault_in_the_mixer_gives_silence_from_then_on()
    {
        int calls = 0;
        var blocks = new MixBlocks(SampleRate, (mix, _) =>
        {
            calls++;
            Array.Fill(mix, 0.5f);
            if (calls == 2) throw new InvalidOperationException("test fault");
        });

        Assert.All(Next(blocks), sample => Assert.Equal(0.5f, sample));
        for (int i = 0; i < 3; i++) Assert.All(Next(blocks), sample => Assert.Equal(0f, sample));

        Assert.Equal(2, calls);
    }

    /// <summary>
    /// The next block, written over an array that still holds old samples, as the outputs reuse theirs.
    /// </summary>
    static float[] Next(MixBlocks blocks)
    {
        var mix = new float[Frames * 2];
        Array.Fill(mix, 0.7f);
        blocks.Next(mix);
        return mix;
    }
}
