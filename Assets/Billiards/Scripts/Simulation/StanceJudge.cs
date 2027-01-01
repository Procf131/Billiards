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

        /// <summary>
        /// What each bridge is good at. Beyond its tip limits, and beyond 1 with any hand, the tip slips. A hand that
        /// lies flat doesn't shake at all; on the fingertips or with the rest it does.
        /// </summary>
        private static Limits LimitsOf(Bridge bridge)
        {
            switch (bridge)
            {
                //                                   steady power  follow draw  side
                case Bridge.Open:     return new Limits(1.00f, 0.95f, 0.85f, 1.15f, 1.05f);
                case Bridge.HighOpen: return new Limits(0.85f, 0.75f, 1.15f, 0.70f, 1.00f);
                case Bridge.Closed:   return new Limits(1.00f, 1.00f, 0.80f, 0.80f, 0.75f);
                case Bridge.Rail:     return new Limits(1.00f, 0.85f, 1.05f, 0.90f, 0.90f);
                default:              return new Limits(0.65f, 0.50f, 0.80f, 0.55f, 0.50f); // rest
            }
        }

        // From this far off centre on, a hand that is good at that spin is worth more than full power.
        private const float SpinThatNeedsABridge = 0.3f;
        private const float SideThatNeedsABridge = 0.5f;

        // Share that is left at the highest cue angle; nothing is lost up to the easy one. Degrees.
        private const float EasyElevation = 6f;
        private const float MaxElevation = 60f;
        private const float RaisedPower = 0.6f;
        private const float LowTipElevation = 18f; // from here on the tip gets low from any hand

        // The same for shaking: a cue that only clears the rail is still easy to hold.
        private const float SteadyElevation = 14f;
        private const float RaisedSteadiness = 0.4f;

        // With a ball or rail in the way the tip can't get low any more. Degrees: full draw up to the first angle,
        // next to none from the second one on.
        private const float FullDrawElevation = 8f;
        private const float NoDrawElevation = 30f;
        private const float LastBitOfDraw = 0.05f;

        // Metres from the outer table edge to the bridge hand.
        private const float StrongSideReach = 0.95f;
        private const float WeakSideReach = 0.65f;
        private const float EasyShareOfReach = 0.8f;
        private const float StretchedSteadiness = 0.75f;

        // Metres behind the cue ball where the hand usually stands.
        private const float HandRoom = 0.20f;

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

        /// <summary>The hand that suits this tip position, as an experienced player would put it down without thinking.</summary>
        public static Bridge BridgeFor(Vector2 tipOffset)
        {
            if (tipOffset.y > SpinThatNeedsABridge) return Bridge.HighOpen;
            if (tipOffset.y < -SpinThatNeedsABridge || Mathf.Abs(tipOffset.x) > SideThatNeedsABridge) return Bridge.Open;
            return Bridge.Closed;
        }

        /// <summary>What a bridge allows when nothing is in the way.</summary>
        public static Stance TraitsOf(Bridge bridge)
        {
            Limits limits = LimitsOf(bridge);
            return new Stance
            {
                Bridge = bridge, AvailableBridges = Bit(bridge), Steadiness = limits.Steadiness, MaxPower = limits.Power,
                MaxFollow = limits.Follow, MaxDraw = limits.Draw, MaxSide = limits.Side
            };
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
            if (limitsApply) ApplyLimits(ref stance, table, aim, rightHanded, forced, raisedTo);

            // Raising the butt by choice still lets the tip get low. Something in the way does not, in any mode.
            stance.MaxDraw *= Mathf.Lerp(1f, LastBitOfDraw, Mathf.InverseLerp(FullDrawElevation, NoDrawElevation, forced));
            return stance;
        }

        private static void ApplyLimits(ref Stance stance, TableSimulation table, Vector2 aim, bool rightHanded,
            float forcedElevation, float raisedTo)
        {
            Vector2 cueBall = table.GetBall(BallSet.Cue).Position;
            float strain = ReachStrain(cueBall - aim * HandRoom, aim, rightHanded, WeakSideReach);
            float strainWithEitherHand = ReachStrain(cueBall - aim * HandRoom, aim, rightHanded, StrongSideReach);
            if (strain > EasyShareOfReach)
                stance.Problems |= strainWithEitherHand > EasyShareOfReach ? StanceProblem.LongReach : StanceProblem.WrongHand;

            float cueAngle = Mathf.Max(LevelCue, forcedElevation, raisedTo);
            if (strain > 1f) stance.Problems |= StanceProblem.OutOfReach;
            stance.AvailableBridges = strain > 1f ? Bit(Bridge.Rest) : FindBridges(table, aim, rightHanded, cueAngle);
            stance.Bridge = PickBridge(stance);

            Limits limits = LimitsOf(stance.Bridge);
            float raised = Mathf.InverseLerp(EasyElevation, MaxElevation, cueAngle);
            float unsteady = Mathf.InverseLerp(SteadyElevation, MaxElevation, cueAngle);
            float stretched = stance.Bridge == Bridge.Rest ? 0f : Mathf.InverseLerp(EasyShareOfReach, 1f, strain);

            stance.Steadiness = limits.Steadiness * Mathf.Lerp(1f, RaisedSteadiness, unsteady)
                * Mathf.Lerp(1f, StretchedSteadiness, stretched);
            stance.MaxPower = limits.Power * Mathf.Lerp(1f, RaisedPower, raised);
            stance.MaxFollow = limits.Follow;
            stance.MaxDraw = Mathf.Max(limits.Draw, Mathf.Lerp(limits.Draw, 1f, Mathf.InverseLerp(EasyElevation, LowTipElevation, cueAngle)));
            stance.MaxSide = limits.Side;
        }

        // --- Bridges ---

        // A bridge is possible where the hand can stand: on the cloth or on the wood, next to all balls, and with the
        // cue lying on it. So there is only a choice where it makes a difference.
        private static int FindBridges(TableSimulation table, Vector2 aim, bool rightHanded, float elevation)
        {
            float slope = Mathf.Tan(elevation * Mathf.Deg2Rad);
            int bridges = 0;
            for (Bridge bridge = Bridge.Open; bridge < Bridge.Rest; bridge++)
            {
                if (HandPlacement.Find(table, aim, Table.Spec.BallRadius, slope, bridge, rightHanded).IsGood) bridges |= Bit(bridge);
            }
            return bridges != 0 ? bridges : Bit(Bridge.HighOpen); // fingertips find a place nearly everywhere
        }

        private static Bridge PickBridge(in Stance stance)
        {
            if (stance.IsAvailable(stance.Bridge)) return stance.Bridge;
            if (stance.IsAvailable(Bridge.Open)) return Bridge.Open;
            if (stance.IsAvailable(Bridge.Rail)) return Bridge.Rail;
            if (stance.IsAvailable(Bridge.HighOpen)) return Bridge.HighOpen;
            return stance.IsAvailable(Bridge.Closed) ? Bridge.Closed : Bridge.Rest;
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
