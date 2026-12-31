using Billiards.AI;
using Billiards.Core;

namespace Billiards.Tests.AI
{
    /// <summary>Counts how planned shots turned out. The break is not counted.</summary>
    public sealed class Tally
    {
        public int Shots { get; private set; }
        public int Fouls { get; private set; }
        public int PotAttempts { get; private set; }
        public int Pots { get; private set; }
        public int Safeties { get; private set; }
        public int PushOuts { get; private set; }

        public void Add(ShotCandidate plan, TurnResult result)
        {
            Shots++;
            if (result.Foul != Foul.None) Fouls++;

            if (plan.Call.PushOut) PushOuts++;
            else if (plan.Call.Safety) Safeties++;
            else
            {
                PotAttempts++;
                if (result.TurnContinues || result.Winner == result.Shooter) Pots++;
            }
        }

        public override string ToString()
        {
            return $"{Shots} shots, {Fouls} fouls ({Percent(Fouls, Shots)}), " +
                $"{Pots} of {PotAttempts} pots made ({Percent(Pots, PotAttempts)}), " +
                $"{Safeties} safeties, {PushOuts} push-outs";
        }

        private static string Percent(int part, int whole)
        {
            return whole == 0 ? "-" : (100f * part / whole).ToString("0") + "%";
        }
    }
}
