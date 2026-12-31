using System.Collections.Generic;

namespace Billiards.Core
{
    public enum GameMode
    {
        EightBall,
        NineBall
    }

    /// <summary>What the players picked in the main menu.</summary>
    public struct MatchSettings
    {
        public GameMode Mode;
        public bool ComputerPlaysPlayer2;

        /// <summary>8-ball only: the shooter must call ball and pocket. Off = bar rules, anything legal counts.</summary>
        public bool CallShots;

        /// <summary>Racks needed to win the match.</summary>
        public int RaceTo;

        public static MatchSettings Default => new MatchSettings
        {
            Mode = GameMode.EightBall,
            ComputerPlaysPlayer2 = false,
            CallShots = true,
            RaceTo = 1
        };
    }

    public enum MatchPhase
    {
        Break,
        OpenTable,
        GroupsAssigned,

        /// <summary>9-ball after the break: always shoot the lowest ball first.</summary>
        Rotation,
        RackOver
    }

    public enum BallInHand
    {
        None,
        BehindHeadString,
        Anywhere
    }

    public enum Foul
    {
        None,
        Scratch,
        NoContact,
        WrongBallFirst,
        NoCushionAfterContact,
        IllegalBreak,

        /// <summary>With the cue ball in hand behind the head string, the first ball hit was also behind it.</summary>
        PlayedBehindHeadString
    }

    /// <summary>Why the rack ended. The first two are wins by the shooter, the rest are losses.</summary>
    public enum RackEnd
    {
        None,
        EightBallPotted,
        NineBallPotted,
        EightBallTooEarly,
        EightBallWrongPocket,
        FoulOnEightBall,
        ThreeFouls
    }

    /// <summary>Options the rules sometimes give the current player before the next shot.</summary>
    public enum TurnChoice
    {
        /// <summary>Play the table as it lies.</summary>
        PlayOn,

        /// <summary>After a push-out: make the opponent shoot instead.</summary>
        PassBack,
        RerackAndBreak,
        RerackOpponentBreaks
    }

    /// <summary>What the shooter announced. Pocket indices follow TableGeometry.Pockets.</summary>
    public struct ShotCall
    {
        public int BallId;
        public int PocketIndex;

        /// <summary>8-ball: the turn passes even if a ball drops.</summary>
        public bool Safety;

        /// <summary>9-ball, only right after the break: contact and cushion rules are suspended for this shot.</summary>
        public bool PushOut;

        public static ShotCall None => new ShotCall { BallId = -1, PocketIndex = -1 };
    }

    /// <summary>What physically happened in one shot, without any judgement about rules.</summary>
    public sealed class ShotReport
    {
        /// <summary>What the shooter announced before the shot.</summary>
        public ShotCall Call = ShotCall.None;

        /// <summary>First ball the cue ball touched, or -1.</summary>
        public int FirstContact = -1;

        /// <summary>True if any ball touched a cushion after the first ball contact.</summary>
        public bool CushionAfterContact;

        /// <summary>How many different object balls touched a cushion.</summary>
        public int ObjectBallsToCushion;

        /// <summary>How many different object balls crossed the head string from the foot side.</summary>
        public int ObjectBallsPastHeadString;

        /// <summary>The first contact was behind the head string and the cue ball had not crossed it before.</summary>
        public bool ContactBehindHeadString;

        /// <summary>Balls that dropped, in order. May contain the cue ball.</summary>
        public readonly List<int> Pocketed = new List<int>();

        /// <summary>Pocket index for each entry of Pocketed.</summary>
        public readonly List<int> PocketedIn = new List<int>();

        /// <summary>Pocket the ball fell into, or -1.</summary>
        public int PocketOf(int ballId)
        {
            int index = Pocketed.IndexOf(ballId);
            return index < 0 ? -1 : PocketedIn[index];
        }
    }

    /// <summary>Copy of the state of one rack for the game loop, the UI and the computer. Players are 0 and 1.</summary>
    public struct MatchSnapshot
    {
        public GameMode Mode;
        public MatchPhase Phase;
        public int CurrentPlayer;
        public BallGroup Player0Group;
        public BallGroup Player1Group;
        public BallInHand BallInHand;

        /// <summary>Options the current player must pick from before playing. Null or empty when there is nothing to pick.</summary>
        public TurnChoice[] Choices;

        /// <summary>9-ball: the current player may announce a push-out on this shot.</summary>
        public bool PushOutAvailable;

        /// <summary>9-ball: consecutive fouls; the third one loses the rack.</summary>
        public int Player0Fouls;
        public int Player1Fouls;

        /// <summary>-1 until the rack is over.</summary>
        public int Winner;
        public RackEnd End;

        /// <summary>Bit n is set when ball n is off the table for good. In 9-ball, balls 10-15 are always set.</summary>
        public ushort PocketedMask;

        public bool HasChoices => Choices != null && Choices.Length > 0;

        public BallGroup GroupOf(int player)
        {
            return player == 0 ? Player0Group : Player1Group;
        }

        public int FoulsOf(int player)
        {
            return player == 0 ? Player0Fouls : Player1Fouls;
        }

        public bool IsPocketed(int ballId)
        {
            return (PocketedMask & (1 << ballId)) != 0;
        }

        /// <summary>8-ball: balls of the player's group still on the table; 7 while groups are open.</summary>
        public int Remaining(int player)
        {
            BallGroup group = GroupOf(player);
            if (group == BallGroup.None) return 7;

            int remaining = 0;
            for (int id = 1; id < BallSet.Count; id++)
            {
                if (BallSet.GroupOf(id) == group && !IsPocketed(id)) remaining++;
            }
            return remaining;
        }

        /// <summary>8-ball: the player has cleared their group and must now pot the eight.</summary>
        public bool IsOnEight(int player)
        {
            return GroupOf(player) != BallGroup.None && Remaining(player) == 0;
        }

        /// <summary>Lowest object ball on the table (the 9-ball target), or -1.</summary>
        public int LowestBall()
        {
            for (int id = 1; id < BallSet.Count; id++)
            {
                if (!IsPocketed(id)) return id;
            }
            return -1;
        }
    }

    /// <summary>The referee's verdict on one shot.</summary>
    public struct TurnResult
    {
        public int Shooter;
        public Foul Foul;
        public bool TurnContinues;

        /// <summary>True on the shot that decided who plays solids and stripes.</summary>
        public bool GroupsJustAssigned;

        /// <summary>True when this shot was an announced push-out.</summary>
        public bool WasPushOut;

        /// <summary>9-ball: legal break, but fewer than three balls dropped or crossed the head string.</summary>
        public bool WasWeakBreak;

        /// <summary>The shooter potted a ball of their own, but not the called ball in the called pocket.</summary>
        public bool MissedCall;

        /// <summary>Money ball (8 or 9) that must go back on the foot spot, or -1.</summary>
        public int RespotBall;

        /// <summary>-1 unless this shot ended the rack.</summary>
        public int Winner;
        public RackEnd End;
    }
}
