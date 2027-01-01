using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Sockets;
using Billiards.Core;
using Billiards.Game;
using UnityEngine;

namespace Billiards.Online
{
    public enum OnlineState
    {
        Offline,

        /// <summary>Hosting, and nobody has joined yet.</summary>
        WaitingForGuest,

        /// <summary>On the way to a host.</summary>
        Connecting,
        Playing
    }

    /// <summary>
    /// Keeps two games on two computers the same: passes on every decision that is made here, and carries out the
    /// ones from there as soon as this game is ready for them. The host is player 1 and deals the racks.
    /// </summary>
    public sealed class OnlineMatch : MonoBehaviour
    {
        private const float AimsPerSecond = 15f;
        private const float RepeatAimSeconds = 0.5f; // in case nothing changes: the other game may have missed the start
        private const float AimFollowRate = 14f;
        private const float NoticeableCorrection = 0.001f; // metres

        [SerializeField] private GameController game;

        private readonly Queue<Decision> waiting = new Queue<Decision>();
        private IMatchLink link;
        private MatchSettings hostSettings;
        private bool isHost;
        private bool hasStarted;
        private int match;

        private AimState sentAim;
        private float lastAimTime;
        private AimState? remoteAim;
        private AimState shownAim;

        /// <summary>State or Problem has changed.</summary>
        public event Action Changed;

        public OnlineState State { get; private set; }

        /// <summary>Why the last connection ended, for the player. Null if they ended it themselves.</summary>
        public string Problem { get; private set; }

        /// <summary>For tests: the computer plays for the guest.</summary>
        public bool ComputerPlaysForGuest { get; set; }

        private void OnEnable()
        {
            game.Decided += OnDecided;
            game.StateChanged += OnStateChanged;
        }

        private void OnDisable()
        {
            game.Decided -= OnDecided;
            game.StateChanged -= OnStateChanged;
            Close(null);
        }

        // --- Connecting ---

        public void Host(MatchSettings settings)
        {
            try
            {
                hostSettings = settings;
                hostSettings.ComputerPlaysPlayer2 = false;
                Begin(TcpLink.Host(), true, OnlineState.WaitingForGuest);
            }
            catch (SocketException)
            {
                Close("This computer is already hosting a match.");
            }
        }

        public void Join(string address)
        {
            Begin(TcpLink.Join(address), false, OnlineState.Connecting);
        }

        public void Leave()
        {
            Close(null);
        }

        private void Begin(IMatchLink newLink, bool asHost, OnlineState state)
        {
            link?.Dispose();
            link = newLink;
            isHost = asHost;
            hasStarted = false;
            match = 0;
            waiting.Clear();
            remoteAim = null;
            SetState(state, null);
            link.Send(Message.Hello()); // waits in the link until somebody is there
        }

        private void Close(string problem)
        {
            bool wasPlaying = State == OnlineState.Playing;
            link?.Dispose();
            link = null;
            waiting.Clear();
            remoteAim = null;
            game.RemotePlayer = -1;
            game.IsGuest = false;
            SetState(OnlineState.Offline, problem);
            if (wasPlaying && game.Stage != TurnStage.Menu) game.ReturnToMenu();
        }

        private void SetState(OnlineState state, string problem)
        {
            State = state;
            Problem = problem;
            Changed?.Invoke();
        }

        // --- Every frame ---

        private void Update()
        {
            if (link == null) return;

            Receive();
            if (link != null && link.State == LinkState.Closed) Close(link.Problem);
            if (State != OnlineState.Playing) return;

            CarryOutDecisions();
            SendAim();
            ShowRemoteAim();
        }

        private void Receive()
        {
            try
            {
                while (link != null && link.TryReceive(out byte[] message)) Read(message);
            }
            catch (Exception e) when (e is IOException || e is InvalidDataException)
            {
                Close("The other game sent something this one does not understand.");
            }
        }

        private void Read(byte[] message)
        {
            using var reader = new BinaryReader(new MemoryStream(message));
            switch ((MessageKind)reader.ReadByte())
            {
                case MessageKind.Hello:
                    Greet(Message.ReadHello(reader));
                    break;
                case MessageKind.Aim:
                    remoteAim = Message.ReadAim(reader);
                    break;
                case MessageKind.Decision:
                    (Decision decision, int number) = Message.ReadDecision(reader);
                    Take(decision, number);
                    break;
                default:
                    throw new InvalidDataException("Unknown message");
            }
        }

        private void Greet(int version)
        {
            if (version != Message.Version)
            {
                Close("The two games have different versions. Both need the same one.");
                return;
            }

            game.RemotePlayer = isHost ? 1 : 0;
            game.IsGuest = !isHost;
            SetState(OnlineState.Playing, null);
            if (isHost) game.StartMatch(hostSettings);
        }

        // --- Decisions ---

        private void OnDecided(Decision decision)
        {
            if (State != OnlineState.Playing) return;
            if (decision.Kind == DecisionKind.StartMatch) match++;
            hasStarted = true;
            remoteAim = null;
            link.Send(Message.Decision(decision, match));
        }

        private void Take(Decision decision, int number)
        {
            if (decision.Kind == DecisionKind.StartMatch)
            {
                match = number;
                waiting.Clear();
                decision.Settings.ComputerPlaysPlayer2 = ComputerPlaysForGuest;
            }
            if (number == match) waiting.Enqueue(decision); // otherwise it was on the way while a new match began
        }

        // This computer may still be showing the last shot.
        private void CarryOutDecisions()
        {
            while (waiting.Count > 0 && game.CanReceive(waiting.Peek()))
            {
                Decision decision = waiting.Dequeue();
                hasStarted = true;
                remoteAim = null;
                game.Receive(decision);
                if (decision.Kind == DecisionKind.FinishShot) Report(game.LastCorrection);
                if (State != OnlineState.Playing) return;
            }
        }

        private static void Report(float correction)
        {
            if (correction > NoticeableCorrection) Debug.LogWarning($"The two tables were {correction * 1000f:F1} mm apart after this shot. Corrected.");
        }

        private void OnStateChanged()
        {
            if (State == OnlineState.Playing && hasStarted && game.Stage == TurnStage.Menu) Close(null); // the player left
        }

        // --- Watching each other aim ---

        private void SendAim()
        {
            bool isActing = (game.Stage == TurnStage.Aiming || game.Stage == TurnStage.PlacingCueBall) && !game.IsRemoteTurn;
            float since = Time.unscaledTime - lastAimTime;
            if (!isActing || since < 1f / AimsPerSecond) return;

            AimState aim = game.Aim;
            if (since < RepeatAimSeconds && aim.Equals(sentAim)) return;
            sentAim = aim;
            lastAimTime = Time.unscaledTime;
            link.Send(Message.Aim(aim));
        }

        private void ShowRemoteAim()
        {
            if (!game.IsRemoteTurn || !remoteAim.HasValue)
            {
                shownAim = game.Aim;
                return;
            }
            shownAim = shownAim.Towards(remoteAim.Value, 1f - Mathf.Exp(-AimFollowRate * Time.unscaledDeltaTime));
            game.Mirror(shownAim);
        }
    }
}
