using System.Collections.Generic;
using Billiards.Core;
using UnityEngine;

namespace Billiards.Progress
{
    /// <summary>One thing about a shot that earned points, for example "Bank shot".</summary>
    public struct TrickAward
    {
        public string Name;
        public int Points;

        public TrickAward(string name, int points)
        {
            Name = name;
            Points = points;
        }
    }

    /// <summary>
    /// Recognises difficult shots from what happened on the table. A shot can earn several awards, but each only
    /// once. The break earns nothing, because what drops there is luck. With a called pocket, only balls that
    /// went into it are looked at.
    /// </summary>
    public static class TrickScorer
    {
        // All rewards in one place: the harder, the more.
        private static readonly TrickAward LongPot = new TrickAward("Long pot", 30);
        private static readonly TrickAward ThinCut = new TrickAward("Thin cut", 40);
        private static readonly TrickAward RailRunner = new TrickAward("Rail runner", 40);
        private static readonly TrickAward TwoBalls = new TrickAward("Two balls", 40);
        private static readonly TrickAward Combination = new TrickAward("Combination", 50);
        private static readonly TrickAward Carom = new TrickAward("Carom", 60);
        private static readonly TrickAward Bank = new TrickAward("Bank shot", 60);
        private static readonly TrickAward Kick = new TrickAward("Kick shot", 75);
        private static readonly TrickAward Jump = new TrickAward("Jump shot", 90);
        private static readonly TrickAward ThreeBalls = new TrickAward("Three balls", 100);
        private static readonly TrickAward Swerve = new TrickAward("Swerve", 100);
        private static readonly TrickAward DoubleBank = new TrickAward("Double bank", 125);

        // Snooker colours, from yellow to black.
        private static readonly TrickAward[] Colours =
        {
            new TrickAward("Yellow", 25), new TrickAward("Green", 30), new TrickAward("Brown", 35),
            new TrickAward("Blue", 40), new TrickAward("Pink", 45), new TrickAward("Black", 50)
        };

        private const float LongPotShare = 0.6f;      // of the table length
        private const float ThinCutDegrees = 60f;     // about an eighth of the ball is hit
        private const float RailRunnerShare = 0.25f;  // of the table length
        private const float RailRunnerReach = 1.6f;   // in ball radii; 1 = the ball touches the cushion

        // Side spin times the sine of the cue angle. From 0.2 the path bends by 4 degrees or more.
        private const float MinSwerve = 0.2f;

        // A raised cue makes the cue ball hop a little on many shots. It only jumped if it got at least half a ball
        // high, and only on purpose if the cue was clearly raised.
        private const float MinJumpHeight = 1f;       // in ball radii
        private const float MinJumpElevation = 15f;

        // Share of the stroke's speed that goes straight into the cushion. Less is only a graze.
        private const float MinKickImpact = 0.2f;

        /// <param name="events">Everything that happened in the shot, in time order.</param>
        /// <param name="strike">The stroke that was played.</param>
        /// <returns>Empty unless the shot was legal and potted something that counts.</returns>
        public static List<TrickAward> Score(IReadOnlyList<SimEvent> events, CueStrike strike, ShotReport report, TurnResult result)
        {
            var awards = new List<TrickAward>();
            if (!PottedSomethingThatCounts(result)) return awards;

            bool wasKick = CueBallHitCushionFirst(events, MinKickImpact * strike.Speed);
            bool wasSwerve = !wasKick && Mathf.Abs(strike.TipOffset.x) * Mathf.Sin(strike.Elevation * Mathf.Deg2Rad) >= MinSwerve;
            if (wasKick) Add(awards, Kick);
            if (wasSwerve) Add(awards, Swerve);
            else if (CueBallJumped(events, strike)) Add(awards, Jump);

            // The cue ball only arrives in the direction of the stroke if nothing bent its path.
            bool arrivedStraight = !wasKick && !wasSwerve;
            for (int i = 0; i < report.Pocketed.Count; i++)
            {
                int ball = report.Pocketed[i];
                int pocket = report.PocketedIn[i];
                if (report.Call.PocketIndex >= 0 && report.Call.PocketIndex != pocket) continue;

                AddForBall(awards, ball, new BallPath(events, ball, pocket), strike, report.FirstContact, arrivedStraight);
                AddForColour(awards, ball, result);
            }

            if (report.Pocketed.Count == 2) Add(awards, TwoBalls);
            if (report.Pocketed.Count > 2) Add(awards, ThreeBalls);
            return awards;
        }

        private static bool PottedSomethingThatCounts(TurnResult result)
        {
            if (result.Foul != Foul.None || result.WasBreak || result.WasPushOut) return false;

            // The last ball of a rack doesn't keep the turn: in pool it wins, in snooker it only has to score.
            return result.TurnContinues || result.Winner == result.Shooter || result.Points > 0;
        }

        private static void AddForBall(
            List<TrickAward> awards, int ball, BallPath path, CueStrike strike, int firstContact, bool arrivedStraight)
        {
            TableSpec table = Table.Spec;
            float tableLength = 2f * table.HalfLength;

            int banks = path.CountBanks();
            if (banks == 1) Add(awards, Bank);
            if (banks > 1) Add(awards, DoubleBank);

            if (!path.WasHitByCueBall) Add(awards, Combination);
            else if (firstContact != ball) Add(awards, Carom);
            else if (arrivedStraight && Vector2.Angle(strike.Direction, path.FirstDirection) >= ThinCutDegrees) Add(awards, ThinCut);

            if (path.Distance >= LongPotShare * tableLength) Add(awards, LongPot);
            if (path.RanAlongRail(RailRunnerReach * table.BallRadius, RailRunnerShare * tableLength)) Add(awards, RailRunner);
        }

        private static void AddForColour(List<TrickAward> awards, int ball, TurnResult result)
        {
            // Only snooker gives points. A free ball scores less than its own value and is no achievement.
            if (result.Points == 0 || !SnookerSet.IsColour(ball) || result.Points < SnookerSet.ValueOf(ball)) return;
            Add(awards, Colours[ball - SnookerSet.Yellow]);
        }

        private static bool CueBallHitCushionFirst(IReadOnlyList<SimEvent> events, float minSpeed)
        {
            foreach (SimEvent simEvent in events)
            {
                // Nothing else moves before the cue ball does, so the first hit of any kind is its own.
                if (simEvent.Type == SimEventType.BallHitCushion && simEvent.Speed >= minSpeed) return true;
                if (simEvent.Type == SimEventType.BallHitBall) return false;
            }
            return false;
        }

        /// <summary>
        /// The first landing tells how high the stroke sent the cue ball, whether it came down before or after it
        /// reached a ball. Later landings are smaller bounces.
        /// </summary>
        private static bool CueBallJumped(IReadOnlyList<SimEvent> events, CueStrike strike)
        {
            if (strike.Elevation < MinJumpElevation) return false;
            foreach (SimEvent simEvent in events)
            {
                if (simEvent.Type != SimEventType.BallLanded || simEvent.BallId != BallSet.Cue) continue;

                // A ball falls from height h at speed v with v * v = 2 * g * h.
                float height = simEvent.Speed * simEvent.Speed / (2f * PhysicsParams.Default.Gravity);
                return height >= MinJumpHeight * Table.Spec.BallRadius;
            }
            return false;
        }

        private static void Add(List<TrickAward> awards, TrickAward award)
        {
            if (!awards.Contains(award)) awards.Add(award);
        }
    }
}
