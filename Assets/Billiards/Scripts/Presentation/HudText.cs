using System.Collections.Generic;
using Billiards.Core;
using Billiards.Game;

namespace Billiards.Presentation
{
    /// <summary>Puts match state into plain words. No UI types in here, so it can be read and tested alone.</summary>
    public static class HudText
    {
        // Same order as TableGeometry.Pockets, as seen from above.
        private static readonly string[] PocketNames =
        {
            "top left corner", "top middle", "top right corner",
            "bottom right corner", "bottom middle", "bottom left corner"
        };

        // Built once, because the call is shown every frame.
        private static readonly string[] CalledPockets = System.Array.ConvertAll(PocketNames, name => "Called: " + name);

        /// <summary>Returns ready-made strings only: this runs every frame while spin keys are held.</summary>
        public static string Status(TurnStage stage, MatchSnapshot match, Seats seats)
        {
            if (match.Mode == GameMode.Challenge) return ChallengeStatus(stage, match);
            if (match.Mode == GameMode.Sandbox) return stage == TurnStage.PlacingCueBall ? "Place the cue ball" : "";

            PlayerLines player = PlayerLines.Of(match.CurrentPlayer, seats);
            switch (stage)
            {
                case TurnStage.Choosing: return player.Deciding;
                case TurnStage.PlacingCueBall: return player.PlacingCueBall;
                case TurnStage.Simulating: return "Balls are rolling";
                case TurnStage.RackOver: return match.Mode == GameMode.Snooker ? "Frame over" : "Rack over";
                case TurnStage.MatchOver: return "Match over";
                case TurnStage.Menu: return "";
            }

            if (match.Phase == MatchPhase.Break) return player.Breaking;
            if (IsOnTwoFouls(match, match.CurrentPlayer)) return player.ShootingOnTwoFouls;
            return match.IsOnEight(match.CurrentPlayer) ? player.ShootingEight : player.Shooting;
        }

        // Alone at the table nobody has to be told whose turn it is.
        private static string ChallengeStatus(TurnStage stage, MatchSnapshot match)
        {
            switch (stage)
            {
                case TurnStage.PlacingCueBall: return "Place the cue ball";
                case TurnStage.Aiming: return match.ShotsLeft == 1 ? "Last shot" : "Your shot";
                default: return "";
            }
        }

        /// <summary>9-ball: a third foul in a row loses the rack, and the player must be told before shooting.</summary>
        public static bool IsOnTwoFouls(MatchSnapshot match, int player)
        {
            return match.FoulsOf(player) == 2;
        }

        /// <summary>
        /// What the last shot changed, or an empty string if there is nothing worth announcing. Who is next
        /// and whether they have ball in hand is the job of Status, right above it on the screen.
        /// </summary>
        public static string Announcement(TurnResult result, MatchSnapshot afterShot, Seats seats)
        {
            PlayerLines shooter = PlayerLines.Of(result.Shooter, seats);
            var parts = new List<string>();

            if (result.Foul != Foul.None)
            {
                parts.Add(DescribeFoul(result.Foul));
                if (IsOnTwoFouls(afterShot, result.Shooter)) parts.Add(shooter.IsOnTwoFouls);
                if (result.PenaltyPoints > 0)
                {
                    PlayerLines opponent = PlayerLines.Of(1 - result.Shooter, seats);
                    parts.Add($"{opponent.GetsPoints} {result.PenaltyPoints} points.");
                }
                if (afterShot.FreeBall) parts.Add("Free ball!");
            }
            else if (result.WasPushOut) parts.Add(shooter.PushedOut + ".");
            else if (result.MissedCall) parts.Add("Not the called shot, the turn passes.");

            if (result.GroupsJustAssigned) parts.Add(DescribeGroup(shooter, afterShot.GroupOf(result.Shooter)));

            if (afterShot.TouchingBall >= 0) parts.Add("Touching ball: you may play away from it.");

            // In snooker colours come back all the time, that is no news.
            if (afterShot.Mode != GameMode.Snooker) AddRespots(result.Respots, parts);
            return string.Join(" ", parts);
        }

