using Billiards.Game;

namespace Billiards.Presentation
{
    /// <summary>What a key does, in the words of the settings screen.</summary>
    public static class KeyNames
    {
        public static string Of(GameAction action)
        {
            switch (action)
            {
                case GameAction.SwitchView: return "Switch view";
                case GameAction.Peek: return "Look from above (hold)";
                case GameAction.FineAim: return "Fine aim (hold)";
                case GameAction.AimLines: return "Aim lines on or off";
                case GameAction.Follow: return "Spin: follow";
                case GameAction.Draw: return "Spin: draw";
                case GameAction.SpinLeft: return "Spin: left";
                case GameAction.SpinRight: return "Spin: right";
                case GameAction.NoSpin: return "No spin";
                case GameAction.NextBridge: return "Next bridge hand";
                case GameAction.RaiseCue: return "Raise the cue";
                case GameAction.LowerCue: return "Lower the cue";
                case GameAction.MoveCueBall: return "Move the cue ball";
                case GameAction.NextPocket: return "Call the next pocket";
                case GameAction.PreviousPocket: return "Call the previous pocket";
                case GameAction.Safety: return "Call a safety";
                case GameAction.PushOut: return "Call a push-out";
                case GameAction.Perk1: return "Trick points: long lines";
                case GameAction.Perk2: return "Trick points: trick spotter";
                case GameAction.Perk3: return "Trick points: steady hand";
                case GameAction.Mute: return "Sound on or off";
                default: return action.ToString();
            }
        }
    }
}
