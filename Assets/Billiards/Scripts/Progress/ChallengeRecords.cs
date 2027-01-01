using System;
using System.Collections.Generic;
using UnityEngine;

namespace Billiards.Progress
{
    /// <summary>Best stars for every trick shot challenge. Plain data, the caller stores the JSON.</summary>
    [Serializable]
    public sealed class ChallengeRecords
    {
        /// <summary>Entry n belongs to level n. Levels that were never solved have 0 or are missing.</summary>
        public List<int> Stars = new List<int>();

        /// <summary>Never throws: missing or damaged text gives empty records.</summary>
        public static ChallengeRecords FromJson(string json)
        {
            ChallengeRecords records = null;
            try
            {
                records = JsonUtility.FromJson<ChallengeRecords>(json); // null for empty text
            }
            catch (ArgumentException)
            {
                // Damaged text. Starting over is better than not starting at all.
            }

            if (records == null) records = new ChallengeRecords();
            if (records.Stars == null) records.Stars = new List<int>();
            return records;
        }

        public string ToJson()
        {
            return JsonUtility.ToJson(this);
        }

        public int StarsOf(int level)
        {
            return level < Stars.Count ? Stars[level] : 0;
        }

        public bool IsSolved(int level)
        {
            return StarsOf(level) > 0;
        }

        /// <summary>The first level is always open, every other one as soon as the level before it is solved.</summary>
        public bool IsUnlocked(int level)
        {
            return level == 0 || IsSolved(level - 1);
        }

        public int TotalStars
        {
            get
            {
                int total = 0;
                foreach (int stars in Stars) total += stars;
                return total;
            }
        }

        /// <summary>Call after every attempt, with 0 stars if it failed. Returns true for a new personal best.</summary>
        public bool Add(int level, int stars)
        {
            if (stars <= StarsOf(level)) return false;
            while (Stars.Count <= level) Stars.Add(0);
            Stars[level] = stars;
            return true;
        }

        public void Reset()
        {
            Stars.Clear();
        }
    }
}
