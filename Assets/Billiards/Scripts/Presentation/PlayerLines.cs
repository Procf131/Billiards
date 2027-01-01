using Billiards.Game;

namespace Billiards.Presentation
{
    /// <summary>Who the two players are, seen from this computer.</summary>
    public enum Seats
    {
        /// <summary>Two people taking turns here.</summary>
        Shared,
        VersusComputer,

        /// <summary>Online, and the person here is player 1 or player 2.</summary>
        OnlineFirst,
        OnlineSecond
    }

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
            GetsPoints = "You get",
            WinsRack = "You win the rack",
            WinsFrame = "You win the frame",
            WinsMatch = "You win the match",
            LeadsTonight = "You lead tonight"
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
            GetsPoints = "Computer gets",
            WinsRack = "Computer wins the rack",
            WinsFrame = "Computer wins the frame",
            WinsMatch = "Computer wins the match",
            LeadsTonight = "Computer leads tonight"
        };

        private static readonly PlayerLines Friend = Named("Your friend");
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
        public string GetsPoints { get; private set; }
        public string WinsRack { get; private set; }
        public string WinsFrame { get; private set; }
        public string WinsMatch { get; private set; }
        public string LeadsTonight { get; private set; }

        public static PlayerLines Of(int player, Seats seats)
        {
            switch (seats)
            {
                case Seats.VersusComputer: return player == 0 ? You : Computer;
                case Seats.OnlineFirst: return player == 0 ? You : Friend;
                case Seats.OnlineSecond: return player == 0 ? Friend : You;
                default: return player == 0 ? PlayerOne : PlayerTwo;
            }
        }

        public static Seats SeatsOf(GameController game)
        {
            if (game.RemotePlayer >= 0) return game.RemotePlayer == 0 ? Seats.OnlineSecond : Seats.OnlineFirst;
            return game.Settings.ComputerPlaysPlayer2 ? Seats.VersusComputer : Seats.Shared;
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
                GetsPoints = name + " gets",
                WinsRack = name + " wins the rack",
                WinsFrame = name + " wins the frame",
                WinsMatch = name + " wins the match",
                LeadsTonight = name + " leads tonight"
            };
        }
    }
}
