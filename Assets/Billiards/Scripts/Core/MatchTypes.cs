using System.Collections.Generic;
using UnityEngine;

namespace Billiards.Core
{
    public enum GameMode
    {
        EightBall,
        NineBall,
        Snooker,

        /// <summary>One player, a fixed layout and a goal. The level is MatchSettings.Level.</summary>
        Challenge,

        /// <summary>One player, no rules: balls can be put anywhere, and every shot can be repeated.</summary>
        Sandbox
    }

    /// <summary>8-ball: for which shots the player has to name the pocket.</summary>
    public enum CallRule
    {
        /// <summary>Bar rules: anything that drops legally counts.</summary>
        Off,

        /// <summary>Only the eight ball needs a called pocket.</summary>
        EightOnly,
        EveryShot
    }

    /// <summary>How much help the aim lines give. A rule of the match, so both players always have the same.</summary>
    public enum AimAid
    {
        Off,

        /// <summary>To the first contact and a short way on.</summary>
        Short,

        /// <summary>Complete paths of both balls. Much easier.</summary>
        Long,

        /// <summary>No lines, only marks where the balls meet the cushions.</summary>
        Cushions
    }

    /// <summary>From where the players may shoot. Looking around and placing the cue ball is always possible.</summary>
    public enum ViewRule
    {
        /// <summary>Each player switches as they like.</summary>
        Both,
        TopDownOnly,

        /// <summary>Only down the cue, as at a real table.</summary>
        SightsOnly
    }

    /// <summary>Ready-made mixes of the rules about views, aim lines and cueing. They work with every game.</summary>
    public enum PlayStyle
    {
        /// <summary>Both views, short lines, relaxed cueing.</summary>
        Classic,

        /// <summary>Everything from above, like a browser pool game.</summary>
        TopDown,

        /// <summary>Long lines show the complete paths. For beginners and trick shots.</summary>
        Guided,

        /// <summary>Down the cue, with bridge hands, real spin and no lines.</summary>
        Realistic,

        /// <summary>The players set every rule themselves.</summary>
        Custom
    }

    /// <summary>How fast the balls run on screen. The physics and the result of a shot stay the same.</summary>
    public enum GameSpeed
    {
        Normal,
        Fast,

        /// <summary>For impatient opponents: hardly any waiting between shots.</summary>
        Blitz
    }

    /// <summary>What the players picked in the main menu.</summary>
    public struct MatchSettings
    {
        public GameMode Mode;
        public bool ComputerPlaysPlayer2;

        public CallRule Calls;
        public ViewRule Views;
        public AimAid AimAid;

        /// <summary>
        /// On: the bridge hand limits spin, power and steadiness, spin throws balls off line and hitting too far
        /// off centre miscues. Off: every shot is steady and goes exactly where it is aimed.
        /// </summary>
        public bool RealisticCue;

        /// <summary>Players earn points for difficult shots and can spend them on help with the next one.</summary>
        public bool TrickPoints;

        /// <summary>Six balls of every rack can do something special (BallKind). Not in challenges.</summary>
        public bool WildBalls;

        /// <summary>Before their own shot, players may put any ball somewhere else. Pure fun, so it doesn't count for the records.</summary>
        public bool MoveBalls;

        /// <summary>After a shot the players stand up and walk to the next one, instead of finding themselves behind the white.</summary>
        public bool WalkToShots;

        public GameSpeed Speed;

        /// <summary>Pool only: 9 feet instead of 7. Challenges have their own table.</summary>
        public bool BigTable;

        /// <summary>Challenge mode only: which level, counted from 0.</summary>
        public int Level;

        /// <summary>Racks (frames in snooker) needed to win the match.</summary>
        public int RaceTo;

        /// <summary>The players mixed their own rules, and may change them while they play.</summary>
        public bool IsCustom;

        public static MatchSettings Default => new MatchSettings
        {
            Mode = GameMode.EightBall,
            ComputerPlaysPlayer2 = false,
            Calls = CallRule.EveryShot,
            Views = ViewRule.Both,
            AimAid = AimAid.Short,
            RealisticCue = false,
            TrickPoints = false,
            RaceTo = 1
        };

        /// <summary>Sets views, lines and cueing to what the style stands for. Custom changes nothing.</summary>
        public void Apply(PlayStyle style)
        {
            switch (style)
            {
                case PlayStyle.Classic: SetStyle(ViewRule.Both, AimAid.Short, false); break;
                case PlayStyle.TopDown: SetStyle(ViewRule.TopDownOnly, AimAid.Short, false); break;
                case PlayStyle.Guided: SetStyle(ViewRule.Both, AimAid.Long, false); break;
                case PlayStyle.Realistic: SetStyle(ViewRule.SightsOnly, AimAid.Off, true); break;
            }
        }

        private void SetStyle(ViewRule views, AimAid aimAid, bool realisticCue)
        {
            Views = views;
            AimAid = aimAid;
            RealisticCue = realisticCue;
        }
    }

    public enum MatchPhase
    {
        Break,
        OpenTable,
        GroupsAssigned,

        /// <summary>9-ball after the break: always shoot the lowest ball first.</summary>
        Rotation,

        /// <summary>Snooker while reds are left: red, colour, red, colour.</summary>
        Reds,

        /// <summary>Snooker without reds: the colours in order of value.</summary>
        Colours,

        /// <summary>Solving a challenge level.</summary>
        Challenge,
        RackOver
    }

    public enum BallInHand
    {
        None,
        BehindHeadString,
        Anywhere,

        /// <summary>Snooker: inside the half circle on the baulk line.</summary>
        InTheD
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
        PlayedBehindHeadString,

        /// <summary>Snooker: a ball dropped that was not on.</summary>
        WrongBallPotted,

