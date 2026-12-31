namespace Billiards.Presentation
{
    /// <summary>
    /// Everything the HUD can say about one player. Whole sentences instead of a name glued to a verb,
    /// because "You have" and "Computer has" need different words. All of them are built once, so
    /// showing them never allocates.
    /// </summary>
    public sealed class PlayerLines
    {
        private static readonly PlayerLines You = new PlayerLines
        {
            Name = "You",
            PlacingCueBall = "You have ball in hand",
            Breaking = "Your break",
            Shooting = "Your turn",
            ShootingEight = "Your turn, on the eight ball",
            ShootingOnTwoFouls = "Your turn: a third foul loses the rack",
            Deciding = "You decide",
            PlaysSolids = "You play solids.",
            PlaysStripes = "You play stripes.",
            IsOnTwoFouls = "You are on two fouls.",
            PushedOut = "You pushed out",
            WinsRack = "You win the rack",
            WinsMatch = "You win the match"
        };

        private static readonly PlayerLines Computer = new PlayerLines
        {
            Name = "Computer",
            PlacingCueBall = "Computer has ball in hand",
            Breaking = "Computer is about to break",
            Shooting = "Computer is thinking",
            ShootingEight = "Computer is thinking, on the eight ball",
            ShootingOnTwoFouls = "Computer is thinking: a third foul loses the rack",
            Deciding = "Computer is deciding",
            PlaysSolids = "Computer plays solids.",
            PlaysStripes = "Computer plays stripes.",
            IsOnTwoFouls = "Computer is on two fouls.",
            PushedOut = "Computer pushed out",
            WinsRack = "Computer wins the rack",
            WinsMatch = "Computer wins the match"
        };

        private static readonly PlayerLines PlayerOne = Named("Player 1");
        private static readonly PlayerLines PlayerTwo = Named("Player 2");

        public string Name { get; private set; }
        public string PlacingCueBall { get; private set; }
        public string Breaking { get; private set; }
        public string Shooting { get; private set; }
        public string ShootingEight { get; private set; }
        public string ShootingOnTwoFouls { get; private set; }
        public string Deciding { get; private set; }
        public string PlaysSolids { get; private set; }
        public string PlaysStripes { get; private set; }
        public string IsOnTwoFouls { get; private set; }
        public string PushedOut { get; private set; }
        public string WinsRack { get; private set; }
        public string WinsMatch { get; private set; }

        public static PlayerLines Of(int player, bool versusComputer)
        {
            if (versusComputer) return player == 0 ? You : Computer;
            return player == 0 ? PlayerOne : PlayerTwo;
        }

        private static PlayerLines Named(string name)
        {
            return new PlayerLines
            {
                Name = name,
                PlacingCueBall = name + " has ball in hand",
                Breaking = name + " to break",
                Shooting = name + " to shoot",
                ShootingEight = name + " to shoot the eight ball",
                ShootingOnTwoFouls = name + " to shoot: a third foul loses the rack",
                Deciding = name + " decides",
                PlaysSolids = name + " plays solids.",
                PlaysStripes = name + " plays stripes.",
                IsOnTwoFouls = name + " is on two fouls.",
                PushedOut = name + " pushed out",
                WinsRack = name + " wins the rack",
                WinsMatch = name + " wins the match"
            };
        }
    }
}