        public static string DescribeRefusal(ShotRefusal refusal)
        {
            return refusal == ShotRefusal.PocketNotCalled ? "Call a pocket first." : "Not possible right now.";
        }

        /// <summary>"Player 1 leads tonight 3 : 1": matches since the program was started.</summary>
        public static string Tally(int wonByFirst, int wonBySecond, Seats seats)
        {
            if (wonByFirst == wonBySecond) return $"Tonight it is {wonByFirst} : {wonBySecond}";

            int leader = wonByFirst > wonBySecond ? 0 : 1;
            int more = System.Math.Max(wonByFirst, wonBySecond);
            int fewer = System.Math.Min(wonByFirst, wonBySecond);
            return $"{PlayerLines.Of(leader, seats).LeadsTonight} {more} : {fewer}";
        }

        public static string RackEndReason(MatchSnapshot match, Seats seats)
        {
            string winner = PlayerLines.Of(match.Winner, seats).Name;
            string loser = PlayerLines.Of(1 - match.Winner, seats).Name;
            switch (match.End)
            {
                case RackEnd.EightBallPotted: return winner + " cleared the group and sank the eight ball.";
                case RackEnd.NineBallPotted: return winner + " sank the nine ball.";
                case RackEnd.EightBallTooEarly: return loser + " sank the eight ball too early.";
                case RackEnd.EightBallWrongPocket: return loser + " sank the eight ball in the wrong pocket.";
                case RackEnd.FoulOnEightBall: return loser + " fouled while sinking the eight ball.";
                case RackEnd.ThreeFouls: return loser + " fouled three times in a row.";
                case RackEnd.MorePoints: return $"{match.PointsOf(match.Winner)} points to {match.PointsOf(1 - match.Winner)}.";
                default: return "";
            }
        }

        public static string PocketName(int pocketIndex)
        {
            return PocketNames[pocketIndex];
        }

        public static bool HasCall(ShotCall call)
        {
            return call.Safety || call.PocketIndex >= 0;
        }

        /// <summary>The announced shot, or how to announce one.</summary>
        public static string DescribeCall(ShotCall call)
        {
            if (!HasCall(call)) return "Call a pocket";
            return call.Safety ? "Called: safety" : CalledPockets[call.PocketIndex];
        }

        private static void AddRespots(int[] respots, List<string> parts)
        {
            if (System.Array.IndexOf(respots, BallSet.Eight) >= 0) parts.Add("Eight ball respotted.");
            else if (System.Array.IndexOf(respots, BallSet.Nine) >= 0) parts.Add("Nine ball respotted.");
        }

        private static string DescribeGroup(PlayerLines player, BallGroup group)
        {
            return group == BallGroup.Solids ? player.PlaysSolids : player.PlaysStripes;
        }

        public static string DescribeFoul(Foul foul)
        {
            switch (foul)
            {
                case Foul.Scratch: return "Foul: the cue ball was pocketed.";
                case Foul.NoContact: return "Foul: no ball was hit.";
                case Foul.WrongBallFirst: return "Foul: wrong ball hit first.";
                case Foul.NoCushionAfterContact: return "Foul: no ball reached a cushion.";
                case Foul.PlayedBehindHeadString: return "Foul: a ball past the line must be hit first.";
                case Foul.WrongBallPotted: return "Foul: a ball dropped that was not on.";
                case Foul.SnookeredByFreeBall: return "Foul: snookered behind the free ball.";
                case Foul.JumpShot: return "Foul: the white jumped over a ball.";
                case Foul.DoubleHit: return "Foul: the cue touched the white twice.";
                case Foul.BallOffTable: return "Foul: a ball left the table.";
                case Foul.IllegalBreak: return "Illegal break: too few balls reached a cushion.";
                default: return "Foul.";
            }
        }
    }
}
