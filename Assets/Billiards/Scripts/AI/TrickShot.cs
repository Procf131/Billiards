namespace Billiards.AI
{
    /// <summary>A spectacular shot on the current table.</summary>
    public struct TrickShot
    {
        /// <summary>Short name for the player, for example "Bank shot".</summary>
        public string Name;

        /// <summary>Everything needed to play it. The call names the ball and pocket it is all about.</summary>
        public ShotCandidate Shot;

        /// <summary>How far the aim may be off, to either side. An estimate until it has been simulated.</summary>
        public float ToleranceDegrees;

        /// <summary>How impressive it is; bigger is better.</summary>
        public float Style;
    }
}
