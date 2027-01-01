using Billiards.Core;

namespace Billiards.Rules
{
    /// <summary>
    /// The fouls that the games share. When several happen at once only the most important one is reported: first
    /// what changed on the table (cue ball potted, ball gone), then the stroke, then what was hit.
    /// </summary>
    internal static class FoulJudge
    {
        private const int MinBallsToCushionOnBreak = 4;

        /// <summary>Fouls in every game and on every shot, whatever the ball on is.</summary>
        public static Foul JudgeStroke(ShotReport report)
        {
            if (report.Pocketed.Contains(BallSet.Cue)) return Foul.Scratch;
            if (report.OffTable.Count > 0) return Foul.BallOffTable;
            return report.DoubleHit ? Foul.DoubleHit : Foul.None;
        }

        /// <summary>Pool. A bad break outranks everything, because in 8-ball it gives the opponent more options.</summary>
        public static Foul JudgeBreak(ShotReport report, bool legalFirstContact)
        {
            bool openedTheRack = DroppedObjectBall(report)
                || report.ObjectBallsToCushion >= MinBallsToCushionOnBreak;

            if (!legalFirstContact || !openedTheRack) return Foul.IllegalBreak;
            return JudgeStroke(report);
        }

        /// <summary>Pool, any shot after the break.</summary>
        /// <param name="ballInHand">The right the shooter had on this shot.</param>
        public static Foul JudgeShot(ShotReport report, BallInHand ballInHand, bool legalFirstContact)
        {
            Foul strokeFoul = JudgeStroke(report);
            if (strokeFoul != Foul.None) return strokeFoul;

            if (report.FirstContact < 0) return Foul.NoContact;
            if (ballInHand == BallInHand.BehindHeadString && report.ContactBehindHeadString)
            {
                return Foul.PlayedBehindHeadString;
            }
            if (!legalFirstContact) return Foul.WrongBallFirst;
            if (report.Pocketed.Count == 0 && !report.CushionAfterContact) return Foul.NoCushionAfterContact;
            return Foul.None;
        }

        public static bool DroppedObjectBall(ShotReport report)
        {
            return report.Pocketed.Exists(id => id != BallSet.Cue);
        }

        /// <summary>Into a pocket or over the rail.</summary>
        public static bool HasLeftTable(ShotReport report, int ballId)
        {
            return report.Pocketed.Contains(ballId) || report.OffTable.Contains(ballId);
        }
    }
}
