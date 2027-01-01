using System.Collections.Generic;
using Billiards.Core;
using UnityEngine;

namespace Billiards.Rules
{
    /// <summary>
    /// Recognises difficult shots from what happened on the table. It only describes the shot; whether it was legal
    /// and what it is worth is for others to say. With a called pocket, only balls that went into it are looked at.
    /// </summary>
    internal static class TrickFinder
    {
        private const float LongPotShare = 0.6f;      // of the table length
        private const float ThinCutDegrees = 60f;     // about an eighth of the ball is hit
        private const float RailRunnerShare = 0.25f;  // of the table length
        private const float RailRunnerReach = 1.6f;   // in ball radii; 1 = the ball touches the cushion

        // Side spin times the sine of the cue angle. From 0.2 the path bends by 4 degrees or more.
        private const float MinSwerve = 0.2f;

        // Share of the stroke's speed that goes straight into the cushion. Less is only a graze.
        private const float MinKickImpact = 0.2f;

        public static Trick Find(IReadOnlyList<SimEvent> events, CueStrike strike, ShotReport report)
        {
            Trick tricks = FindInStroke(events, strike);

            // The cue ball only arrives in the direction of the stroke if nothing bent its path.
            bool arrivedStraight = (tricks & (Trick.Kick | Trick.Swerve)) == 0;
            for (int i = 0; i < report.Pocketed.Count; i++)
            {
                int ball = report.Pocketed[i];
                int pocket = report.PocketedIn[i];
                bool isElsewhere = report.Call.PocketIndex >= 0 && report.Call.PocketIndex != pocket;
                if (ball == BallSet.Cue || isElsewhere) continue;

                tricks |= FindInPot(ball, new BallPath(events, ball, pocket), strike, report.FirstContact, arrivedStraight);
            }
            return tricks;
        }

        /// <summary>What the cue ball did on its way to the first ball.</summary>
        private static Trick FindInStroke(IReadOnlyList<SimEvent> events, CueStrike strike)
        {
            var tricks = Trick.None;
            foreach (SimEvent simEvent in events)
            {
                // Nothing else moves before the cue ball hits something, so all of these are its own.
                if (simEvent.Type == SimEventType.BallHitBall) break;
                if (simEvent.Type == SimEventType.BallPassedOver) tricks |= Trick.Jump;

                bool isRebound = simEvent.Speed >= MinKickImpact * strike.Speed;
                if (simEvent.Type == SimEventType.BallHitCushion && isRebound) tricks |= Trick.Kick;
            }

            float swerve = Mathf.Abs(strike.TipOffset.x) * Mathf.Sin(strike.Elevation * Mathf.Deg2Rad);
            if (tricks == Trick.None && swerve >= MinSwerve) tricks = Trick.Swerve;
            return tricks;
        }

        private static Trick FindInPot(int ball, BallPath path, CueStrike strike, int firstContact, bool arrivedStraight)
        {
            TableSpec table = Table.Spec;
            float tableLength = 2f * table.HalfLength;
            var tricks = Trick.None;

            int banks = path.CountBanks();
            if (banks == 1) tricks |= Trick.Bank;
            if (banks > 1) tricks |= Trick.DoubleBank;

            if (!path.WasHitByCueBall) tricks |= Trick.Combination;
            else if (firstContact != ball) tricks |= Trick.Carom;
            else if (arrivedStraight && IsThinCut(strike, path)) tricks |= Trick.ThinCut;

            if (path.Distance >= LongPotShare * tableLength) tricks |= Trick.LongPot;
            if (path.RanAlongRail(RailRunnerReach * table.BallRadius, RailRunnerShare * tableLength)) tricks |= Trick.RailRunner;
            return tricks;
        }

        private static bool IsThinCut(CueStrike strike, BallPath path)
        {
            bool isDirectionKnown = strike.Direction != Vector2.zero;
            return isDirectionKnown && Vector2.Angle(strike.Direction, path.FirstDirection) >= ThinCutDegrees;
        }
    }
}
