using Billiards.Core;
using UnityEngine;

namespace Billiards.Game
{
    /// <summary>Shows the table, lamp and reflections that belong to the game being played, and hides the others.</summary>
    public sealed class TableSets : MonoBehaviour
    {
        [SerializeField] private GameObject pool;
        [SerializeField] private GameObject snooker;

        private void Awake()
        {
            Table.Changed += ShowCurrent;
            ShowCurrent();
        }

        private void OnDestroy()
        {
            Table.Changed -= ShowCurrent;
        }

        private void ShowCurrent()
        {
            bool isSnooker = Table.Spec == TableSpec.Snooker;
            pool.SetActive(!isSnooker);
            snooker.SetActive(isSnooker);
        }
    }
}
