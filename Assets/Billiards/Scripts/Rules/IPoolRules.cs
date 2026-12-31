using Billiards.Core;

namespace Billiards.Rules
{
    /// <summary>
    /// The referee for one rack. It judges ShotReports and knows nothing about physics or UI.
    /// The match score (race to N) lives in the game loop.
    /// </summary>
    public interface IPoolRules
    {
        MatchSnapshot Snapshot { get; }

        /// <summary>May the current player hit this ball first right now?</summary>
        bool IsLegalFirstContact(int ballId);

        /// <summary>Judges one finished shot and moves on to the next turn. Throws if the rack is over or a choice is pending.</summary>
        TurnResult Resolve(ShotReport report);

        /// <summary>Answers Snapshot.Choices. Returns true when the balls must be racked again.</summary>
        bool Choose(TurnChoice choice);

        /// <summary>Independent copy, so the computer can try shots against the real referee.</summary>
        IPoolRules Clone();
    }
}
