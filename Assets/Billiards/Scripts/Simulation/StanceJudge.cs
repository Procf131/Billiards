using Billiards.Core;
using UnityEngine;

namespace Billiards.Simulation
{
    /// <summary>
    /// Works out what a player can do with the cue behind a given cue ball position and aim direction:
    /// first how far the butt has to come up, then which bridges the hand has room for, then what they allow.
    /// </summary>
    public static class StanceJudge
    {
        // --- Numbers to tune ---

        /// <summary>What each bridge is good at. Beyond its tip limits, and beyond 1 with any hand, the tip slips.</summary>
        private static Limits LimitsOf(Bridge bridge)
        {
            switch (bridge)
            {
                //                                   steady power  follow draw  side
                case Bridge.Open:     return new Limits(0.90f, 0.85f, 0.85f, 1.15f, 1.05f);
                case Bridge.HighOpen: return new Limits(0.80f, 0.75f, 1.15f, 0.70f, 1.00f);
                case Bridge.Closed:   return new Limits(1.00f, 1.00f, 0.80f, 0.80f, 0.75f);
                case Bridge.Rail:     return new Limits(0.85f, 0.85f, 1.05f, 0.90f, 0.90f);
                default:              return new Limits(0.65f, 0.50f, 0.80f, 0.55f, 0.50f); // rest
            }
        }

        // Share that is left at the highest cue angle; nothing is lost up to the easy one. Degrees.
        private const float EasyElevation = 6f;
        private const float MaxElevation = 60f;
        private const float RaisedSteadiness = 0.4f;
        private const float RaisedPower = 0.6f;

        // With a ball or rail in the way the tip can't get low any more. Degrees: full draw up to the first angle,
        // next to none from the second one on.
        private const float FullDrawElevation = 8f;
        private const float NoDrawElevation = 30f;
        private const float LastBitOfDraw = 0.05f;

        // Metres from the outer table edge to the bridge hand.
        private const float StrongSideReach = 0.75f;
        private const float WeakSideReach = 0.45f;
        private const float EasyShareOfReach = 0.8f;
        private const float StretchedSteadiness = 0.75f;

        // Metres behind the cue ball. A hand on the cloth needs the first, a hand on the rail gets no further than the second.
        private const float HandRoom = 0.20f;
        private const float RailBridgeRange = 0.25f;
        private const float LowBridgeMaxElevation = 12f;

        // The cue is never quite level: the back hand needs room above the rail.
        private const float LevelCue = 3f;

        private readonly struct Limits
        {
            public readonly float Steadiness;
            public readonly float Power;
            public readonly float Follow;
            public readonly float Draw;
            public readonly float Side;

            public Limits(float steadiness, float power, float follow, float draw, float side)
            {
                Steadiness = steadiness;
                Power = power;
                Follow = follow;
                Draw = draw;
                Side = side;
            }
        }

        /// <param name="wanted">Bridge the player picked. The result may hold another one if that is impossible here.</param>
        /// <param name="limitsApply">False = only what is in the way matters: the angle that clears it and the draw it leaves (relaxed play).</param>
        /// <param name="tipOffset">CueStrike.TipOffset. A low tip needs a steeper cue to clear what is behind it.</param>
        /// <param name="raisedTo">Degrees the player raises the cue to by choice. Costs power and steadiness.</param>
        public static Stance Judge(TableSimulation table, Vector2 aimDirection, Bridge wanted, bool rightHanded,
            bool limitsApply, Vector2 tipOffset = default, float raisedTo = 0f)
        {
            Vector2 aim = aimDirection.normalized;
            Vector2 cueBall = table.GetBall(BallSet.Cue).Position;
            Vector2 tip = Vector2.ClampMagnitude(tipOffset, 1f) * (0.5f * Table.Spec.BallRadius);

            float overRail = CueClearance.AngleOverRail(cueBall, aim, tip.y);
            float overBall = CueClearance.AngleOverBalls(table, aim, tip, out int ball);

            Stance stance = Stance.Free;
            stance.Bridge = wanted;
            stance.MinElevation = Mathf.Clamp(Mathf.Max(overRail, overBall), LevelCue, MaxElevation);
            stance.BallInTheWay = overBall > Mathf.Max(overRail, LevelCue) ? ball : -1;
            if (stance.BallInTheWay >= 0 && overBall > EasyElevation) stance.Problems |= StanceProblem.OverBall;
            if (overRail > EasyElevation) stance.Problems |= StanceProblem.OverRail;

            // The limits must not depend on the tip: a lower limit would move the tip, which would move the limit.
            float forced = Mathf.Max(
                CueClearance.AngleOverRail(cueBall, aim, 0f),
                CueClearance.AngleOverBalls(table, aim, Vector2.zero, out _));
            if (limitsApply) ApplyLimits(ref stance, cueBall, aim, rightHanded, forced, raisedTo);

            // Raising the butt by choice still lets the tip get low. Something in the way does not, in any mode.
            stance.MaxDraw *= Mathf.Lerp(1f, LastBitOfDraw, Mathf.InverseLerp(FullDrawElevation, NoDrawElevation, forced));
            return stance;
        }

