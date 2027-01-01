using System.Collections.Generic;
using System.Linq;
using Billiards.Core;

namespace Billiards.Rules
{
    /// <summary>
    /// Boils the event stream of one shot down to the facts the referee needs.
    /// Call Begin, then Record for every event in time order, then Finish.
    /// </summary>
    public sealed class ShotRecorder
    {
        private readonly HashSet<int> objectBallsToCushion = new HashSet<int>();
        private readonly HashSet<int> objectBallsAcrossHeadString = new HashSet<int>();
        private readonly List<SimEvent> events = new List<SimEvent>();
        private CueStrike strike;
        private bool cueBallCrossedHeadString;
        private ShotReport report = new ShotReport();

        /// <param name="strike">The stroke about to be played. Without it, swerve and thin cuts go unrecognised.</param>
        public void Begin(ShotCall call, CueStrike strike = default)
        {
            // A new report instead of clearing the old one, because the caller may still hold on to it.
            report = new ShotReport { Call = call };
            objectBallsToCushion.Clear();
            objectBallsAcrossHeadString.Clear();
            events.Clear();
            this.strike = strike;
            cueBallCrossedHeadString = false;
        }

        public void Record(SimEvent simEvent)
        {
            events.Add(simEvent);
            switch (simEvent.Type)
            {
                case SimEventType.BallHitBall:
                    RecordBallContact(simEvent);
                    break;
                case SimEventType.BallHitCushion:
                    RecordCushion(simEvent.BallId);
                    break;
                case SimEventType.BallPocketed:
                    report.Pocketed.Add(simEvent.BallId);
                    report.PocketedIn.Add(simEvent.OtherId);
                    break;
                case SimEventType.BallOffTable:
                    report.OffTable.Add(simEvent.BallId);
                    break;
                case SimEventType.CueHitAgain:
                    report.DoubleHit = true;
                    break;
                case SimEventType.BallCrossedHeadString:
                    RecordHeadStringCrossing(simEvent.BallId);
                    break;
            }
        }

        public ShotReport Finish()
        {
            report.ObjectBallsToCushion = objectBallsToCushion.Count;

            // A ball that crossed and then dropped is left out: the break rule adds dropped balls separately.
            report.ObjectBallsPastHeadString =
                objectBallsAcrossHeadString.Count(id => !report.Pocketed.Contains(id));
            report.Tricks = TrickFinder.Find(events, strike, report);
            return report;
        }

        private void RecordBallContact(SimEvent hit)
        {
            bool involvesCueBall = hit.BallId == BallSet.Cue || hit.OtherId == BallSet.Cue;
            if (HasContact || !involvesCueBall) return;

            report.FirstContact = hit.BallId == BallSet.Cue ? hit.OtherId : hit.BallId;
            report.ContactBehindHeadString =
                hit.Position.x < Table.Spec.HeadStringX && !cueBallCrossedHeadString;
        }

        private void RecordHeadStringCrossing(int ballId)
        {
            if (ballId == BallSet.Cue) cueBallCrossedHeadString = true;
            else objectBallsAcrossHeadString.Add(ballId);
        }

        private void RecordCushion(int ballId)
        {
            if (HasContact) report.CushionAfterContact = true;
            if (ballId != BallSet.Cue) objectBallsToCushion.Add(ballId);
        }

        private bool HasContact => report.FirstContact >= 0;
    }
}
