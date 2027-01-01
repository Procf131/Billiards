using System;

namespace Billiards.EditorTools
{
    /// <summary>
    /// What the room adds to every sound at the table: first single echoes from the slate right below, the rails
    /// and the walls, then many weak ones from everywhere. All of it is over after 90 ms, too fast to hear as an
    /// echo, but without it a click sounds like it comes out of a computer. The longer echo of the room is added
    /// while playing, see SoundSceneBuilder.
    /// </summary>
    internal static class RoomEcho
    {
        private const int Rails = 4;
        private const int Walls = 5;
        private const int Scattered = 50;

        /// <param name="random">Every take gets its own place on the table.</param>
        public static void Add(float[] buffer, Random random)
        {
            var dry = (float[])buffer.Clone();

            // Cloth takes the highest part out of the echo from the slate, which comes back almost at once.
            AddEcho(buffer, dry, Between(random, 0.00006f, 0.00018f), 0.55f, 7000f);
            for (int i = 0; i < Rails; i++)
            {
                AddEcho(buffer, dry, Between(random, 0.0012f, 0.0075f), Between(random, 0.07f, 0.2f), 4500f);
            }
            for (int i = 0; i < Walls; i++)
            {
                AddEcho(buffer, dry, Between(random, 0.008f, 0.024f), Between(random, 0.05f, 0.12f), 2800f);
            }
            for (int i = 0; i < Scattered; i++)
            {
                float delay = Between(random, 0.01f, 0.09f);
                float strength = 0.05f * MathF.Exp(-delay / 0.03f);
                AddEcho(buffer, dry, delay, random.Next(2) == 0 ? strength : -strength, 3500f);
            }
        }

        public static float Between(Random random, float low, float high)
        {
            return low + (high - low) * (float)random.NextDouble();
        }

        // Soft surfaces swallow the high part, so every echo is duller than the sound itself.
        private static void AddEcho(float[] buffer, float[] dry, float delay, float strength, float cutoff)
        {
            float smoothing = 1f - MathF.Exp(-2f * MathF.PI * cutoff / Synth.SampleRate);
            float position = delay * Synth.SampleRate;
            int whole = (int)position;
            float fraction = position - whole;
            float dull = 0f;
            float before = 0f;
            for (int i = whole; i < buffer.Length; i++)
            {
                float sample = dry[i - whole];
                float between = sample + (before - sample) * fraction;
                before = sample;
                dull += (between - dull) * smoothing;
                buffer[i] += strength * dull;
            }
        }
    }
}
