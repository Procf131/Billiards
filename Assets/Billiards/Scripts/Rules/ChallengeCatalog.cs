using System.Collections.Generic;
using Billiards.Core;
using UnityEngine;
using static Billiards.Rules.LayoutMath;

namespace Billiards.Rules
{
    /// <summary>
    /// All trick shot challenges, from easy to wow. Saved stars belong to a level's place in this list, so new
    /// levels go to the end.
    ///
    /// Positions come from LayoutMath. To correct one, change a distance or an angle, or just write a Vector2.
    /// </summary>
    public static class ChallengeCatalog
    {
        private const int Cue = BallSet.Cue;
        private const int Blocker = 8;
        private const int Helper = 9;

        public static IReadOnlyList<ChallengeLevel> Levels { get; } = new[]
        {
            StraightIn(), StopShot(), DrawBack(), FollowThrough(), AlongTheRail(), BankShot(), KickShot(),
            Combination(), Carom(), TwoInOne(), JumpShot(), SwerveShot(), ThreeInOne(),
            FiveInOne(), OneShotClear()
        };

        private static ChallengeLevel StraightIn()
        {
            var ball = new Vector2(0.5f, 0.1f);
            return new ChallengeLevel
            {
                Name = "Straight in",
                Hint = "Aim right through the middle of the ball and hit it gently.",
                Balls = { [1] = ball, [Cue] = CueBallFor(ball, PocketAt(TopRight), 0f, 0.45f) },
                Targets = new[] { 1 }
            };
        }

        private static ChallengeLevel StopShot()
        {
            var ball = new Vector2(0.65f, 0.2f);
            return new ChallengeLevel
            {
                Name = "Stop right there",
                Hint = "Hit the cue ball a little below the middle and it stops dead where it hits the ball.",
                Way = "with the cue ball stopping in the circle",
                Balls = { [2] = ball, [Cue] = CueBallFor(ball, PocketAt(TopRight), 0f, 0.4f) },
                Targets = new[] { 2 },
                CueBallGoal = ContactFor(ball, PocketAt(TopRight)),
                CueBallGoalRadius = 0.07f
            };
        }

        private static ChallengeLevel DrawBack()
        {
            var ball = new Vector2(0.45f, 0.05f);
            Vector2 cueBall = CueBallFor(ball, PocketAt(TopRight), 0f, 0.25f);
            return new ChallengeLevel
            {
                Name = "Come back to me",
                Hint = "Hit low and firm: the cue ball pots the ball and rolls back to where it started.",
                Way = "with the cue ball coming back into the circle",
                Balls = { [3] = ball, [Cue] = cueBall },
                Targets = new[] { 3 },
                CueBallGoal = cueBall,
                CueBallGoalRadius = 0.2f
            };
        }

        private static ChallengeLevel FollowThrough()
        {
            var ball = new Vector2(0.25f, -0.08f);
            return new ChallengeLevel
            {
                Name = "Follow me",
                Hint = "Hit high: the cue ball keeps rolling after the ball. Not too hard, or it drops as well.",
                Way = "with the cue ball rolling on into the circle",
                Balls = { [4] = ball, [Cue] = CueBallFor(ball, PocketAt(TopRight), 0f, 0.35f) },
                Targets = new[] { 4 },
                CueBallGoal = OnTheWay(ball, PocketAt(TopRight), 0.35f),
                CueBallGoalRadius = 0.2f
            };
        }

        private static ChallengeLevel AlongTheRail()
        {
            TableSpec table = TableSpec.Pool;
            var ball = new Vector2(0.35f, table.HalfWidth - table.BallRadius - 0.001f);
            Vector2 alongTheRail = ball + Vector2.right;
            return new ChallengeLevel
            {
                Name = "Along the rail",
                Hint = "Hit ball and cushion at the same time and the ball runs down the rail.",
                Balls = { [5] = ball, [Cue] = CueBallFor(ball, alongTheRail, 35f, 0.5f) },
                Targets = new[] { 5 },
                Pocket = TopRight
            };
        }