        /// <summary>Snooker: a free ball shot that scored nothing left the opponent hidden behind the free ball.</summary>
        SnookeredByFreeBall,

        /// <summary>The cue touched the cue ball twice in one stroke.</summary>
        DoubleHit,

        /// <summary>A ball left the table.</summary>
        BallOffTable,

        /// <summary>Snooker: the cue ball flew over a ball before it hit one.</summary>
        JumpShot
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
        ThreeFouls,

        /// <summary>Snooker: more points when the last ball was gone. The winner need not be the shooter.</summary>
        MorePoints,

        /// <summary>Challenge: every target ball is down within the allowed shots.</summary>
        ChallengeSolved,
        ChallengeFailed
    }

    /// <summary>Options the rules sometimes give the current player before the next shot.</summary>
    public enum TurnChoice
    {
        /// <summary>Play the table as it lies.</summary>
        PlayOn,

        /// <summary>After a push-out: make the opponent shoot instead.</summary>
        PassBack,
        RerackAndBreak,
        RerackOpponentBreaks,

        /// <summary>Snooker, after a foul: the offender has to play again from where the balls lie.</summary>
        OffenderPlaysAgain
    }

    /// <summary>Snooker: what the current player has to hit first.</summary>
    public enum BallOn
    {
        None,
        Red,

        /// <summary>Any colour; the one hit first counts as nominated.</summary>
        AnyColour,
        Yellow,
        Green,
        Brown,
        Blue,
        Pink,
        Black
    }

    /// <summary>What the shooter announced. Pocket indices follow TableGeometry.Pockets, -1 means not called.</summary>
    public struct ShotCall
    {
        /// <summary>-1 = any ball of the shooter's.</summary>
        public int BallId;
        public int PocketIndex;

        /// <summary>8-ball: the turn passes even if a ball drops.</summary>
        public bool Safety;

        /// <summary>9-ball, only right after the break: contact and cushion rules are suspended for this shot.</summary>
        public bool PushOut;

        public static ShotCall None => new ShotCall { BallId = -1, PocketIndex = -1 };
    }

    /// <summary>What was special about a shot. Several can apply.</summary>
    [System.Flags]
    public enum Trick
    {
        None = 0,
        LongPot = 1,
        ThinCut = 2,
        RailRunner = 4,
        Combination = 8,
        Carom = 16,
        Bank = 32,
        DoubleBank = 64,
        Kick = 128,
        Jump = 256,
        Swerve = 512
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

        /// <summary>
        /// Where every ball lay when the shot was over, by ball id. Null if nobody recorded it. Dropped balls keep
        /// any value. Snooker needs it to judge free balls.
        /// </summary>
        public Vector2[] RestPositions;

        /// <summary>Balls that flew off the table, in order. May contain the cue ball.</summary>
        public readonly List<int> OffTable = new List<int>();

        public bool DoubleHit;

        /// <summary>
        /// Recognised by ShotRecorder. Jump, kick and swerve describe the stroke, the others how a ball was potted.
        /// </summary>
        public Trick Tricks;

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

        /// <summary>8-ball: this shot only counts if the shooter names the pocket first.</summary>
        public bool MustCallPocket;

        /// <summary>9-ball: the current player may announce a push-out on this shot.</summary>
        public bool PushOutAvailable;

        /// <summary>9-ball: consecutive fouls; the third one loses the rack.</summary>
        public int Player0Fouls;
        public int Player1Fouls;

        /// <summary>-1 until the rack is over.</summary>
        public int Winner;
        public RackEnd End;

        /// <summary>Snooker: points in this frame.</summary>
        public int Player0Points;
        public int Player1Points;

        /// <summary>Snooker: points the current player has scored in this visit.</summary>
        public int BreakPoints;
        public BallOn BallOn;

        /// <summary>Snooker: after a foul that left the player snookered, any ball may stand in for the ball on.</summary>
        public bool FreeBall;

        /// <summary>
        /// Snooker: ball on that the cue ball rests against, or -1. It counts as hit, so the player may play away
        /// from it. Always -1 in pool.
        /// </summary>
        public int TouchingBall;

        /// <summary>Challenge: shots still allowed, and the stars earned once it is solved (1-3).</summary>
        public int ShotsLeft;
        public int Stars;

        /// <summary>Bit n is set when ball n is off the table for good, or not part of this game at all.</summary>
        public int PocketedMask;

        public bool HasChoices => Choices != null && Choices.Length > 0;

        public BallGroup GroupOf(int player)
        {
            return player == 0 ? Player0Group : Player1Group;
        }

        public int FoulsOf(int player)
        {
            return player == 0 ? Player0Fouls : Player1Fouls;
        }

        public int PointsOf(int player)
        {
            return player == 0 ? Player0Points : Player1Points;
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

        /// <summary>This was the opening shot of the rack.</summary>
        public bool WasBreak;

        /// <summary>True on the shot that decided who plays solids and stripes.</summary>
        public bool GroupsJustAssigned;

        /// <summary>True when this shot was an announced push-out.</summary>
        public bool WasPushOut;

        /// <summary>9-ball: legal break, but fewer than three balls dropped or crossed the head string.</summary>
        public bool WasWeakBreak;

        /// <summary>The shooter potted a ball of their own, but not the called ball in the called pocket.</summary>
        public bool MissedCall;

        /// <summary>Balls that go back on the table, in the order they have to be placed. Never null.</summary>
        public int[] Respots;

        /// <summary>Snooker: points for the shooter, and for the opponent after a foul.</summary>
        public int Points;
        public int PenaltyPoints;

        /// <summary>-1 unless this shot ended the rack.</summary>
        public int Winner;
        public RackEnd End;
    }
}
