using System;

namespace Billiards.EditorTools
{
    /// <summary>
    /// The click of two colliding balls, worked out from the collision instead of from a list of tones.
    ///
    /// A pool ball is too small and stiff to ring audibly: its own vibrations are above 20 kHz. What we hear is
    /// the air that two balls push aside because one stops and the other starts within about 0.3 ms
    /// ("acceleration noise", first calculated for colliding spheres by Koss and Alfredson in 1973). So a click
    /// is one short pulse, and everything that seems to last longer is the table and the room, see RoomEcho.
    /// </summary>
    internal static class BallClick
    {
        private const double SpeedOfSound = 343.0;
        private const double BallRadius = 0.0286;

        // Measured for pool balls: 0.25 to 0.3 ms. By Hertz's theory it shrinks with the fifth root of the speed.
        private const double ContactAtOneMetrePerSecond = 0.00026;

        // The pulse is only a dozen samples long, so it is calculated on a finer grid.
        private const int Oversampling = 8;
        private const double Step = 1.0 / (Synth.SampleRate * Oversampling);

        // What the ear gets after the pulse itself has died away.
        private const double PulseLength = 0.0016;

        /// <param name="speed">Speed of the balls towards each other in m/s. Faster is shorter and brighter.</param>
        /// <param name="listenerAngle">
        /// Angle between the line of the shot and the listener, in degrees. Decides how far the pulses of the two
        /// balls are apart, which is why no two clicks on a real table sound the same.
        /// </param>
        public static void Add(float[] buffer, float start, float speed, float listenerAngle, float amplitude)
        {
            double contact = ContactAtOneMetrePerSecond * Math.Pow(speed, -0.2);
            double distance = 2.0 * BallRadius * Math.Cos(listenerAngle * Math.PI / 180.0);
            AddPulse(buffer, start, contact, distance / SpeedOfSound, amplitude);
        }

        /// <summary>The same for one ball and something soft with a longer contact, like the leather of a cue tip.</summary>
        public static void AddSingle(float[] buffer, float start, float contactSeconds, float amplitude)
        {
            AddPulse(buffer, start, contactSeconds, double.PositiveInfinity, amplitude);
        }

        private static void AddPulse(float[] buffer, float start, double contact, double secondBallDelay, float amplitude)
        {
            double[] pulse = Radiate(contact);
            int second = double.IsInfinity(secondBallDelay) ? pulse.Length : (int)(secondBallDelay / Step);
            int first = (int)(start * Synth.SampleRate);

            for (int i = 0; i < pulse.Length / Oversampling + second / Oversampling + 1; i++)
            {
                double sum = 0.0;
                for (int fine = i * Oversampling; fine < (i + 1) * Oversampling; fine++)
                {
                    // One ball speeds up while the other slows down, so their pulses have opposite signs.
                    sum += At(pulse, fine) - At(pulse, fine - second);
                }
                if (first + i < buffer.Length) buffer[first + i] += (float)(amplitude * sum / Oversampling);
            }
        }

        /// <summary>
        /// Sound pressure far away from a stiff ball that is pushed once. The air around a ball of this size
        /// answers like a heavily damped spring at about 2.7 kHz; this integrates that spring step by step.
        /// </summary>
        private static double[] Radiate(double contact)
        {
            const double rate = SpeedOfSound / BallRadius;
            var pressure = new double[(int)((contact + PulseLength) / Step)];
            double position = 0.0;
            double velocity = 0.0;
            double loudest = 0.0;
            for (int i = 0; i < pressure.Length; i++)
            {
                double time = i * Step;
                double push = time < contact ? Math.Pow(Math.Sin(Math.PI * time / contact), 1.5) : 0.0;
                velocity += (push - 2.0 * rate * velocity - 2.0 * rate * rate * position) * Step;
                position += velocity * Step;
                pressure[i] = velocity;
                loudest = Math.Max(loudest, Math.Abs(velocity));
            }

            for (int i = 0; i < pressure.Length; i++) pressure[i] /= loudest;
            return pressure;
        }

        private static double At(double[] values, int index)
        {
            return index >= 0 && index < values.Length ? values[index] : 0.0;
        }
    }
}
