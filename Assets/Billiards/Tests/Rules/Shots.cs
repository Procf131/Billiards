using Billiards.Core;

namespace Billiards.Tests.Rules
{
    /// <summary>Builds shot reports that read like sentences: Hit(3).Calling(3, 0).AndDrop(3, Cue).</summary>
    internal static class Shots
    {
        public const int Cue = BallSet.Cue;
        public const int Eight = BallSet.Eight;
        public const int Nine = BallSet.Nine;

        /// <summary>Balls drop here unless a test says otherwise.</summary>
        public const int UsualPocket = 0;
        public const int OtherPocket = 3;

        /// <summary>A clean shot: touches this ball first, then something reaches a cushion.</summary>
        public static ShotReport Hit(int ballId)
        {
            return new ShotReport { FirstContact = ballId, CushionAfterContact = true, ObjectBallsToCushion = 1 };
        }

        public static ShotReport HitNothing()
        {
            return new ShotReport();
        }

        /// <summary>Hits this ball first and makes it as called.</summary>
        public static ShotReport Pot(int ballId)
        {
            return Hit(ballId).Calling(ballId, UsualPocket).AndDrop(ballId);
        }

        /// <summary>A break that is strong enough for the three-ball rule unless a test says otherwise.</summary>
        public static ShotReport BreakSending(int ballsToCushion)
        {
            ShotReport shot = Hit(1);
            shot.ObjectBallsToCushion = ballsToCushion;
            shot.ObjectBallsPastHeadString = 3;
            return shot;
        }

        public static ShotReport WithBallsPastHeadString(this ShotReport shot, int count)
        {
            shot.ObjectBallsPastHeadString = count;
            return shot;
        }

        public static ShotReport BehindHeadString(this ShotReport shot)
        {
            shot.ContactBehindHeadString = true;
            return shot;
        }

        public static ShotReport AndDrop(this ShotReport shot, params int[] ballIds)
        {
            foreach (int id in ballIds)
            {
                shot.Pocketed.Add(id);
                shot.PocketedIn.Add(UsualPocket);
            }
            return shot;
        }

        public static ShotReport AndLose(this ShotReport shot, params int[] ballIds)
        {
            shot.OffTable.AddRange(ballIds);
            return shot;
        }

        public static ShotReport HittingTheCueBallTwice(this ShotReport shot)
        {
            shot.DoubleHit = true;
            return shot;
        }

        public static ShotReport Calling(this ShotReport shot, int ballId, int pocketIndex)
        {
            shot.Call.BallId = ballId;
            shot.Call.PocketIndex = pocketIndex;
            return shot;
        }

        public static ShotReport AsSafety(this ShotReport shot)
        {
            shot.Call.Safety = true;
            return shot;
        }

        public static ShotReport AsPushOut(this ShotReport shot)
        {
            shot.Call.PushOut = true;
            return shot;
        }

        public static ShotReport WithoutCushion(this ShotReport shot)
        {
            shot.CushionAfterContact = false;
            shot.ObjectBallsToCushion = 0;
            return shot;
        }
    }
}
