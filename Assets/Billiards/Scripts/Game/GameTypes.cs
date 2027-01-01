namespace Billiards.Game
{
    public enum TurnStage
    {
        Menu,

        /// <summary>The rules offer the current player a choice, for example after a push-out.</summary>
        Choosing,

        /// <summary>Ball in hand.</summary>
        PlacingCueBall,
        Aiming,

        /// <summary>From the moment a shot is released until every ball has stopped.</summary>
        Simulating,
        RackOver,
        MatchOver
    }

    /// <summary>The view the player picked. Some stages use top-down regardless.</summary>
    public enum CameraView
    {
        TopDown,
        Sights
    }

    /// <summary>Why a shot was not played.</summary>
    public enum ShotRefusal
    {
        /// <summary>The player has to call a pocket (or a safety) first.</summary>
        PocketNotCalled
    }

    /// <summary>What the camera is doing right now.</summary>
    public enum CameraMode
    {
        TopDown,

        /// <summary>Behind the cue ball, looking down the cue.</summary>
        Sights,

        /// <summary>Raised and still, showing the whole table while the balls run.</summary>
        Watch,

        /// <summary>Low over the table, behind the main menu.</summary>
        Menu,

        /// <summary>Through the eyes of a player who walks around the table.</summary>
        Walk
    }
}
