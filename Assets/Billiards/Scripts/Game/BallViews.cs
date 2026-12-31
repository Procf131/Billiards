using Billiards.Core;
using Billiards.Simulation;
using UnityEngine;

namespace Billiards.Game
{
    /// <summary>Spawns and updates the ball views. Balls that are not in play stay hidden.</summary>
    public sealed class BallViews : MonoBehaviour
    {
        [SerializeField] private BallView ballPrefab;
        [Tooltip("16 materials, index = ball number, 0 = cue ball.")]
        [SerializeField] private Material[] materials;

        private readonly BallView[] views = new BallView[BallSet.Count];

        public bool AnyDropping
        {
            get
            {
                foreach (BallView view in views)
                {
                    if (view.IsDropping) return true;
                }
                return false;
            }
        }

        private void Awake()
        {
            for (int id = 0; id < views.Length; id++)
            {
                views[id] = Instantiate(ballPrefab, transform);
                views[id].name = "Ball " + id;
                if (id < materials.Length) views[id].SetMaterial(materials[id]);
            }
        }

        public void RandomizeOrientations()
        {
            foreach (BallView view in views) view.RandomizeOrientation();
        }

        public void Drop(int ballId, Vector2 pocketCenter)
        {
            views[ballId].Drop(pocketCenter);
        }

        public void Tick(TableSimulation simulation, float deltaTime)
        {
            for (int id = 0; id < views.Length; id++) views[id].Tick(simulation.GetBall(id), deltaTime);
        }
    }
}
