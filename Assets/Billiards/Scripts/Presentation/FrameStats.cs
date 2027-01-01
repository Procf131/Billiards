using Billiards.Core;
using Billiards.Game;
using Billiards.Online;
using UnityEngine;
using UnityEngine.UIElements;

namespace Billiards.Presentation
{
    /// <summary>
    /// Keeps the game from drawing more pictures than the screen can show, which only makes the computer hot and
    /// loud. Also shows frames per second and, online, the delay to the other player.
    /// </summary>
    public sealed class FrameStats : MonoBehaviour
    {
        private const int RestingFrames = 60; // menus and pause
        private const int MostFrames = 120;   // a faster screen would only make the graphics card hot
        private const float RefreshSeconds = 0.5f;

        [SerializeField] private UIDocument document;
        [SerializeField] private GameController game;
        [SerializeField] private OnlineMatch online;

        private Label label;
        private int frames;
        private float since;

        private void OnEnable()
        {
            QualitySettings.vSyncCount = 0; // it would override the limit
            label = document.rootVisualElement.Q<Label>("statsLabel");
        }

        private void Update()
        {
            bool isResting = game.Stage == TurnStage.Menu || game.Paused;
            int screen = Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value);
            Application.targetFrameRate = isResting ? RestingFrames : Mathf.Clamp(screen, RestingFrames, MostFrames);

            label.EnableInClassList("hidden", !PlayerOptions.ShowStats);
            frames++;
            since += Time.unscaledDeltaTime;
            if (since < RefreshSeconds) return;

            label.text = $"{Mathf.RoundToInt(frames / since)} FPS" + (online.Ping >= 0 ? $"  {online.Ping} ms" : "");
            frames = 0;
            since = 0f;
        }
    }
}
