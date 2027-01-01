using System.Collections.Generic;
using Billiards.Core;
using Billiards.Simulation;
using UnityEngine;

namespace Billiards.Game
{
    /// <summary>
    /// What special balls do around them: while aiming, a faint ring shows how far a magnet pulls and a bomb
    /// reaches. When a bomb goes off, a ring of light runs over the cloth.
    /// </summary>
    public sealed class WildBallEffects : MonoBehaviour
    {
        private const float AboveCloth = 0.002f;
        private const float ThinnestWave = 1.5f; // in pixels
        private const float ThickestWave = 7f;

        [SerializeField] private GameController game;
        [SerializeField] private CameraRig cameraRig;
        [Tooltip("Must use vertex colours, for example Sprites/Default.")]
        [SerializeField] private Material ringMaterial;
        [SerializeField] private Light flash;
        [SerializeField, Range(0.5f, 8f)] private float widthInPixels = 2f;
        [SerializeField, Range(0f, 1f)] private float ringOpacity = 0.45f;

        [Header("Explosion")]
        [SerializeField, Min(0.05f)] private float blastSeconds = 0.45f;
        [SerializeField, Min(0f)] private float flashIntensity = 3f;
        [SerializeField, Min(0f)] private float flashHeight = 0.25f;

        private readonly List<GuideRing> rings = new List<GuideRing>();
        private GuideRing wave;
        private GuideRing waveGlow;
        private Vector2 blastCentre;
        private float blastTime = float.PositiveInfinity;

        private void Awake()
        {
            waveGlow = new GuideRing(transform, "Blast Glow", ringMaterial, cameraRig);
            wave = new GuideRing(transform, "Blast Wave", ringMaterial, cameraRig);
        }

        private void OnEnable()
        {
            game.SimulationEvent += OnSimulationEvent;
        }

        private void OnDisable()
        {
            game.SimulationEvent -= OnSimulationEvent;
        }

        private void LateUpdate()
        {
            ShowReach();
            ShowBlast();
        }

        private void OnSimulationEvent(SimEvent simEvent)
        {
            if (simEvent.Type != SimEventType.BallExploded) return;

            blastCentre = simEvent.Position;
            blastTime = 0f;
        }

        private void ShowReach()
        {
            int used = 0;
            bool isWanted = game.Stage == TurnStage.Aiming || game.Stage == TurnStage.PlacingCueBall;
            for (int id = 0; isWanted && id < BallSet.Count; id++)
            {
                BallState ball = game.GetBall(id);
                float reach = SpecialBalls.ReachOf(ball.Kind);
                if (!ball.InPlay || reach == 0f) continue;

                if (used == rings.Count) rings.Add(new GuideRing(transform, "Reach", ringMaterial, cameraRig));
                Color color = Palette.WildColor(ball.Kind);
                color.a = ringOpacity;
                rings[used++].Draw(TableSpace.ToWorld(ball.Position, AboveCloth), reach, widthInPixels, color);
            }
            for (int i = used; i < rings.Count; i++) rings[i].Hide();
        }

        private void ShowBlast()
        {
            blastTime += Time.deltaTime;
            float progress = blastTime / blastSeconds;
            flash.enabled = progress < 1f;
            if (progress >= 1f)
            {
                wave.Hide();
                waveGlow.Hide();
                return;
            }

            float fade = 1f - progress;
            float reach = SpecialBalls.ReachOf(BallKind.Bomb);
            float radius = Mathf.Lerp(Table.Spec.BallRadius, reach, 1f - fade * fade);
            Vector3 centre = TableSpace.ToWorld(blastCentre, AboveCloth);

            // A thin bright line with a wide faint band around it, which looks like a soft edge.
            Color color = Color.Lerp(Palette.WildColor(BallKind.Bomb), Palette.LampLight, 0.5f);
            color.a = Mathf.Sqrt(fade); // stays bright for most of the way
            wave.Draw(centre, radius, Mathf.Lerp(ThinnestWave, ThickestWave, fade), color);
            color = Palette.WildColor(BallKind.Bomb);
            color.a = 0.45f * fade;
            waveGlow.DrawBand(centre, radius, Table.Spec.BallRadius * 2f * fade, color);
            flash.transform.position = TableSpace.ToWorld(blastCentre, flashHeight);
            flash.intensity = flashIntensity * fade * fade;
        }
    }
}
