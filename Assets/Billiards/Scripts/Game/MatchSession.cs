using System;
using Billiards.Core;
using Billiards.Progress;
using Billiards.Rules;
using Billiards.Simulation;

namespace Billiards.Game
{
    /// <summary>
    /// One match from the first break to the last rack: rules, balls, score and bought help. It knows no input
    /// and no pictures, and takes chance from outside as a seed.
    /// </summary>
    internal sealed class MatchSession
    {
        private const float MagnetScale = 1.6f;

        private PhysicsParams physics;
        private readonly MatchScore score;
        private readonly ShotUndo undo = new ShotUndo();

        public MatchSession(MatchSettings settings, PhysicsParams physics, int firstBreaker)
        {
            Settings = settings;
            this.physics = physics;
            score = new MatchScore(settings.RaceTo, firstBreaker);
            Perks = HasHelp ? new PerkBank(settings.RealisticCue, IsSandbox) : null;
            CountsForRecords = !settings.MoveBalls;
            Rules = RackSetup.CreateRules(settings, firstBreaker);
            Balls = new TableSimulation(physics);
        }

        public MatchSettings Settings { get; private set; }

        /// <summary>Null when the match is played without trick points.</summary>
        public PerkBank Perks { get; private set; }
        public IPoolRules Rules { get; private set; }
        public TableSimulation Balls { get; private set; }
        public int ShotNumber { get; private set; }

        public MatchSnapshot Snapshot => Rules.Snapshot;

        /// <summary>What the current player has to do first.</summary>
        public TurnStage FirstStage
        {
            get
            {
                MatchSnapshot match = Snapshot;
                if (match.Phase == MatchPhase.RackOver) return score.IsDecided ? TurnStage.MatchOver : TurnStage.RackOver;
                if (match.HasChoices) return TurnStage.Choosing;
                // In the sandbox the white can be moved all the time, but nobody has to.
                if (match.Mode == GameMode.Sandbox && Balls.GetBall(BallSet.Cue).InPlay) return TurnStage.Aiming;
                return match.BallInHand != BallInHand.None ? TurnStage.PlacingCueBall : TurnStage.Aiming;
            }
        }

        public int RacksWon(int player)
        {
            return score.RacksWon(player);
        }

        /// <summary>False once players could move the balls in this match.</summary>
        public bool CountsForRecords { get; private set; }

        private bool IsSandbox => Settings.Mode == GameMode.Sandbox;

        /// <summary>Help for a shot costs trick points. In the sandbox it is free and always there.</summary>
        private bool HasHelp => Settings.TrickPoints || IsSandbox;

        /// <summary>Has the current player bought this for the coming shot?</summary>
        public bool Has(Perk perk)
        {
            return Perks != null && Perks.IsActive(Snapshot.CurrentPlayer, perk);
        }

        public void RackBalls(int seed)
        {
            Table.Use(RackSetup.TableFor(Settings));
            Balls = RackSetup.CreateRack(physics, Settings, seed);
            ShotNumber = 0;
        }

        /// <summary>
        /// Other house rules from the next shot on. Game, table, race and score stay. Trick points start at zero when
        /// they are switched on. New wild balls come with the next rack, but they can be tamed at once.
        /// </summary>
        public void ChangeRules(MatchSettings wanted, PhysicsParams newPhysics)
        {
            MatchSettings settings = Settings;
            settings.Calls = wanted.Calls;
            settings.Views = wanted.Views;
            settings.AimAid = wanted.AimAid;
            settings.RealisticCue = wanted.RealisticCue;
            settings.TrickPoints = wanted.TrickPoints;
            settings.WildBalls = wanted.WildBalls;
            settings.MoveBalls = wanted.MoveBalls;
            settings.WalkToShots = wanted.WalkToShots;
            if (settings.MoveBalls) CountsForRecords = false; // and it stays like that
            settings.Speed = wanted.Speed;
            Settings = settings;
            physics = newPhysics;

            if (!HasHelp) Perks = null;
            else if (Perks == null) Perks = new PerkBank(settings.RealisticCue, IsSandbox);
            else Perks.ChangeCueing(settings.RealisticCue);
            (Rules as EightBallRules)?.ChangeCalls(settings.Calls);
            if (settings.WildBalls || IsSandbox) return; // there the player picks them one by one
            for (int id = 0; id < BallSet.Count; id++) Balls.SetKind(id, BallKind.Normal);
        }

        /// <summary>The players take turns breaking.</summary>
        public void StartNextRack(int seed)
        {
            score.AlternateBreak();
            Rules = RackSetup.CreateRules(Settings, score.BreakingPlayer);
            RackBalls(seed);
        }

        /// <param name="seed">Used if the choice means a new rack.</param>
        public void Choose(TurnChoice choice, int seed)
        {
            if (Rules.Choose(choice)) RackBalls(seed);
        }

        /// <summary>Call before the cue ball is struck.</summary>
        public void BeginShot(ShotCall call)
        {
            ShotNumber++;
            undo.Save(Balls, Rules);
            if (Has(Perk.MagnetPocket)) Balls.HelpPocket(call.PocketIndex, MagnetScale); // without a call every pocket helps
        }

        /// <summary>Lets the referee judge a finished shot and carries out what he says, unless a second chance takes it back.</summary>
        public ShotVerdict EndShot(ShotReport report)
        {
            var verdict = new ShotVerdict { Result = Rules.Resolve(report), Awards = Array.Empty<TrickAward>() };
            if (Perks != null)
            {
                if (Settings.TrickPoints) verdict.Awards = TrickScorer.Score(report, verdict.Result);
                verdict.Earnings = Perks.EndShot(verdict.Result, report.Call, verdict.Awards);
            }

            if (verdict.IsUndone)
            {
                Rules = undo.Restore(Balls);
                return verdict;
            }

            RackSetup.Respot(Balls, Settings.Mode, verdict.Result.Respots, Snapshot.BallInHand != BallInHand.None);
            if (verdict.Result.Winner >= 0) score.AddRack(verdict.Result.Winner);
            return verdict;
        }
    }
}
