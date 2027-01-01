using System;
using System.Collections.Generic;
using Billiards.Core;
using Billiards.Game;
using Billiards.Progress;

namespace Billiards.Presentation
{
    /// <summary>One line of the guide. At most one of Keys, Bridge and Kind is drawn in front of it.</summary>
    public sealed class GuideEntry
    {
        public string Name;
        public string Text;
        public GameAction[] Keys = Array.Empty<GameAction>();

        /// <summary>A key that cannot be changed, for example LMB.</summary>
        public string FixedKey;
        public Bridge? Bridge;
        public BallKind? Kind;
    }

    /// <summary>
    /// A page of the guide. Written for somebody who has never held a cue: what it is, and when to use it.
    /// IsNeeded decides whether it belongs to a match with these rules.
    /// </summary>
    public sealed class GuideTopic
    {
        public string Id;
        public string Title;
        public string Intro;
        public GuideEntry[] Entries;
        public Func<MatchSettings, bool> IsNeeded;

        public static readonly GuideTopic[] All =
        {
            new GuideTopic
            {
                Id = "EightBall", Title = "8-ball", IsNeeded = match => match.Mode == GameMode.EightBall,
                Intro = "One player gets the full colours (1-7), the other the stripes (9-15). Clear yours, then sink the black eight.",
                Entries = new[]
                {
                    Text("Who gets what", "Nobody, until the first ball drops after the break. That ball decides it."),
                    Text("Call your pocket", "Before the shot, say where your ball will go. The ring shows the pocket. Any of your balls may drop there, also off another ball.", GameAction.PreviousPocket, GameAction.NextPocket),
                    Text("Call the ball too", "If you want it exact: only this ball counts then. From above you can also right-click ball and pocket.", GameAction.CallBall),
                    Text("Foul", "Hitting the wrong ball first, no ball at all, or sinking the white. Your opponent may put the white anywhere."),
                    Text("The eight", "Too early or together with the white, and you lose the rack."),
                    Text("Safety", "You have no good shot? Say \"safety\" and just hide the white where your opponent has no good shot either. You still have to hit one of your balls. Then it is their turn, even if something drops.", GameAction.Safety)
                }
            },
            new GuideTopic
            {
                Id = "Sandbox", Title = "Sandbox", IsNeeded = match => match.Mode == GameMode.Sandbox,
                Intro = "Your own table without rules. Put the balls wherever you like and try things out.",
                Entries = new[]
                {
                    Text("Move balls", "From above, drag any ball, also the white. A right-click takes it away. The balls at the top left put it back.", GameAction.SwitchView),
                    Text("Same shot again", "Everything goes back to where it was, with the same aim and spin. Change one thing and compare. Works while the balls run, too.", GameAction.Restart),
                    Text("Spin", "Top left you see what the last shot did: power, spin, cue angle, and how far the white ran.", GameAction.Follow, GameAction.Draw, GameAction.SpinLeft, GameAction.SpinRight),
                    Text("Trick shots", "Aim at a ball and press \"Show me a trick\". The cards show how it could go, with the spin and power you need.")
                }
            },
            new GuideTopic
            {
                Id = "NineBall", Title = "9-ball", IsNeeded = match => match.Mode == GameMode.NineBall,
                Intro = "Whoever sinks the nine wins. But the white always has to touch the lowest number first.",
                Entries = new[]
                {
                    Text("Any ball counts", "Hit the lowest one first, and whatever drops is good. Even the nine, off another ball."),
                    Text("Foul", "Wrong ball first, no cushion after the contact, or the white drops. Your opponent may put the white anywhere."),
                    Text("Three in a row", "Three fouls in three turns lose the rack."),
                    Text("Push-out", "Only right after the break: roll the white wherever you like. Your opponent decides who plays from there.", GameAction.PushOut)
                }
            },
            new GuideTopic
            {
                Id = "Snooker", Title = "Snooker", IsNeeded = match => match.Mode == GameMode.Snooker,
                Intro = "Red, colour, red, colour. A red is 1 point and stays down. Colours come back until all reds are gone.",
                Entries = new[]
                {
                    Text("Points", "Yellow 2, green 3, brown 4, blue 5, pink 6, black 7."),
                    Text("The end", "Without reds, the colours go down for good, from yellow to black."),
                    Text("Foul", "Your opponent gets at least 4 points, and may make you play again."),
                    Text("The D", "After the white dropped, it starts from the half circle.")
                }
            },
            new GuideTopic
            {
                Id = "Shooting", Title = "Shooting", IsNeeded = match => true,
                Intro = "Aim with the mouse. Hold the left button, pull back, let go.",
                Entries = new[]
                {
                    new GuideEntry { Name = "Power", Text = "The further you pull, the harder. The right button cancels.", FixedKey = "LMB" },
                    Text("View", "From above you see everything, down the cue you aim more precisely. Only your own screen changes, also online.", GameAction.SwitchView),
                    Text("Look around", "Hold it to look at the table without moving your aim.", GameAction.Look),
                    Text("Fine aim", "Hold it for small corrections.", GameAction.FineAim),
                    Text("Move the white", "As long as you have ball in hand, also before the break.", GameAction.MoveCueBall)
                }
            },
            new GuideTopic
            {
                Id = "Spin", Title = "Spin and jumps", IsNeeded = match => true,
                Intro = "Where the tip hits the white decides what it does after the contact. Click the ball in the corner, or use the keys.",
                Entries = new[]
                {
                    Text("Topspin (follow)", "Hit above the middle: the white rolls on after the other ball.", GameAction.Follow),
                    Text("Backspin (draw)", "Hit below the middle: the white comes back. Needs some power.", GameAction.Draw),
                    Text("Sidespin", "Changes the angle at which the white leaves a cushion.", GameAction.SpinLeft, GameAction.SpinRight),
                    Text("Jump shot", "To get over a ball: raise the cue to about 40 degrees, hit the middle, pull all the way.", GameAction.RaiseCue, GameAction.LowerCue),
                    Text("Curve shot", "To get around a ball: raise the cue about 30 degrees and add side spin. The white bends to that side.", GameAction.RaiseCue, GameAction.LowerCue)
                }
            },
            new GuideTopic
            {
                Id = "Walking", Title = "Walk around", IsNeeded = match => match.Views != ViewRule.TopDownOnly,
                Intro = "Leave the cue and look at the table from every side, as you would in a real pool room.",
                Entries = new[]
                {
                    Text("Walk", "One key to leave the cue, the same key to go down to it again, from where you stand and look. While the balls roll it waits until they rest.", GameAction.Walk),
                    Text("Move", "Mouse to look, these keys to walk. The settings have your height.", GameAction.Follow, GameAction.SpinLeft, GameAction.Draw, GameAction.SpinRight),
                    Text("Bend down", "You lean forward over the table, to look along the cloth. Or turn the mouse wheel.", GameAction.LowerCue, GameAction.RaiseCue),
                    Text("White in your hand", "After a foul, before the break and always in the sandbox. Walk, look at a spot and click to put it down. You stay standing and can take it again with the first key until you shoot. The second key shows the table from above instead.", GameAction.MoveCueBall, GameAction.SwitchView),
                    Text("Aim from there", "Look at the spot you want to hit and click: the cue points at it, and you are back behind the white."),
                    Text("After a shot", "An extra decides: the view goes straight to the next shot, or you stand where you played from and walk there.")
                }
            },
            new GuideTopic
            {
                Id = "Bridges", Title = "Bridge hands", IsNeeded = match => match.RealisticCue,
                Intro = "The bridge is your front hand, which guides the cue. 100% is the best hand for it. The game picks the one that suits your spin.",
                Entries = new[]
                {
                    Hand(Bridge.Open, "Open"),
                    Hand(Bridge.HighOpen, "High"),
                    Hand(Bridge.Closed, "Closed"),
                    Hand(Bridge.Rail, "Rail"),
                    Hand(Bridge.Rest, "Rest"),
                    Text("Change it", "For this shot. Hands that don't fit here are greyed out.", GameAction.NextBridge),
                    Text("Red zone", "Hit the white there and the tip slips: the shot goes weak and wide. Every hand has its own zone."),
                    Text("Shaking", "A hand that lies flat is still. On the fingertips, at full stretch or with a steep cue it moves: wait for the right moment to let go.")
                }
            },
            new GuideTopic
            {
                Id = "TrickPoints", Title = "Trick points", IsNeeded = match => match.TrickPoints,
                Intro = "Every pot earns points, difficult ones earn more. Points buy help for your next shot. Three good shots in a row bring long lines for free, five a magnet pocket, seven a trick play.",
                Entries = Array.ConvertAll((Perk[])Enum.GetValues(typeof(Perk)), Help)
            },
            new GuideTopic
            {
                Id = "WildBalls", Title = "Wild balls", IsNeeded = match => match.WildBalls || match.Mode == GameMode.Sandbox,
                Intro = "Six balls of every rack glow and can do something special. Three kinds per rack, two of each, the same for both players. The rules stay the same.",
                Entries = Array.ConvertAll(WildText.Kinds, kind => new GuideEntry { Name = kind.ToString(), Text = WildText.ExplanationOf(kind), Kind = kind })
            },
            new GuideTopic
            {
                Id = "MoveBalls", Title = "Move balls", IsNeeded = match => match.MoveBalls || match.Mode == GameMode.Sandbox,
                Intro = "Before your shot you can put any ball somewhere else.",
                Entries = new[]
                {
                    Text("While walking", "Look at a ball and take it. Look at a free spot and press again to put it down. Without a ball in sight you take the white.", GameAction.MoveCueBall),
                    Text("From above", "Drag a ball with the left mouse button."),
                    Text("Records", "Matches with this extra don't count for them.")
                }
            }
        };

        private static GuideEntry Text(string name, string text, params GameAction[] keys)
        {
            return new GuideEntry { Name = name, Text = text, Keys = keys };
        }

        private static GuideEntry Hand(Bridge bridge, string name)
        {
            return new GuideEntry { Name = name, Text = BridgeTraits.Describe(bridge), Bridge = bridge };
        }

        private static GuideEntry Help(Perk perk)
        {
            string only = perk == Perk.SteadyHand ? ", realistic cueing only" : "";
            string name = $"{TrickText.NameOf(perk)} ({PerkBank.PriceOf(perk)} points{only})";
            return Text(name, TrickText.ExplanationOf(perk), PerkKeys.ActionOf(perk));
        }
    }
}
