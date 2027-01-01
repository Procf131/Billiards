using System;
using System.Collections.Generic;
using Billiards.Core;
using Billiards.Simulation;
using UnityEngine;

namespace Billiards.Game
{
    public enum TrickStage
    {
        None,
        Searching,

        /// <summary>The cards are open: the player flips through the offers.</summary>
        Choosing,

        /// <summary>An offer was accepted and waits to be played.</summary>
        Ready,
        NothingFound
    }

    /// <summary>
    /// Bought help with a trick shot. The computer offers a few, the player picks one, aims roughly along its
    /// line and releases inside its power window. Then exactly the shot that was found is played. Anything else
    /// is the player's own shot.
    /// </summary>
    public sealed class TrickPlay
    {
        private const float SnapDegrees = 1.5f;
        private const float SearchSeconds = 3.5f; // then nothing more will come
        private const float NoticeSeconds = 5f; // so long the players are told that there is nothing

        // Slow motion while the ball of the trick rolls into its pocket.
        private const float DropDistance = 0.16f; // in metres, from the centre of the pocket

        private readonly List<SuggestedShot> offers = new List<SuggestedShot>();
        private int searchNumber;
        private float searchTime;
        private bool isBeingPlayed;

        /// <summary>GameController.StateChanged is raised as well.</summary>
        public event Action Changed;

        internal event Action FoundNothing;

        public TrickStage Stage { get; private set; }
        public IReadOnlyList<SuggestedShot> Offers => offers;

        /// <summary>Card on top, also after it was accepted. -1 without offers.</summary>
        public int Index { get; private set; } = -1;

        /// <summary>The offer that is shown or ready to be played.</summary>
        public SuggestedShot? Current => Stage == TrickStage.Choosing || Stage == TrickStage.Ready ? offers[Index] : (SuggestedShot?)null;

        // --- Finding and choosing ---

        internal void Search(ITrickSpotter spotter, int ball = -1, int pocket = -1)
        {
            Stop();
            Stage = TrickStage.Searching;
            searchTime = 0f;
            int number = searchNumber;
            spotter.FindTrickShots(shot =>
            {
                if (number == searchNumber) Add(shot); // otherwise the table has changed since
            }, ball, pocket);
            Changed?.Invoke();
        }

        /// <summary>Forgets everything. Late answers of a search are ignored from now on.</summary>
        internal void Stop()
        {
            searchNumber++;
            offers.Clear();
            Index = -1;
            isBeingPlayed = false;
            Stage = TrickStage.None;
        }

        internal void Tick(float deltaTime)
        {
            bool isWaiting = Stage == TrickStage.Searching || Stage == TrickStage.NothingFound;
            if (!isWaiting) return;

            searchTime += deltaTime;
            if (Stage == TrickStage.NothingFound)
            {
                if (searchTime > SearchSeconds + NoticeSeconds) Enter(TrickStage.None);
                return;
            }
            if (searchTime <= SearchSeconds) return;

            FoundNothing?.Invoke();
            Enter(TrickStage.NothingFound);
        }

        /// <summary>Next (+1) or previous (-1) card.</summary>
        public void Flip(int step)
        {
            if (Stage != TrickStage.Choosing || offers.Count < 2) return;
            Index = (Index + step + offers.Count) % offers.Count;
            Changed?.Invoke();
        }

        /// <summary>Takes the card on top. Spin, cue angle, bridge and call are set; the player aims and shoots.</summary>
        public void Accept()
        {
            if (Stage == TrickStage.Choosing) Enter(TrickStage.Ready);
        }

        /// <summary>Puts the cards away. Reopen brings them back.</summary>
        public void Dismiss()
        {
            if (Stage == TrickStage.Choosing || Stage == TrickStage.Ready) Enter(TrickStage.None);
        }

        public void Reopen()
        {
            if (offers.Count > 0) Enter(TrickStage.Choosing);
        }

        private void Add(SuggestedShot shot)
        {
            offers.Add(shot);
            if (Stage != TrickStage.Searching)
            {
                Changed?.Invoke();
                return;
            }
            Index = 0;
            Enter(TrickStage.Choosing);
        }

        private void Enter(TrickStage stage)
        {
            Stage = stage;
            Changed?.Invoke();
        }

        // --- Playing ---

        /// <summary>The line of the trick if the aim is close to it, otherwise the aim itself.</summary>
        internal Vector2 Snap(Vector2 aim)
        {
            return IsOnLine(aim) ? offers[Index].Strike.Direction : aim;
        }

        /// <summary>Call when a shot is played. Returns the trick itself if the player did their part.</summary>
        internal PlayedShot Play(PlayedShot own)
        {
            if (Stage != TrickStage.Ready) return own;

            SuggestedShot trick = offers[Index];
            isBeingPlayed = true;
            bool isInWindow = Mathf.Abs(own.Power01 - trick.Power01) <= trick.PowerTolerance;
            bool hasSameSpin = Vector2.Distance(own.Strike.TipOffset, trick.Strike.TipOffset) < 0.1f;
            if (!isInWindow || !hasSameSpin || !IsOnLine(own.Strike.Direction)) return own;

            own.Strike = trick.Strike;
            own.Power01 = trick.Power01;
            return own;
        }

        /// <summary>True while the ball of the trick is about to drop.</summary>
        internal bool IsAboutToDrop(TableSimulation table)
        {
            if (!isBeingPlayed || offers[Index].PocketIndex < 0) return false;
            BallState ball = table.GetBall(offers[Index].BallId);
            Vector2 toPocket = Table.Geometry.Pockets[offers[Index].PocketIndex].Center - ball.Position;
            return ball.InPlay && toPocket.magnitude < DropDistance && Vector2.Dot(ball.Velocity, toPocket) > 0f;
        }

        /// <summary>The trick that has just worked, or null. Ask after every shot.</summary>
        internal SuggestedShot? Succeeded(ShotReport report, TurnResult result)
        {
            if (!isBeingPlayed || result.Foul != Foul.None) return null;
            SuggestedShot trick = offers[Index];
            return report.PocketOf(trick.BallId) == trick.PocketIndex && trick.PocketIndex >= 0 ? trick : (SuggestedShot?)null;
        }

        private bool IsOnLine(Vector2 aim)
        {
            return Stage == TrickStage.Ready && Vector2.Angle(aim, offers[Index].Strike.Direction) <= SnapDegrees;
        }
    }
}
