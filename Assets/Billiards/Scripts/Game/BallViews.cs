using Billiards.Core;
using Billiards.Simulation;
using UnityEngine;

namespace Billiards.Game
{
    /// <summary>Spawns and updates the ball views. Balls that are not in play stay hidden.</summary>
    public sealed class BallViews : MonoBehaviour
    {
        [SerializeField] private BallView ballPrefab;
        [Tooltip("Pool: 16 materials, index = ball number, 0 = cue ball.")]
        [SerializeField] private Material[] materials;
        [Tooltip("Snooker: 22 materials, index as in SnookerSet, 0 = cue ball.")]
        [SerializeField] private Material[] snookerMaterials = new Material[0];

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
            }
        }

        /// <summary>Gives the balls the colours and the size of this game.</summary>
        public void DressFor(GameMode mode)
        {
            Material[] set = mode == GameMode.Snooker ? snookerMaterials : materials;
            float scale = Table.Spec.BallRadius / TableSpec.Pool.BallRadius; // the model is a pool ball
            for (int id = 0; id < views.Length; id++)
            {
                if (id < set.Length) views[id].SetMaterial(set[id]);
                views[id].transform.localScale = Vector3.one * scale;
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

        public void FlyOff(int ballId)
        {
            views[ballId].FlyOff();
        }

        public void Tick(TableSimulation simulation, float deltaTime)
        {
            for (int id = 0; id < views.Length; id++) views[id].Tick(simulation.GetBall(id), deltaTime);
        }
    }
}
