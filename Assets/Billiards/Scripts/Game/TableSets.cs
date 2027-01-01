using Billiards.Core;
using UnityEngine;

namespace Billiards.Game
{
    /// <summary>
    /// Shows the table, room, lamp and reflections that belong to the game being played, and hides the others.
    /// The cloth also lights the balls from below, so that colour changes with the table.
    /// </summary>
    public sealed class TableSets : MonoBehaviour
    {
        [SerializeField] private GameObject pool;
        [SerializeField] private GameObject bigPool;
        [SerializeField] private GameObject snooker;

        [Header("Light thrown back by the cloth")]
        [SerializeField] private Color poolBounce = new Color(0.42f, 0.60f, 0.58f);
        [SerializeField] private Color snookerBounce = new Color(0.40f, 0.60f, 0.44f);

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
            pool.SetActive(Table.Spec == TableSpec.Pool);
            bigPool.SetActive(Table.Spec == TableSpec.BigPool);
            snooker.SetActive(isSnooker);
            RenderSettings.ambientGroundColor = isSnooker ? snookerBounce : poolBounce;
        }
    }
}
