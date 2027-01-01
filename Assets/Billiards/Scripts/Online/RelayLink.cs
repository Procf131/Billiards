using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Collections;
using Unity.Networking.Transport;
using Unity.Networking.Transport.Relay;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine;

namespace Billiards.Online
{
    /// <summary>
    /// A connection through Unity's servers. The host gets a short code, the guest types it, and it works from any
    /// network because both only talk to the server in the middle. Players sign in without a name or an account.
    /// The code comes from a session; this class is also the handler that session starts its network with.
    /// </summary>
    public sealed class RelayLink : IMatchLink, INetworkHandler
    {
        private const int Players = 2;
        private const int SilenceMilliseconds = 12000;
        private const int ConnectAttempts = 15; // one per second

        private readonly Queue<byte[]> received = new Queue<byte[]>();
        private readonly Queue<byte[]> toSend = new Queue<byte[]>();

        private NetworkDriver driver;
        private NetworkPipeline inOrder;
        private NetworkConnection other;
        private bool isHost;
        private ISession session;

        private RelayLink() { }

        /// <summary>Two copies of the game on one computer need different ones, or the server takes them for one player.</summary>
        public static string Profile { private get; set; }

        public LinkState State { get; private set; } = LinkState.Waiting;
        public string Problem { get; private set; }
        public string Invitation { get; private set; }

        public static RelayLink Host()
        {
            var link = new RelayLink();
            SessionOptions options = new SessionOptions { MaxPlayers = Players, IsPrivate = true }.WithRelayNetwork().WithNetworkHandler(link);
            link.Enter(async () => await MultiplayerService.Instance.CreateSessionAsync(options));
            return link;
        }

        /// <param name="code">As TryReadCode returns it.</param>
        public static RelayLink Join(string code)
        {
            var link = new RelayLink();
            JoinSessionOptions options = new JoinSessionOptions().WithNetworkHandler(link);
            link.Enter(async () => await MultiplayerService.Instance.JoinSessionByCodeAsync(code, options));
            return link;
        }

        /// <summary>Tells a code from an address, and forgives spaces and small letters.</summary>
        public static bool TryReadCode(string typed, out string code)
        {
            code = typed.Replace(" ", "").Replace("-", "").ToUpperInvariant();
            if (code.Length < 6 || code.Length > 8) return false;
            foreach (char letter in code)
            {
                if (!char.IsLetterOrDigit(letter)) return false;
            }
            return true;
        }

        public void Send(byte[] message)
        {
            if (State != LinkState.Closed) toSend.Enqueue(message);
        }

        public bool TryReceive(out byte[] message)
        {
            return received.TryDequeue(out message);
        }

        public void Dispose()
        {
            Close(null);
        }

        // --- The session: getting or using a code ---

        // Nobody waits for this one, so it has to deal with every problem itself.
        private async void Enter(Func<Task<ISession>> enter)
        {
            try
            {
                await SignIn();
                if (State == LinkState.Closed) return;
                session = await enter();
                Invitation = session.Code;
                if (State == LinkState.Closed) LeaveSession(); // the player gave up in the meantime
            }
            catch (Exception e)
            {
                if (State == LinkState.Closed) return;
                Debug.LogWarning($"No online match: {e.GetType().Name} {(e as SessionException)?.Error}: {e.Message}");
                Close(Explain(e));
            }
        }

        private static async Task SignIn()
        {
            if (UnityServices.State != ServicesInitializationState.Initialized)
            {
                var options = new InitializationOptions();
                if (!string.IsNullOrEmpty(Profile)) options.SetProfile(Profile);
                await UnityServices.InitializeAsync(options);
            }
            if (!AuthenticationService.Instance.IsSignedIn) await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }

        private async void LeaveSession()
        {
            ISession left = session;
            session = null;
            if (left == null) return;
            try
            {
                if (left.IsHost) await left.AsHost().DeleteAsync();
                else await left.LeaveAsync();
            }
            catch (Exception)
            {
                // The server forgets it by itself a little later.
            }
        }