        private static ChallengeLevel BankShot()
        {
            var ball = new Vector2(0.25f, -0.15f);
            Vector2 aim = MirroredAtLongCushion(PocketAt(TopMiddle), -1f);
            return new ChallengeLevel
            {
                Name = "Off the cushion",
                Hint = "The pocket is behind you, so send the ball to the far cushion and let it come back.",
                Way = "off a cushion",
                Balls = { [6] = ball, [Cue] = CueBallFor(ball, aim, 0f, 0.35f) },
                Targets = new[] { 6 },
                Pocket = TopMiddle,
                Tricks = Trick.Bank | Trick.DoubleBank
            };
        }

        private static ChallengeLevel KickShot()
        {
            Vector2 ball = InJaws(TopRight);
            var cueBall = new Vector2(-0.5f, 0f);
            return new ChallengeLevel
            {
                Name = "The long way round",
                Hint = "The straight way is blocked. Bounce the cue ball off a long cushion first.",
                Way = "with the cue ball off a cushion first",
                Balls =
                {
                    [7] = ball,
                    [Cue] = cueBall,
                    [Blocker] = OnTheWay(cueBall, ball, 0.45f, 0.03f),
                    [Helper] = OnTheWay(cueBall, ball, 0.45f, -0.03f)
                },
                Targets = new[] { 7 },
                Tricks = Trick.Kick
            };
        }

        private static ChallengeLevel Combination()
        {
            var ball = new Vector2(0.65f, 0.25f);
            Vector2 pocket = PocketAt(TopRight);
            Vector2 middle = OnTheWay(ball, pocket, -0.14f);
            return new ChallengeLevel
            {
                Name = "Pass it on",
                Hint = "Hit the near ball so that it pots the far one.",
                Way = "with one ball potting the other",
                Balls = { [1] = ball, [Helper] = middle, [Cue] = CueBallFor(middle, ball, 0f, 0.3f) },
                Targets = new[] { 1 },
                Tricks = Trick.Combination
            };
        }

        private static ChallengeLevel Carom()
        {
            Vector2 ball = InJaws(TopRight);

            // Without spin the cue ball leaves the helper at a right angle to the way the helper goes.
            var contact = new Vector2(0.3f, 0.1f);
            Vector2 helper = OnTheWay(contact, ball, 0f, -TableSpec.Pool.BallDiameter);
            Vector2 helperGoes = contact + (helper - contact) * 10f;
            Vector2 cueBall = CueBallFor(helper, helperGoes, 50f, 0.45f);
            return new ChallengeLevel
            {
                Name = "Kiss and go",
                Hint = "Let the cue ball bounce off the near ball and roll on to the one at the pocket.",
                Way = "with the cue ball touching another ball first",
                Balls =
                {
                    [2] = ball,
                    [Helper] = helper,
                    [Cue] = cueBall,
                    [Blocker] = OnTheWay(cueBall, ball, 0.55f)
                },
                Targets = new[] { 2 },
                Tricks = Trick.Carom
            };
        }

        private static ChallengeLevel TwoInOne()
        {
            var middle = new Vector2(0.25f, 0f);
            return new ChallengeLevel
            {
                Name = "Two for one",
                Hint = "Hit the front ball full in the face. The two behind it know where to go.",
                Way = "both balls together",
                Balls =
                {
                    [Helper] = middle,
                    [1] = TouchingTowards(middle, PocketAt(TopRight)),
                    [2] = TouchingTowards(middle, PocketAt(BottomRight)),
                    [Cue] = new Vector2(-0.3f, 0f)
                },
                Targets = new[] { 1, 2 },
                BallsInOneShot = 2
            };
        }

        private static ChallengeLevel JumpShot()
        {
            Vector2 ball = InJaws(TopRight);
            Vector2 cueBall = ball + new Vector2(-1f, -1f).normalized * 0.85f;
            return new ChallengeLevel
            {
                Name = "Over the wall",
                Hint = "Raise the cue high, aim at one side of the far ball and pull all the way: the cue ball hops over the wall.",
                Way = "jumping over a ball",
                Balls =
                {
                    [3] = ball,
                    [Cue] = cueBall,
                    [Blocker] = OnTheWay(cueBall, ball, 0.19f),
                    [Helper] = OnTheWay(cueBall, ball, 0.19f, -0.06f),
                    [Helper + 1] = OnTheWay(cueBall, ball, 0.19f, 0.06f)
                },
                Targets = new[] { 3 },
                Tricks = Trick.Jump
            };
        }

