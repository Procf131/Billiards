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
    /// knows this, so another way to connect (for example a relay with join codes) is one new class.
    /// </summary>
    public interface IMatchLink : IDisposable
    {
        LinkState State { get; }

        /// <summary>Why the link closed, for the player. Null while it works.</summary>
        string Problem { get; }

        void Send(byte[] message);
        bool TryReceive(out byte[] message);
    }
}
