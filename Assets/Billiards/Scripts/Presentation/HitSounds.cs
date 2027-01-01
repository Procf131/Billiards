using System;
using UnityEngine;

namespace Billiards.Presentation
{
    /// <summary>One way the cue and the cushions can sound. The players pick one in the settings.</summary>
    [Serializable]
    public sealed class HitSounds
    {
        [SerializeField] private LayeredSound cueStrike;
        [SerializeField] private LayeredSound cushion;

        public LayeredSound CueStrike => cueStrike;
        public LayeredSound Cushion => cushion;
    }
}
