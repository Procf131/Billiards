using System;
using static Billiards.EditorTools.RoomEcho;

namespace Billiards.EditorTools
{
    /// <summary>
    /// What each sound is made of. Change numbers here, then run Billiards/Rebuild Sounds. Sounds on the table
    /// come in several takes: "random" moves every number a little, the way no two real hits are the same.
    /// </summary>
    internal static class SoundRecipes
    {
        // --- On the table ---

        /// <param name="speed">In m/s. Decides length and brightness of the click and how much the table joins in.</param>
        public static float[] BallHit(float speed, Random random)
        {
            float[] buffer = Synth.NewBuffer(0.12f);
            BallClick.Add(buffer, 0f, speed * Between(random, 0.85f, 1.15f), Between(random, 0f, 75f), 1f);
            Synth.AddNoise(buffer, 0f, 5000f, 0.05f, 0.004f, random.Next()); // both balls scuff the cloth

            // Only hard hits shake the slate and the frame below it.
            float shake = 0.013f * MathF.Min(speed, 7f);
            Synth.AddSweep(buffer, 0.0004f, Between(random, 190f, 240f), Between(random, 95f, 120f), shake, 0.016f);
            Synth.AddNoise(buffer, 0f, 420f, shake * 2f, 0.01f, random.Next());
            RoomEcho.Add(buffer, random);
            return Synth.Finish(buffer, 0.85f);
        }

        /// <summary>
        /// A leather tip stays on the ball for about 1 ms, four times as long as another ball would: a dull tap.
        /// The wooden shaft answers with a few short tones of its own.
        /// </summary>
        public static float[] CueStrike(float speed, Random random)
        {
            float[] buffer = Synth.NewBuffer(0.16f);
            float contact = 0.0012f * MathF.Pow(speed, -0.2f) * Between(random, 0.9f, 1.1f);
            BallClick.AddSingle(buffer, 0f, contact, 1f);

            float shaft = Between(random, 0.94f, 1.06f);
            float body = 0.16f + 0.02f * MathF.Min(speed, 7f);
            Synth.AddRing(buffer, 0.0003f, 265f * shaft, body, 0.014f);
            Synth.AddRing(buffer, 0.0003f, 610f * shaft, body * 0.8f, 0.009f);
            Synth.AddRing(buffer, 0.0003f, 1360f * shaft, body * 0.45f, 0.006f); // the length of the cue
            Synth.AddNoise(buffer, 0f, 3200f, 0.5f, 0.0016f, random.Next());     // chalk and leather
            RoomEcho.Add(buffer, random);
            return Synth.Finish(buffer, 0.8f);
        }

        /// <summary>Rubber gives way slowly, so there is no click at all: a thud in the wood and the cloth rubbing.</summary>
        public static float[] Cushion(float speed, Random random)
        {
            float[] buffer = Synth.NewBuffer(0.2f);
            float hard = MathF.Min(speed, 6f) / 6f;
            float wood = Between(random, 0.92f, 1.08f);
            Synth.AddSweep(buffer, 0f, 175f * wood, 88f * wood, 1f, 0.026f);
            Synth.AddNoise(buffer, 0f, 240f + 260f * hard, 2.2f, 0.014f, random.Next());
            Synth.AddRing(buffer, 0.001f, 318f * wood, 0.1f + 0.2f * hard, 0.012f);
            Synth.AddNoise(buffer, 0.001f, 2600f, 0.16f + 0.12f * hard, 0.018f, random.Next());
            RoomEcho.Add(buffer, random);
            return Synth.Finish(buffer, 0.75f);
        }

        /// <summary>The ball bumps into the back of the pocket, drops, and rolls down into the tray.</summary>
        /// <param name="othersInside">Then it ends with a click against the balls that are already there.</param>
        public static float[] Pocket(bool othersInside, Random random)
        {
            float[] buffer = Synth.NewBuffer(0.75f);
            Synth.AddNoise(buffer, 0f, 650f, 2.4f, 0.016f, random.Next()); // leather
            Synth.AddSweep(buffer, 0f, 165f, 85f, 0.6f, 0.03f);

            float landing = Between(random, 0.1f, 0.14f);
            Synth.AddSweep(buffer, landing, 150f, 68f, 0.8f, 0.045f);
            Synth.AddNoise(buffer, landing, 520f, 2f, 0.02f, random.Next());
            Synth.AddNoise(buffer, landing + 0.02f, 380f, 0.5f, 0.14f, random.Next()); // rolling

            if (othersInside)
            {
                float click = landing + Between(random, 0.1f, 0.2f);
                BallClick.Add(buffer, click, 0.8f, Between(random, 20f, 60f), 0.5f);
                BallClick.Add(buffer, click + Between(random, 0.03f, 0.07f), 0.3f, Between(random, 20f, 60f), 0.2f);
            }
            RoomEcho.Add(buffer, random);
            return Synth.Finish(buffer, 0.8f);
        }

        /// <summary>A jumping ball comes down: slate under thin cloth, a hard knock with a low body.</summary>
        public static float[] BallLand(Random random)
        {
            float[] buffer = Synth.NewBuffer(0.2f);
            BallClick.AddSingle(buffer, 0f, Between(random, 0.0007f, 0.001f), 0.7f);
            Synth.AddSweep(buffer, 0f, Between(random, 185f, 215f), 92f, 0.8f, 0.03f);
            Synth.AddNoise(buffer, 0f, 900f, 1.1f, 0.009f, random.Next());
            RoomEcho.Add(buffer, random);
            return Synth.Finish(buffer, 0.8f);
        }

