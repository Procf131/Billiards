namespace Billiards.EditorTools
{
    /// <summary>What each sound is made of. Change numbers here, then run Billiards/Rebuild Sounds.</summary>
    internal static class SoundRecipes
    {
        /// <summary>
        /// Two hard balls: a bright click. The frequencies are deliberately not multiples of each other,
        /// otherwise the ear hears a note. The highest ones die first.
        /// </summary>
        public static float[] BallHit()
        {
            float[] buffer = Synth.NewBuffer(0.06f);
            Synth.AddRing(buffer, 0f, 2350f, 0.9f, 0.007f);
            Synth.AddRing(buffer, 0f, 3720f, 0.7f, 0.005f);
            Synth.AddRing(buffer, 0f, 5180f, 0.5f, 0.003f);
            Synth.AddRing(buffer, 0f, 6890f, 0.3f, 0.002f);
            Synth.AddNoise(buffer, 0f, 9000f, 0.6f, 0.0008f);
            return Synth.Finish(buffer, 0.8f);
        }

        /// <summary>Rubber on a wooden rail: almost all thump, with a little knock from the wood.</summary>
        public static float[] Cushion()
        {
            float[] buffer = Synth.NewBuffer(0.12f);
            Synth.AddSweep(buffer, 0f, 210f, 105f, 1f, 0.028f);
            Synth.AddRing(buffer, 0f, 340f, 0.25f, 0.014f);
            Synth.AddNoise(buffer, 0f, 700f, 1.2f, 0.008f);
            return Synth.Finish(buffer, 0.75f);
        }

        /// <summary>Leather tip and wooden shaft: a short dull tap with a hollow body.</summary>
        public static float[] CueStrike()
        {
            float[] buffer = Synth.NewBuffer(0.08f);
            Synth.AddSweep(buffer, 0f, 420f, 260f, 0.6f, 0.012f);
            Synth.AddRing(buffer, 0f, 690f, 0.7f, 0.011f);
            Synth.AddRing(buffer, 0f, 1240f, 0.45f, 0.007f);
            Synth.AddRing(buffer, 0f, 2080f, 0.2f, 0.004f);
            Synth.AddNoise(buffer, 0f, 2200f, 1.1f, 0.003f);
            return Synth.Finish(buffer, 0.8f);
        }

        /// <summary>The ball lands in the pocket, then rattles to rest against the others.</summary>
        public static float[] PocketDrop()
        {
            float[] buffer = Synth.NewBuffer(0.45f);
            Synth.AddSweep(buffer, 0f, 190f, 80f, 1f, 0.045f);
            Synth.AddRing(buffer, 0f, 310f, 0.3f, 0.02f);
            Synth.AddNoise(buffer, 0f, 800f, 1.3f, 0.018f);

            // Bounces get closer together and weaker.
            AddRattle(buffer, 0.130f, 0.34f);
            AddRattle(buffer, 0.205f, 0.24f);
            AddRattle(buffer, 0.262f, 0.17f);
            AddRattle(buffer, 0.304f, 0.12f);
            AddRattle(buffer, 0.336f, 0.08f);
            AddRattle(buffer, 0.360f, 0.05f);
            return Synth.Finish(buffer, 0.8f);
        }

        /// <summary>The tip slips: a thin squeaky scrape right after the contact.</summary>
        public static float[] Miscue()
        {
            float[] buffer = Synth.NewBuffer(0.12f);
            Synth.AddSweep(buffer, 0.004f, 2900f, 1700f, 0.5f, 0.022f);
            Synth.AddRing(buffer, 0f, 1420f, 0.4f, 0.012f);
            Synth.AddNoise(buffer, 0.002f, 6500f, 1.1f, 0.016f);
            return Synth.Finish(buffer, 0.7f);
        }

        public static float[] UiClick()
        {
            float[] buffer = Synth.NewBuffer(0.04f);
            Synth.AddRing(buffer, 0f, 1150f, 0.7f, 0.005f);
            Synth.AddRing(buffer, 0f, 2600f, 0.25f, 0.002f);
            return Synth.Finish(buffer, 0.5f);
        }

        /// <summary>G4, C5, E5: a rising major chord.</summary>
        public static float[] Win()
        {
            float[] buffer = Synth.NewBuffer(1.2f);
            Synth.AddNote(buffer, 0f, 392.00f, 0.8f, 0.25f);
            Synth.AddNote(buffer, 0.14f, 523.25f, 0.8f, 0.28f);
            Synth.AddNote(buffer, 0.28f, 659.25f, 0.9f, 0.30f);
            return Synth.Finish(buffer, 0.7f);
        }

        /// <summary>A3 down to F3: disappointed, but quiet enough to hear many times.</summary>
        public static float[] FoulNotes()
        {
            float[] buffer = Synth.NewBuffer(0.6f);
            Synth.AddNote(buffer, 0f, 220.00f, 0.8f, 0.12f);
            Synth.AddNote(buffer, 0.17f, 174.61f, 0.9f, 0.14f);
            return Synth.Finish(buffer, 0.6f);
        }

        /// <summary>A ball rolling on cloth: soft low noise that flutters a little as the ball turns.</summary>
        public static float[] RollLoop()
        {
            float[] buffer = Synth.NewBuffer(4f);
            LoopSynth.AddNoise(buffer, 110f, 420f, 1f, seed: 1);
            LoopSynth.Swell(buffer, 23, 0.25f);
            LoopSynth.Swell(buffer, 31, 0.2f);
            return LoopSynth.Finish(buffer, 0.1f);
        }

        /// <summary>A quiet room at night: air, the hum of the lamp, and now and then a game further away.</summary>
        public static float[] RoomToneLoop()
        {
            float[] buffer = Synth.NewBuffer(28f);
            LoopSynth.AddNoise(buffer, 50f, 260f, 1f, seed: 2);
            LoopSynth.Swell(buffer, 3, 0.3f);
            LoopSynth.AddNoise(buffer, 300f, 1100f, 0.05f, seed: 3);
            LoopSynth.AddHum(buffer, 100f, 0.012f);
            LoopSynth.AddHum(buffer, 200f, 0.008f);
            LoopSynth.AddHum(buffer, 300f, 0.003f);

            // Uneven distances, so that the ear does not notice the loop.
            AddDistantClick(buffer, 5.3f, 0.05f);
            AddDistantClick(buffer, 5.72f, 0.02f);
            AddDistantClick(buffer, 19.1f, 0.035f);
            return LoopSynth.Finish(buffer, 0.1f);
        }

        // Walls swallow the bright part of a click; what arrives is a dull knock with a short tail.
        private static void AddDistantClick(float[] buffer, float start, float amplitude)
        {
            Synth.AddNote(buffer, start, 640f, amplitude, 0.018f);
            Synth.AddNote(buffer, start, 1010f, amplitude * 0.5f, 0.012f);
            Synth.AddNoise(buffer, start + 0.01f, 700f, amplitude, 0.12f);
        }

        private static void AddRattle(float[] buffer, float start, float amplitude)
        {
            Synth.AddRing(buffer, start, 980f, amplitude, 0.009f);
            Synth.AddRing(buffer, start, 2350f, amplitude * 0.6f, 0.005f);
        }
    }
}
