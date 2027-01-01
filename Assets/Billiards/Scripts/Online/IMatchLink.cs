using System;

namespace Billiards.Online
{
    public enum LinkState
    {
        /// <summary>Nobody at the other end yet.</summary>
        Waiting,
        Open,
        Closed
    }

    /// <summary>
    /// A connection to one other game. Messages arrive complete and in order, or the link closes. OnlineMatch only
    /// knows this, so another way to connect is one new class. Dispose closes it, but what was sent before still gets
    /// on its way.
    /// </summary>
    public interface IMatchLink : IDisposable
    {
        LinkState State { get; }

        /// <summary>Why the link closed, for the player. Null while it works.</summary>
        string Problem { get; }

        /// <summary>What the friend has to type to get here. Null for a guest, and until it is known.</summary>
        string Invitation { get; }

        /// <summary>Call once per frame.</summary>
        void Tick();

        /// <summary>Messages wait until somebody is there.</summary>
        void Send(byte[] message);
        bool TryReceive(out byte[] message);
    }
}
