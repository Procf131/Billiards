using Billiards.Game;
using Billiards.Progress;

namespace Billiards.Presentation
{
    /// <summary>What a key does, in the words of the settings screen.</summary>
    public static class KeyNames
    {
        public static string Of(GameAction action)
        {
            if (PerkKeys.TryGetPerk(action, out Perk perk)) return "Help: " + TrickText.NameOf(perk).ToLowerInvariant();

            switch (action)
            {
                case GameAction.SwitchView: return "Switch view";
                case GameAction.Peek: return "Look from above (hold)";
                case GameAction.Look: return "Look around (hold)";
                case GameAction.Walk: return "Walk around the table";
                case GameAction.FineAim: return "Fine aim (hold)";
                case GameAction.AimLines: return "Aim lines on or off";
                case GameAction.Follow: return "Topspin (follow)";
                case GameAction.Draw: return "Backspin (draw)";
                case GameAction.SpinLeft: return "Sidespin left";
                case GameAction.SpinRight: return "Sidespin right";
                case GameAction.NoSpin: return "No spin";
                case GameAction.NextBridge: return "Next bridge hand";
                case GameAction.RaiseCue: return "Raise the cue";
                case GameAction.LowerCue: return "Lower the cue";
                case GameAction.MoveCueBall: return "Move the cue ball";
                case GameAction.NextPocket: return "Call the next pocket";
                case GameAction.PreviousPocket: return "Call the previous pocket";
                case GameAction.CallBall: return "Call the next ball";
                case GameAction.Safety: return "Call a safety";
                case GameAction.PushOut: return "Call a push-out";
                case GameAction.Mute: return "Sound on or off";
                case GameAction.Restart: return "Challenge or sandbox shot again";
                case GameAction.Guide: return "How to play";
                default: return action.ToString();
            }
        }
    }
}
