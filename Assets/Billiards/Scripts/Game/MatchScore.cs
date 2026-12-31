namespace Billiards.Game
{
    /// <summary>Racks won in a race to N, and whose turn it is to break.</summary>
    internal sealed class MatchScore
    {
        private readonly int[] racksWon = new int[2];
        private readonly int raceTo;

        public MatchScore(int raceTo, int firstBreaker)
        {
            this.raceTo = raceTo;
            BreakingPlayer = firstBreaker;
        }

        public int BreakingPlayer { get; private set; }
        public bool IsDecided => racksWon[0] >= raceTo || racksWon[1] >= raceTo;

        public int RacksWon(int player)
        {
            return racksWon[player];
        }

        public void AddRack(int winner)
        {
            racksWon[winner]++;
        }

        public void AlternateBreak()
        {
            BreakingPlayer = 1 - BreakingPlayer;
        }
    }
}
