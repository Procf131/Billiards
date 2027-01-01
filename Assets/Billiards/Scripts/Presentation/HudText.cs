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
        public static string Status(TurnStage stage, MatchSnapshot match, bool versusComputer)
        {
            PlayerLines player = PlayerLines.Of(match.CurrentPlayer, versusComputer);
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

        /// <summary>9-ball: a third foul in a row loses the rack, and the player must be told before shooting.</summary>
        public static bool IsOnTwoFouls(MatchSnapshot match, int player)
        {
            return match.FoulsOf(player) == 2;
        }

        /// <summary>
        /// What the last shot changed, or an empty string if there is nothing worth announcing. Who is next
        /// and whether they have ball in hand is the job of Status, right above it on the screen.
        /// </summary>
        public static string Announcement(TurnResult result, MatchSnapshot afterShot, bool versusComputer)
        {
            PlayerLines shooter = PlayerLines.Of(result.Shooter, versusComputer);
            var parts = new List<string>();

            if (result.Foul != Foul.None)
            {
                parts.Add(DescribeFoul(result.Foul));
                if (IsOnTwoFouls(afterShot, result.Shooter)) parts.Add(shooter.IsOnTwoFouls);
                if (result.PenaltyPoints > 0)
                {
                    PlayerLines opponent = PlayerLines.Of(1 - result.Shooter, versusComputer);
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
        public static string Tally(int wonByFirst, int wonBySecond, bool versusComputer)
        {
            if (wonByFirst == wonBySecond) return $"Tonight it is {wonByFirst} : {wonBySecond}";

            int leader = wonByFirst > wonBySecond ? 0 : 1;
            int more = System.Math.Max(wonByFirst, wonBySecond);
            int fewer = System.Math.Min(wonByFirst, wonBySecond);
            return $"{PlayerLines.Of(leader, versusComputer).LeadsTonight} {more} : {fewer}";
        }

        /// <summary>Why the current player has to choose something before the next shot.</summary>
        public static (string title, string explanation) ChoiceReason(
            MatchSnapshot match, TurnResult lastResult, bool versusComputer)
        {
            if (match.Mode == GameMode.Snooker)
            {
                return ("After a foul", "Play from where the balls lie, or make your opponent play again.");
            }
            if (lastResult.WasPushOut)
            {
                string title = PlayerLines.Of(lastResult.Shooter, versusComputer).PushedOut;
                return (title, "Take the shot from here or hand it back.");
            }
            if (lastResult.WasWeakBreak) return ("Weak break", "Fewer than three balls crossed the line.");
            if (lastResult.Foul == Foul.IllegalBreak)
            {
                return ("Illegal break", "Fewer than four balls reached a cushion.");
            }
            return ("Eight ball on the break", "It is back on its spot. Play on or break again.");
        }

        public static string RackEndReason(MatchSnapshot match, bool versusComputer)
        {
            string winner = PlayerLines.Of(match.Winner, versusComputer).Name;
            string loser = PlayerLines.Of(1 - match.Winner, versusComputer).Name;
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

        private static string DescribeFoul(Foul foul)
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
                case Foul.IllegalBreak: return "Illegal break: too few balls reached a cushion.";
                default: return "Foul.";
            }
        }
    }
}
