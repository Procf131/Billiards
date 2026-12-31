using System;

namespace Billiards.EditorTools
{
    /// <summary>
    /// Layers for endless sounds. Everything here repeats exactly after the length of the buffer, so the
    /// end flows into the beginning and no crossfade is needed to hide the seam.
    /// </summary>
    internal static class LoopSynth
    {
        /// <summary>Steady noise between two frequencies.</summary>
        public static void AddNoise(float[] buffer, float lowCut, float highCut, float amplitude, int seed)
        {
            float[] white = WhiteNoise(buffer.Length, seed);
            float highSmoothing = Smoothing(highCut);
            float lowSmoothing = Smoothing(lowCut);
            float first = 0f, second = 0f, rumble = 0f;

            // Two laps over the same noise: after the first one the filters no longer remember that they
            // started from silence, so the second lap ends in the same state it began with.
            for (int i = 0; i < buffer.Length * 2; i++)
            {
                int index = i % buffer.Length;
                first += (white[index] - first) * highSmoothing;
                second += (first - second) * highSmoothing;
                rumble += (second - rumble) * lowSmoothing;
                if (i >= buffer.Length) buffer[index] += amplitude * (second - rumble);
            }
        }

        /// <summary>A steady tone, tuned very slightly so that a whole number of waves fits the loop.</summary>
        public static void AddHum(float[] buffer, float frequency, float amplitude)
        {
            float waves = MathF.Round(frequency * buffer.Length / Synth.SampleRate);
            for (int i = 0; i < buffer.Length; i++)
            {
                // Double: after millions of samples a float phase is too coarse and the tone turns rough.
                double phase = 2.0 * Math.PI * waves * i / buffer.Length;
                buffer[i] += amplitude * (float)Math.Sin(phase);
            }
        }

        /// <summary>Lets the volume rise and fall a few times per loop. Depth 0 = steady, 1 = down to silence.</summary>
        public static void Swell(float[] buffer, int timesPerLoop, float depth)
        {
            for (int i = 0; i < buffer.Length; i++)
            {
                float wave = 0.5f + 0.5f * MathF.Cos(2f * MathF.PI * timesPerLoop * i / buffer.Length);
                buffer[i] *= 1f - depth * wave;
            }
        }

        /// <summary>
        /// Scales the loop to an average level (RMS). Peaks say little about how loud a steady sound is.
        /// </summary>
        public static float[] Finish(float[] buffer, float level)
        {
            double sum = 0.0;
            foreach (float sample in buffer) sum += sample * sample;

            float scale = level / (float)Math.Sqrt(sum / buffer.Length);
            for (int i = 0; i < buffer.Length; i++) buffer[i] *= scale;
            return buffer;
        }

        private static float[] WhiteNoise(int length, int seed)
        {
            var random = new Random(seed);
            var noise = new float[length];
            for (int i = 0; i < length; i++) noise[i] = (float)random.NextDouble() * 2f - 1f;
            return noise;
        }

        private static float Smoothing(float cutoff)
        {
            return 1f - MathF.Exp(-2f * MathF.PI * cutoff / Synth.SampleRate);
        }
    }
}