        /// <summary>The ball falls to the floor, bounces a few times and rolls away.</summary>
        public static float[] BallOffTable(Random random)
        {
            float[] buffer = Synth.NewBuffer(2f);
            float time = 0.38f; // a fall of 75 cm
            float pause = Between(random, 0.26f, 0.32f);
            for (float strength = 1f; strength > 0.06f; strength *= 0.5f)
            {
                Synth.AddSweep(buffer, time, 135f, 62f, strength, 0.05f);
                Synth.AddNoise(buffer, time, 700f, 1.6f * strength, 0.018f, random.Next());
                BallClick.AddSingle(buffer, time, 0.0009f, 0.5f * strength);
                time += pause;
                pause *= 0.62f;
            }
            Synth.AddNoise(buffer, time, 260f, 0.35f, 0.3f, random.Next());
            RoomEcho.Add(buffer, random);
            return Synth.Finish(buffer, 0.8f);
        }

        /// <summary>A bomb ball: a deep punch that falls in pitch, a burst of air and a rumble in the room.</summary>
        public static float[] Blast(Random random)
        {
            float[] buffer = Synth.NewBuffer(1.2f);
            Synth.AddSweep(buffer, 0f, Between(random, 150f, 175f), 38f, 1f, 0.16f);
            Synth.AddNoise(buffer, 0f, 1800f, 1.6f, 0.05f, random.Next());
            Synth.AddNoise(buffer, 0.01f, 260f, 2.4f, 0.28f, random.Next());
            BallClick.AddSingle(buffer, 0f, 0.0006f, 0.5f);
            RoomEcho.Add(buffer, random);
            return Synth.Finish(buffer, 0.9f);
        }

        /// <summary>The tip catches the cue ball a second time: a quick hard tick right behind the first tap.</summary>
        public static float[] DoubleHit(Random random)
        {
            float[] buffer = Synth.NewBuffer(0.12f);
            BallClick.AddSingle(buffer, 0f, 0.0006f, 1f);
            BallClick.AddSingle(buffer, Between(random, 0.009f, 0.016f), 0.0007f, 0.6f);
            Synth.AddRing(buffer, 0f, 690f, 0.25f, 0.007f);
            RoomEcho.Add(buffer, random);
            return Synth.Finish(buffer, 0.75f);
        }

        /// <summary>The tip slips off: a thin scrape right after the contact.</summary>
        public static float[] Miscue(Random random)
        {
            float[] buffer = Synth.NewBuffer(0.14f);
            float pitch = Between(random, 0.9f, 1.1f);
            BallClick.AddSingle(buffer, 0f, 0.0008f, 0.6f);
            Synth.AddSweep(buffer, 0.003f, 2500f * pitch, 1500f * pitch, 0.13f, 0.018f);
            Synth.AddNoise(buffer, 0.002f, 5200f, 1f, 0.014f, random.Next());
            RoomEcho.Add(buffer, random);
            return Synth.Finish(buffer, 0.7f);
        }

        // --- Interface ---

        public static float[] UiClick()
        {
            float[] buffer = Synth.NewBuffer(0.05f);
            BallClick.AddSingle(buffer, 0f, 0.0007f, 0.6f);
            Synth.AddRing(buffer, 0f, 820f, 0.35f, 0.006f);
            return Synth.Finish(buffer, 0.45f);
        }

        /// <summary>G4, C5, E5: a rising major chord.</summary>
        public static float[] Win()
        {
            return Melody(0.7f, 0.14f, 392.00f, 523.25f, 659.25f);
        }

        /// <summary>A3 down to F3: disappointed, but quiet enough to hear many times.</summary>
        public static float[] FoulNotes()
        {
            return Melody(0.5f, 0.17f, 220.00f, 174.61f);
        }

        public static float[] Perk()
        {
            return Melody(0.45f, 0.07f, 523.25f, 783.99f);
        }

        public static float[] Trick()
        {
            return Melody(0.7f, 0.085f, 392.00f, 493.88f, 587.33f, 783.99f);
        }

        public static float[] Streak()
        {
            return Melody(0.65f, 0.075f, 329.63f, 415.30f, 493.88f, 659.25f, 830.61f);
        }

        // --- Endless ---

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

        private static float[] Melody(float peak, float noteLength, params float[] notes)
        {
            float[] buffer = Synth.NewBuffer(noteLength * notes.Length + 0.9f);
            for (int i = 0; i < notes.Length; i++) Synth.AddMallet(buffer, i * noteLength, notes[i], 0.8f);
            return Synth.Finish(buffer, peak);
        }

        // Walls swallow the bright part of a click; what arrives is a dull knock with a short tail.
        private static void AddDistantClick(float[] buffer, float start, float amplitude)
        {
            Synth.AddNoise(buffer, start, 900f, amplitude * 4f, 0.006f, 11);
            Synth.AddNoise(buffer, start + 0.008f, 600f, amplitude, 0.12f, 12);
        }
    }
}
