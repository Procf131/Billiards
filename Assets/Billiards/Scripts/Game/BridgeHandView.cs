using Billiards.Core;
using Billiards.Simulation;
using UnityEngine;

namespace Billiards.Game
{
    /// <summary>
    /// Shows the bridge hand in the low view. The hand stands on the cloth or on the wood, where HandPlacement finds
    /// room for it, and the cue lies on the hand. It stays there while the cue slides back and forth.
    /// </summary>
    public sealed class BridgeHandView : MonoBehaviour
    {
        /// <summary>The child of a hand that is its arm. It turns around the wrist.</summary>
        public const string ArmName = "Arm";

        /// <summary>The child of a hand that shows it without the glove.</summary>
        public const string BareName = "Bare";

        private const float HideAboveHeight = 0.9f; // from above it would only cover the table
        private const float MostAir = 0.03f; // no hand reaches up to a cue that runs higher than this above it
        private const float ShadowHeight = 0.0012f; // just above the cloth, so that the two don't flicker

        // The rest stands at least this far behind the cue ball and holds the cue this high.
        private const float ClosestRest = 0.165f;
        private const float FurthestRest = 0.32f;
        private const float RestHeight = 0.056f;

        [SerializeField] private GameController game;
        [SerializeField] private CueView cue;
        [Tooltip("One child per value of the Bridge enum, in the same order.")]
        [SerializeField] private GameObject[] poses;
        [Tooltip("The high bridge for a steep cue.")]
        [SerializeField] private GameObject steepPose;
        [Tooltip("Held freely over the table, for a cue that comes almost straight down.")]
        [SerializeField] private GameObject airPose;
        [Tooltip("Dark spots where the fingertips touch. Without them the hand seems to float.")]
        [SerializeField] private Transform[] tipShadows;

        private Transform view;
        private Vector3 carrier; // the point that carries the cue
        private bool carriesCue;

        private void Awake()
        {
            view = Camera.main.transform;
        }

        private void LateUpdate()
        {
            // With relaxed cueing the bridge changes nothing, so there is no hand either.
            bool isVisible = cue.gameObject.activeInHierarchy && view.position.y < HideAboveHeight
                && PlayerOptions.ShowHand && game.Settings.RealisticCue && game.Stage != TurnStage.PlacingCueBall;
            if (!isVisible)
            {
                carriesCue = false;
                Show(null);
                return;
            }

            if (game.Stage == TurnStage.Aiming) Place();
            if (carriesCue) cue.LieOn(carrier);
        }

        private void Place()
        {
            bool isRest = game.Stance.Bridge == Bridge.Rest;
            HandPlace place = isRest ? PlaceForRest() : game.PlaceForHand(cue.HeightAtBall, cue.Slope);
            carriesCue = isRest || place.IsFree && place.Gap < MostAir;
            if (!carriesCue)
            {
                Show(null);
                return;
            }

            Vector2 forward = game.AimDirection;
            var right = new Vector2(forward.y, -forward.x);
            // For side spin the hand moves over, so that the cue keeps its direction.
            Vector2 spot = game.GetBall(BallSet.Cue).Position - forward * place.Distance + right * cue.SideOffset;
            float axis = cue.HeightAtBall + place.Distance * cue.Slope;
            carrier = TableSpace.ToWorld(spot, axis - Mathf.Min(0f, place.Gap));

            Quaternion rotation = Quaternion.LookRotation(TableSpace.ToWorld(forward)) * Quaternion.Euler(place.Tilt, 0f, 0f);
            Vector3 up = rotation * Vector3.up * (isRest ? RestHeight : place.CueHeight);
            transform.SetPositionAndRotation(TableSpace.ToWorld(spot, axis - place.Gap) - up, rotation);
            transform.localScale = new Vector3(PlayerOptions.LeftHanded ? -1f : 1f, 1f, 1f);

            GameObject pose = isRest ? poses[(int)Bridge.Rest] : place.IsInAir ? airPose : place.IsSteep ? steepPose : poses[(int)game.Stance.Bridge];
            Show(pose);
            if (isRest) return;
            pose.GetComponent<Renderer>().enabled = !PlayerOptions.BareHand;
            pose.transform.Find(BareName).gameObject.SetActive(PlayerOptions.BareHand);
            PlaceShadows(place);
            // The wrist bends, the arm stays low.
            pose.transform.Find(ArmName).localRotation = Quaternion.Inverse(pose.transform.localRotation) * Quaternion.Euler(-place.Tilt, 0f, 0f);
        }

        private void PlaceShadows(in HandPlace place)
        {
            for (int i = 0; i < tipShadows.Length; i++)
            {
                tipShadows[i].gameObject.SetActive(i < place.Tips.Count);
                if (i >= place.Tips.Count) continue;
                Vector3 tip = transform.TransformPoint(place.Tips[i]);
                tipShadows[i].SetPositionAndRotation(new Vector3(tip.x, place.Surface + ShadowHeight, tip.z), Quaternion.Euler(90f, 0f, 0f));
            }
        }

        /// <summary>The stick with the holder goes where the cue has just the right height for it.</summary>
        private HandPlace PlaceForRest()
        {
            float distance = Mathf.Clamp((RestHeight - cue.HeightAtBall) / Mathf.Max(cue.Slope, 0.01f), ClosestRest, FurthestRest);
            return new HandPlace { Distance = distance, Gap = Mathf.Min(0f, cue.HeightAtBall + distance * cue.Slope - RestHeight) };
        }

        private void Show(GameObject pose)
        {
            foreach (GameObject candidate in poses) candidate.SetActive(candidate == pose);
            steepPose.SetActive(steepPose == pose);
            airPose.SetActive(airPose == pose);
            if (pose != null) return;
            foreach (Transform shadow in tipShadows) shadow.gameObject.SetActive(false);
        }
    }
}