        private static void ApplyLimits(ref Stance stance, Vector2 cueBall, Vector2 aim, bool rightHanded,
            float forcedElevation, float raisedTo)
        {
            float strain = ReachStrain(cueBall - aim * HandRoom, aim, rightHanded, WeakSideReach);
            float strainWithEitherHand = ReachStrain(cueBall - aim * HandRoom, aim, rightHanded, StrongSideReach);
            if (strain > EasyShareOfReach)
                stance.Problems |= strainWithEitherHand > EasyShareOfReach ? StanceProblem.LongReach : StanceProblem.WrongHand;

            stance.AvailableBridges = FindBridges(CueClearance.DistanceToCushion(cueBall, aim, out _), forcedElevation, strain > 1f);
            stance.Bridge = PickBridge(stance);

            Limits limits = LimitsOf(stance.Bridge);
            float raised = Mathf.InverseLerp(EasyElevation, MaxElevation, Mathf.Max(forcedElevation, raisedTo));
            float stretched = stance.Bridge == Bridge.Rest ? 0f : Mathf.InverseLerp(EasyShareOfReach, 1f, strain);

            stance.Steadiness = limits.Steadiness * Mathf.Lerp(1f, RaisedSteadiness, raised)
                * Mathf.Lerp(1f, StretchedSteadiness, stretched);
            stance.MaxPower = limits.Power * Mathf.Lerp(1f, RaisedPower, raised);
            stance.MaxFollow = limits.Follow;
            stance.MaxDraw = limits.Draw;
            stance.MaxSide = limits.Side;
        }

        // --- Bridges ---

        private static int FindBridges(float roomBehind, float forcedElevation, bool isOutOfReach)
        {
            if (isOutOfReach) return Bit(Bridge.Rest);

            int bridges = 0;
            if (roomBehind <= RailBridgeRange) bridges |= Bit(Bridge.Rail);
            if (roomBehind >= HandRoom)
            {
                bridges |= Bit(Bridge.HighOpen);
                if (forcedElevation <= LowBridgeMaxElevation) bridges |= Bit(Bridge.Open) | Bit(Bridge.Closed);
            }
            return bridges;
        }

        private static Bridge PickBridge(in Stance stance)
        {
            if (stance.IsAvailable(stance.Bridge)) return stance.Bridge;
            if (stance.IsAvailable(Bridge.Open)) return Bridge.Open;
            if (stance.IsAvailable(Bridge.HighOpen)) return Bridge.HighOpen;
            return stance.IsAvailable(Bridge.Rail) ? Bridge.Rail : Bridge.Rest;
        }

        private static int Bit(Bridge bridge)
        {
            return 1 << (int)bridge;
        }

        // --- Reach ---

        /// <summary>
        /// How far the player has to stretch from the best place to stand: 1 = as far as possible. Players stand
        /// beside the cue, right-handers to its left, so the table edge on that side is the easy one.
        /// </summary>
        private static float ReachStrain(Vector2 hand, Vector2 aim, bool rightHanded, float weakSideReach)
        {
            Vector2 left = new Vector2(-aim.y, aim.x);
            Vector2 weakSide = rightHanded ? -left : left;
            float halfLength = Table.Spec.HalfLength + Table.Spec.CushionDepth + Table.Spec.RailWidth;
            float halfWidth = Table.Spec.HalfWidth + Table.Spec.CushionDepth + Table.Spec.RailWidth;

            return Mathf.Min(
                Mathf.Min(FromEdge(Vector2.right, halfLength), FromEdge(Vector2.left, halfLength)),
                Mathf.Min(FromEdge(Vector2.up, halfWidth), FromEdge(Vector2.down, halfWidth)));

            float FromEdge(Vector2 outward, float halfSize)
            {
                bool isInFront = Vector2.Dot(outward, aim) > 0.5f;
                if (isInFront) return float.PositiveInfinity;

                float reach = Mathf.Lerp(StrongSideReach, weakSideReach, Vector2.Dot(outward, weakSide));
                return (halfSize - Vector2.Dot(hand, outward)) / reach;
            }
        }
    }
}
