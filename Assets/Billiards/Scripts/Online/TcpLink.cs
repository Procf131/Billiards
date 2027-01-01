using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;

namespace Billiards.Online
{
    /// <summary>
    /// A direct connection: one game listens, the other one knows its address. Works in the same network, over a
    /// virtual private network, or with an open port. One thread reads and one writes; the game only sees queues.
    /// </summary>
    public sealed class TcpLink : IMatchLink
    {
        public const int DefaultPort = 7787;

        private const int MaxMessageBytes = 64 * 1024;
        private const int ConnectMilliseconds = 8000;
        private const int KeepAliveMilliseconds = 2000;
        private const int FarewellMilliseconds = 250;

        // Longer than that without any sign of life means that the other computer is gone.
        private const int SilenceMilliseconds = 12000;

        private readonly ConcurrentQueue<byte[]> received = new ConcurrentQueue<byte[]>();
        private readonly BlockingCollection<byte[]> toSend = new BlockingCollection<byte[]>();
        private readonly TcpListener listener;
        private readonly object closing = new object();

        private TcpClient client;
        private volatile LinkState state = LinkState.Waiting;
        private volatile string problem;
        private volatile bool isLeaving;
        private Thread writer;

        private TcpLink(TcpListener listener)
        {
            this.listener = listener;
        }

        public LinkState State => isLeaving ? LinkState.Closed : state;
        public string Problem => problem;
        public string Invitation { get; private set; }

        /// <summary>Waits for one guest. Throws a SocketException if the port is taken.</summary>
        public static TcpLink Host(int port = DefaultPort)
        {
            var link = new TcpLink(new TcpListener(IPAddress.Any, port));
            link.listener.Start(1);
            link.Invitation = string.Join("  or  ", LocalAddress.Find());
            link.Run(link.Accept);
            return link;
        }

        /// <param name="address">A name or number, with ":port" behind it if it is not the usual one.</param>
        public static TcpLink Join(string address)
        {
            (string host, int port) = Split(address);
            var link = new TcpLink(null);
            link.Run(() => link.Connect(host, port));
            return link;
        }

        internal static (string host, int port) Split(string address)
        {
            address = address.Trim();
            int colon = address.LastIndexOf(':');
            bool hasPort = colon > 0 && int.TryParse(address.Substring(colon + 1), out int port) && port > 0 && port <= ushort.MaxValue;
            return hasPort ? (address.Substring(0, colon), int.Parse(address.Substring(colon + 1))) : (address, DefaultPort);
        }

        public void Tick()
        {
            // The threads do everything.
        }

        public void Send(byte[] message)
        {
            if (state == LinkState.Closed) return;
            try
            {
                toSend.Add(message);
            }
            catch (InvalidOperationException)
            {
                // It closed in this very moment.
            }
        }

        public bool TryReceive(out byte[] message)
        {
            return received.TryDequeue(out message);
        }

        public void Dispose()
        {
            // The writing thread sends what is left. It gets a moment for that, also when the program ends.
            isLeaving = true;
            if (state == LinkState.Open && writer != null)
            {
                toSend.CompleteAdding();
                writer.Join(FarewellMilliseconds);
            }
            Close(null);
        }

        // --- Threads ---

        private Thread Run(Action work)
        {
            var thread = new Thread(() =>
            {
                try
                {
                    work();
                }
                catch (Exception)
                {
                    // All of them: whatever goes wrong here ends the connection, but it must never end the game.
                    Close(state == LinkState.Open ? "The connection was lost." : "No connection: nobody is hosting at this address.");
                }
            }) { IsBackground = true, Name = "Billiards link" };
            thread.Start();
            return thread;
        }

        private void Accept()
        {
            TcpClient guest = listener.AcceptTcpClient();
            listener.Stop(); // a match has two players
            Open(guest);
        }

        private void Connect(string host, int port)
        {
            var candidate = new TcpClient();
            client = candidate; // so that closing stops the attempt
            if (!candidate.ConnectAsync(host, port).Wait(ConnectMilliseconds)) throw new SocketException((int)SocketError.TimedOut);
            Open(candidate);
        }

        private void Open(TcpClient connected)
        {
            lock (closing)
            {
                if (state == LinkState.Closed)
                {
                    connected.Dispose();
                    return;
                }
                client = connected;
                client.NoDelay = true;
                client.ReceiveTimeout = SilenceMilliseconds;
                client.SendTimeout = SilenceMilliseconds;
                state = LinkState.Open;
            }
            writer = Run(Write);
            Read();
        }

        // Every message has its length in front. An empty one only says "I am still here".
        private void Read()
        {
            using var reader = new BinaryReader(client.GetStream());
            while (state == LinkState.Open)
            {
                int length = reader.ReadInt32();
                if (length < 0 || length > MaxMessageBytes) throw new IOException("Not a billiards game");
                if (length == 0) continue;

                byte[] message = reader.ReadBytes(length);
                if (message.Length < length) throw new EndOfStreamException();
                received.Enqueue(message);
            }
        }

        private void Write()
        {
            var stream = new BinaryWriter(client.GetStream());
            while (state == LinkState.Open)
            {
                if (!toSend.TryTake(out byte[] message, KeepAliveMilliseconds)) message = Array.Empty<byte>();
                if (message.Length == 0 && toSend.IsCompleted) return; // leaving, and everything is sent
                stream.Write(message.Length);
                stream.Write(message);
                stream.Flush();
            }
        }

        private void Close(string reason)
        {
            lock (closing)
            {
                if (state == LinkState.Closed) return;
                problem = reason;
                state = LinkState.Closed;
                listener?.Stop();
                client?.Dispose();
                toSend.CompleteAdding();
            }
        }
    }
}
