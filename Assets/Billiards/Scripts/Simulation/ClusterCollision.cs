using Billiards.Core;
using UnityEngine;

namespace Billiards.Simulation
{
    /// <summary>
    /// A hit into balls that touch others, above all the rack. Real balls stay pressed together for about
    /// 0.3 ms, long enough to push all their neighbours at once. Bouncing the pairs one after another
    /// instead gives most of the energy to a few outer balls and leaves half the rack standing.
    /// So every contact becomes a stiff spring, and the squeeze plays out while the table clock stands still.
    /// </summary>
    internal sealed class ClusterCollision
    {
        public struct Contact
        {
            public int A;
            public int B;

            /// <summary>From A to B.</summary>
            public Vector3 Normal;

            /// <summary>How far the balls are pressed together, in metres. Negative while there is a gap.</summary>
            public float Squeeze;

            /// <summary>Total push so far, per unit of ball mass.</summary>
            public float Impulse;
        }

        private const float ContactSeconds = 0.0003f;

        // Fine enough that rounding the end of a contact to a whole step never adds energy (up to e = 0.98).
        private const int StepsPerContact = 100;
        private const int MaxSteps = StepsPerContact * 50;

        // Two unit masses on a spring are in contact for pi / sqrt(2 * stiffness) seconds.
        private const float Stiffness = Mathf.PI * Mathf.PI / (2f * ContactSeconds * ContactSeconds);

        // Balls this close can still meet before the squeeze is over.
        private const float NeighbourGap = 0.001f;
        private const float RoundingError = 1e-6f;

        // Equal circles in a plane have fewer than 3 contacts each on average.
        private readonly Contact[] contacts = new Contact[BallSet.Count * 3];

        public int Count { get; private set; }

        public Contact this[int index] => contacts[index];

        /// <summary>True if either ball has a third ball right next to it.</summary>
        public static bool IsCluster(BallState[] balls, int a, int b)
        {
            for (int id = 0; id < balls.Length; id++)
            {
                if (id == a || id == b || !balls[id].InPlay) continue;
                if (AreNeighbours(balls[a], balls[id]) || AreNeighbours(balls[b], balls[id])) return true;
            }
            return false;
        }

        /// <summary>Changes the velocities of all pressed balls. The pair that started it is contact 0.</summary>
        public void Resolve(BallState[] balls, int hitA, int hitB, in PhysicsParams p)
        {
            FindContacts(balls, hitA, hitB);

            // A spring that pushes back with e^2 of its stiffness returns e of the closing speed.
            float release = Stiffness * p.BallRestitution * p.BallRestitution;
            bool anyPressed = true;
            for (int step = 0; step < MaxSteps && anyPressed; step++)
            {
                anyPressed = false;
                for (int i = 0; i < Count; i++) anyPressed |= Press(ref contacts[i], balls, release);
            }

            if (p.BallFriction > 0f) RubAll(balls, p);
        }

        private void RubAll(BallState[] balls, in PhysicsParams p)
        {
            for (int i = 0; i < Count; i++)
            {
                Contact contact = contacts[i];
                BallCollision.Rub(ref balls[contact.A], ref balls[contact.B], contact.Normal, contact.Impulse, p);
            }
        }

        private static bool Press(ref Contact contact, BallState[] balls, float releaseStiffness)
        {
            const float seconds = ContactSeconds / StepsPerContact;
            ref BallState a = ref balls[contact.A];
            ref BallState b = ref balls[contact.B];

            float closingSpeed = Vector3.Dot(BallFlight.Velocity(a) - BallFlight.Velocity(b), contact.Normal);
            contact.Squeeze += closingSpeed * seconds;
            if (contact.Squeeze <= 0f) return false;

            float push = contact.Squeeze * (closingSpeed > 0f ? Stiffness : releaseStiffness) * seconds;
            BallFlight.Push(ref a, contact.Normal * (-push * SpecialBalls.InverseMass(a)));
            BallFlight.Push(ref b, contact.Normal * (push * SpecialBalls.InverseMass(b)));
            contact.Impulse += push;
            return true;
        }

        private void FindContacts(BallState[] balls, int hitA, int hitB)
        {
            Count = 0;
            AddContact(balls, hitA, hitB);
            for (int a = 0; a < balls.Length; a++)
            {
                for (int b = a + 1; b < balls.Length; b++)
                {
                    if (!balls[a].InPlay || !balls[b].InPlay || (a == hitA && b == hitB)) continue;
                    if (AreNeighbours(balls[a], balls[b])) AddContact(balls, a, b);
                }
            }
        }

        private void AddContact(BallState[] balls, int a, int b)
        {
            float gap = Gap(balls[a], balls[b]);
            contacts[Count++] = new Contact
            {
                A = a,
                B = b,
                Normal = (BallFlight.Centre(balls[b]) - BallFlight.Centre(balls[a])).normalized,
                Squeeze = gap > RoundingError ? -gap : 0f
            };
        }

        private static bool AreNeighbours(in BallState a, in BallState b)
        {
            return Gap(a, b) < NeighbourGap && SpecialBalls.CanTouch(a, b);
        }

        private static float Gap(in BallState a, in BallState b)
        {
            return (BallFlight.Centre(a) - BallFlight.Centre(b)).magnitude - Table.Spec.BallDiameter;
        }
    }
}
