using Billiards.Core;

namespace Billiards.Rules
{
    /// <summary>The fouls that 8-ball and 9-ball share. When several apply, the most important one is reported.</summary>
    internal static class FoulJudge
    {
        private const int MinBallsToCushionOnBreak = 4;

        /// <summary>A bad break outranks a scratch, because in 8-ball it gives the opponent more options.</summary>
        public static Foul JudgeBreak(ShotReport report, bool legalFirstContact)
        {
            bool openedTheRack = DroppedObjectBall(report)
                || report.ObjectBallsToCushion >= MinBallsToCushionOnBreak;

            if (!legalFirstContact || !openedTheRack) return Foul.IllegalBreak;
            return Scratched(report) ? Foul.Scratch : Foul.None;
        }

        /// <param name="ballInHand">The right the shooter had on this shot.</param>
        public static Foul JudgeShot(ShotReport report, BallInHand ballInHand, bool legalFirstContact)
        {
            if (Scratched(report)) return Foul.Scratch;
            if (report.FirstContact < 0) return Foul.NoContact;
            if (ballInHand == BallInHand.BehindHeadString && report.ContactBehindHeadString)
            {
                return Foul.PlayedBehindHeadString;
            }
            if (!legalFirstContact) return Foul.WrongBallFirst;
            if (report.Pocketed.Count == 0 && !report.CushionAfterContact) return Foul.NoCushionAfterContact;
            return Foul.None;
        }

        public static bool Scratched(ShotReport report)
        {
            return report.Pocketed.Contains(BallSet.Cue);
        }

        public static bool DroppedObjectBall(ShotReport report)
        {
            return report.Pocketed.Exists(id => id != BallSet.Cue);
        }
    }
}
