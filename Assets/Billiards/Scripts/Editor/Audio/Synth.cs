using System;

namespace Billiards.EditorTools
{
    /// <summary>
    /// Building blocks for short sounds. Every method adds one layer to a buffer of samples, so a sound is
    /// a list of layers. Plain C# without Unity, so it can also run in a console program.
    /// </summary>
    internal static class Synth
    {
        public const int SampleRate = 44100;

        // Long enough to avoid a click at the edges, too short to be heard as a fade.
        private const float EdgeFadeSeconds = 0.002f;

        public static float[] NewBuffer(float seconds)
        {
            return new float[(int)MathF.Round(seconds * SampleRate)];
        }

        /// <summary>A sine that dies away: one resonance of a struck object.</summary>
        public static void AddRing(float[] buffer, float start, float frequency, float amplitude, float decay)
        {
            AddSweep(buffer, start, frequency, frequency, amplitude, decay);
        }

        /// <summary>
        /// A ring that slides from one pitch to another. Falling pitch is what makes a low hit sound like a
        /// thump and not like a note. After "decay" seconds about a third of the amplitude is left.
        /// </summary>
        public static void AddSweep(
            float[] buffer, float start, float fromFrequency, float toFrequency, float amplitude, float decay)
        {
            float phase = 0f;
            for (int i = SampleIndex(start); i < buffer.Length; i++)
            {
                float time = (float)i / SampleRate - start;
                float envelope = MathF.Exp(-time / decay);
                buffer[i] += amplitude * envelope * MathF.Sin(phase);

                // The pitch follows the same curve as the volume: most of the fall happens at the start.
                float frequency = toFrequency + (fromFrequency - toFrequency) * envelope;
                phase += 2f * MathF.PI * frequency / SampleRate;
            }
        }

        /// <summary>Noise that dies away: the dull or scratchy part of a contact. Lower cutoff = duller.</summary>
        public static void AddNoise(float[] buffer, float start, float cutoff, float amplitude, float decay)
        {
            // A fixed seed gives the same file on every rebuild.
            var random = new Random(1234);
            float smoothing = 1f - MathF.Exp(-2f * MathF.PI * cutoff / SampleRate);
            float filtered = 0f;
            for (int i = SampleIndex(start); i < buffer.Length; i++)
            {
                float time = (float)i / SampleRate - start;
                float white = (float)random.NextDouble() * 2f - 1f;
                filtered += (white - filtered) * smoothing;
                buffer[i] += amplitude * MathF.Exp(-time / decay) * filtered;
            }
        }

        /// <summary>A soft musical note: a few harmonics, a gentle start and a slow fade.</summary>
        public static void AddNote(float[] buffer, float start, float frequency, float amplitude, float decay)
        {
            const float attack = 0.012f;
            for (int i = SampleIndex(start); i < buffer.Length; i++)
            {
                float time = (float)i / SampleRate - start;
                float envelope = MathF.Min(time / attack, 1f) * MathF.Exp(-time / decay);
                float angle = 2f * MathF.PI * frequency * time;
                float wave = MathF.Sin(angle) + 0.35f * MathF.Sin(2f * angle) + 0.12f * MathF.Sin(3f * angle);
                buffer[i] += amplitude * envelope * wave;
            }
        }

        /// <summary>Scales the loudest sample to "peak" (below 1, so nothing clips) and fades both ends to zero.</summary>
        public static float[] Finish(float[] buffer, float peak)
        {
            FadeEdges(buffer);

            float loudest = 0f;
            foreach (float sample in buffer) loudest = MathF.Max(loudest, MathF.Abs(sample));
            for (int i = 0; i < buffer.Length; i++) buffer[i] *= peak / loudest;
            return buffer;
        }

        // The start only needs a few samples: a longer fade would soften the attack of a click.
        private static void FadeEdges(float[] buffer)
        {
            const int startSamples = 6;
            int endSamples = SampleIndex(EdgeFadeSeconds);
            for (int i = 0; i < startSamples; i++) buffer[i] *= (float)i / startSamples;
            for (int i = 0; i < endSamples; i++) buffer[buffer.Length - 1 - i] *= (float)i / endSamples;
        }

        private static int SampleIndex(float seconds)
        {
            return (int)MathF.Ceiling(seconds * SampleRate);
        }
    }
}