        private static string Explain(Exception problem)
        {
            if (Application.internetReachability == NetworkReachability.NotReachable) return "No connection to the internet.";

            // A code with letters that never occur is refused before anybody is asked, and only the text says so.
            bool isWrongCode = problem is SessionException { Error: SessionError.SessionNotFound } || problem.Message.Contains("session code");
            if (isWrongCode) return "There is no match with this code. Check it, or ask your friend for a new one.";
            return "Unity's servers did not let you in. Try again in a moment, or play in the same network with the address.";
        }

        // --- The network: the session calls this when it knows the way ---

        Task INetworkHandler.StartAsync(NetworkConfiguration configuration)
        {
            if (State == LinkState.Closed) return Task.CompletedTask;

            RelayServerData relay = configuration.RelayServerData;
            var settings = new NetworkSettings(Allocator.Temp);
            settings.WithRelayParameters(ref relay);
            settings.WithNetworkConfigParameters(maxConnectAttempts: ConnectAttempts, disconnectTimeoutMS: SilenceMilliseconds);
            driver = NetworkDriver.Create(settings);
            inOrder = driver.CreatePipeline(typeof(ReliableSequencedPipelineStage));

            isHost = configuration.Role != NetworkRole.Client;
            if (driver.Bind(NetworkEndpoint.AnyIpv4) != 0) throw new InvalidOperationException("No free network port");
            if (isHost) driver.Listen();
            else other = driver.Connect(relay.Endpoint);
            return Task.CompletedTask;
        }

        Task INetworkHandler.StopAsync()
        {
            return Task.CompletedTask; // Close does it, and always comes first
        }

        public void Tick()
        {
            if (!driver.IsCreated) return;
            driver.ScheduleUpdate().Complete();

            if (isHost && !other.IsCreated)
            {
                other = driver.Accept();
                if (other.IsCreated) State = LinkState.Open;
            }
            if (driver.GetRelayConnectionStatus() == RelayConnectionStatus.AllocationInvalid) Close("Unity's server closed the match.");

            ReadEvents();
            SendWaiting();
        }

        private void ReadEvents()
        {
            while (State != LinkState.Closed && other.IsCreated)
            {
                switch (driver.PopEventForConnection(other, out DataStreamReader reader))
                {
                    case NetworkEvent.Type.Connect:
                        State = LinkState.Open;
                        break;
                    case NetworkEvent.Type.Data:
                        using (var bytes = new NativeArray<byte>(reader.Length, Allocator.Temp))
                        {
                            reader.ReadBytes(bytes);
                            received.Enqueue(bytes.ToArray());
                        }
                        break;
                    case NetworkEvent.Type.Disconnect:
                        other = default;
                        Close(State == LinkState.Open ? "The connection was lost." : "Your friend's game does not answer.");
                        return;
                    default:
                        return;
                }
            }
        }

        // What does not fit into the line yet stays for the next frame.
        private void SendWaiting()
        {
            while (State == LinkState.Open && toSend.Count > 0)
            {
                byte[] message = toSend.Peek();
                if (driver.BeginSend(inOrder, other, out DataStreamWriter writer, message.Length) != 0) return;
                using (var bytes = new NativeArray<byte>(message, Allocator.Temp)) writer.WriteBytes(bytes);
                if (driver.EndSend(writer) < 0) return;
                toSend.Dequeue();
            }
        }

        private void Close(string reason)
        {
            if (State == LinkState.Closed) return;
            if (driver.IsCreated) SendWaiting();
            Problem = reason;
            State = LinkState.Closed;
            if (driver.IsCreated)
            {
                driver.ScheduleUpdate().Complete(); // the last messages go out before the goodbye
                if (other.IsCreated) driver.Disconnect(other);
                driver.ScheduleUpdate().Complete();
                driver.Dispose();
            }
            LeaveSession();
        }
    }
}
