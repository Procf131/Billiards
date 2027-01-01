using Billiards.Core;
using UnityEngine;

namespace Billiards.Game
{
    /// <summary>
    /// Puts the bridge hand under the cue in the low view. The hand stays where it is while the cue slides back
    /// and forth on it, so its place follows from the line of the cue and the cue ball, not from the tip.
    /// </summary>
    public sealed class BridgeHandView : MonoBehaviour
    {
        // Distance from the cue ball to the hand, in metres; further back the cue would wobble in real life.
        private const float MaxDistance = 0.32f;
        private const float RailHeight = 0.048f;
        private const float HandLength = 0.06f; // needs this much cloth in front of the cushion
        private const float HideAboveHeight = 0.9f; // from above it would only cover the table

        [SerializeField] private GameController game;
        [SerializeField] private Transform cue;
        [Tooltip("One child per value of the Bridge enum, in the same order.")]
        [SerializeField] private GameObject[] poses;

        // Closest to the cue ball for each pose, in the order of Bridge. The fingertips stay a ball's width behind
        // it, and a pose that stands higher stays further back, so that it never hides the ball.
        private readonly float[] minDistances = { 0.165f, 0.2f, 0.2f, 0.24f, 0.165f };

        // Height of the cue's axis above the surface that each pose was modelled for, in the order of Bridge.
        private readonly float[] axisHeights = { 0.048f, 0.066f, 0.052f, 0.0125f, 0.056f };

        private Transform view;

        private void Awake()
        {
            view = Camera.main.transform;
        }

        private void LateUpdate()
        {
            bool isVisible = cue.gameObject.activeInHierarchy && view.position.y < HideAboveHeight
                && PlayerOptions.ShowHand && game.CueVisibility > 0.5f; // it goes when the cue fades
            if (isVisible && game.Stage == TurnStage.Aiming) Place();
            if (!isVisible || game.Stage == TurnStage.PlacingCueBall) Show(null);
        }

        private void Place()
        {
            Vector2 cueBall = game.GetBall(BallSet.Cue).Position;
            Vector2 backwards = -TableSpace.ToTable(cue.forward).normalized;
            float slope = -cue.forward.y / new Vector2(cue.forward.x, cue.forward.z).magnitude;
            float heightAtBall = cue.position.y - Vector2.Distance(cueBall, TableSpace.ToTable(cue.position)) * slope;

            Bridge bridge = game.Stance.Bridge;
            float distance = DistanceFor(bridge, heightAtBall, slope, 0f);
            if (bridge == Bridge.Rail || !FitsOnCloth(cueBall + backwards * distance))
            {
                bridge = Bridge.Rail;
                distance = Mathf.Clamp(
                    DistanceFor(bridge, heightAtBall, slope, RailHeight),
                    DistanceToWood(cueBall, backwards, 0.35f),
                    DistanceToWood(cueBall, backwards, 0.95f));
            }

            float axis = heightAtBall + distance * slope;
            transform.SetPositionAndRotation(
                TableSpace.ToWorld(cueBall + backwards * distance, axis - axisHeights[(int)bridge]),
                Quaternion.LookRotation(TableSpace.ToWorld(-backwards)));
            transform.localScale = new Vector3(PlayerOptions.LeftHanded ? -1f : 1f, 1f, 1f);
            Show(poses[(int)bridge]);
        }

        /// <summary>Where the cue has just the height that this pose holds it at.</summary>
        private float DistanceFor(Bridge bridge, float heightAtBall, float slope, float surface)
        {
            float wanted = surface + axisHeights[(int)bridge] - heightAtBall;
            return Mathf.Clamp(wanted / Mathf.Max(slope, 0.01f), minDistances[(int)bridge], MaxDistance);
        }

        private static bool FitsOnCloth(Vector2 point)
        {
            return Mathf.Abs(point.x) < Table.Spec.HalfLength - HandLength
                && Mathf.Abs(point.y) < Table.Spec.HalfWidth - HandLength;
        }

        /// <summary>Along the cue to a point on the wooden rail.</summary>
        /// <param name="across">0 = at the cushion, 1 = at the outer edge.</param>
        private static float DistanceToWood(Vector2 from, Vector2 direction, float across)
        {
            float beyondNose = Table.Spec.CushionDepth + Table.Spec.RailWidth * across;
            float x = DistanceOnAxis(from.x, direction.x, Table.Spec.HalfLength + beyondNose);
            float y = DistanceOnAxis(from.y, direction.y, Table.Spec.HalfWidth + beyondNose);
            return Mathf.Min(x, y);
        }

        private static float DistanceOnAxis(float from, float direction, float edge)
        {
            return Mathf.Abs(direction) < 0.001f ? float.PositiveInfinity : (Mathf.Sign(direction) * edge - from) / direction;
        }

        private void Show(GameObject pose)
        {
            foreach (GameObject candidate in poses) candidate.SetActive(candidate == pose);
        }
    }
}