        private static ChallengeLevel SwerveShot()
        {
            Vector2 ball = InJaws(TopRight);
            Vector2 cueBall = ball + new Vector2(-1f, -0.6f).normalized * 1f;
            return new ChallengeLevel
            {
                Name = "Round the corner",
                Hint = "Raise the cue a little and hit one side: the cue ball curves around the ball in the way.",
                Way = "with a curve around the ball",
                Balls = { [4] = ball, [Cue] = cueBall, [Blocker] = OnTheWay(cueBall, ball, 0.4f, 0.02f) },
                Targets = new[] { 4 },
                Tricks = Trick.Swerve
            };
        }

        private static ChallengeLevel ThreeInOne()
        {
            // In this and the next two levels the cue ball lies near the cushion on purpose: the cue has to go over the
            // rail, so the cue ball hops. From further away it bounces straight back into the middle pocket.

            // From here the three pockets lie just over 60 degrees apart, so three balls fit around the one in the middle.
            var middle = new Vector2(0f, -0.055f);
            return new ChallengeLevel
            {
                Name = "The fan",
                Hint = "Straight up the middle, and hard. Then watch all three.",
                Way = "all three balls together",
                Balls =
                {
                    [Helper] = middle,
                    [1] = TouchingTowards(middle, PocketAt(TopLeft)),
                    [2] = TouchingTowards(middle, PocketAt(TopMiddle)),
                    [3] = TouchingTowards(middle, PocketAt(TopRight)),
                    [Cue] = new Vector2(0f, -0.4f)
                },
                Targets = new[] { 1, 2, 3 },
                BallsInOneShot = 3
            };
        }

        private static ChallengeLevel FiveInOne()
        {
            // The fan again, with a second ball waiting on the way to each corner. The first one pushes it in and
            // has just enough roll left to follow.
            Vector2 middle = Vector2.zero;
            return new ChallengeLevel
            {
                Name = "High five",
                Hint = "Like the fan, straight up the middle. Hit hard enough for the back balls to follow the front ones.",
                Way = "all five balls together",
                Balls =
                {
                    [Helper] = middle,
                    [1] = TouchingTowards(middle, PocketAt(TopLeft)),
                    [2] = TouchingTowards(middle, PocketAt(TopMiddle)),
                    [3] = TouchingTowards(middle, PocketAt(TopRight)),
                    [4] = OnTheWay(PocketAt(TopLeft), middle, 0.2f),
                    [5] = OnTheWay(PocketAt(TopRight), middle, 0.2f),
                    [Cue] = new Vector2(0f, -0.327f)
                },
                Targets = new[] { 1, 2, 3, 4, 5 },
                BallsInOneShot = 5
            };
        }

        private static ChallengeLevel OneShotClear()
        {
            // Found by simulation. Hit hard enough, the black ball in the middle follows the others into the middle
            // pocket. Same colours left and right.
            var middle = new Vector2(0f, 0.01f);
            return new ChallengeLevel
            {
                Name = "The peacock",
                Hint = "Nine balls, one shot. Straight up the middle, as hard as it goes.",
                Way = "with the whole table cleared at once",
                IsSecret = true,
                Balls =
                {
                    [8] = middle,
                    [1] = TouchingTowards(middle, PocketAt(TopLeft)),
                    [2] = OnTheWay(PocketAt(TopLeft), middle, 0.44f),
                    [3] = OnTheWay(PocketAt(TopLeft), middle, 0.14f),
                    [9] = TouchingTowards(middle, PocketAt(TopRight)),
                    [10] = OnTheWay(PocketAt(TopRight), middle, 0.44f),
                    [11] = OnTheWay(PocketAt(TopRight), middle, 0.14f),
                    [7] = TouchingTowards(middle, PocketAt(TopMiddle)),
                    [15] = OnTheWay(PocketAt(TopMiddle), middle, 0.1f),
                    [Cue] = new Vector2(0f, -0.297f)
                },
                Targets = new[] { 1, 2, 3, 7, 8, 9, 10, 11, 15 },
                BallsInOneShot = 9
            };
        }
    }
}
