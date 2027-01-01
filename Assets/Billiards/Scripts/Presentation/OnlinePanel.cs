using System.Collections.Generic;
using Billiards.Core;
using Billiards.Online;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Billiards.Presentation
{
    /// <summary>Hosting or joining a match with somebody at another computer. Also tells why a connection ended.</summary>
    public sealed class OnlinePanel : MonoBehaviour
    {
        private const string AddressKey = "Online.Address";

        [SerializeField] private UIDocument document;
        [SerializeField] private OnlineMatch online;

        private Dialog dialog;
        private Label statusLabel;
        private Label hostLabel;
        private Button hostButton;
        private Button joinButton;
        private Button backButton;
        private TextField addressField;
        private VisualElement hostGroup;
        private VisualElement joinGroup;
        private MatchSettings settings = MatchSettings.Default;

        private bool IsWaiting => online.State == OnlineState.WaitingForGuest;
        private bool IsConnecting => online.State == OnlineState.Connecting;

        private void OnEnable()
        {
            VisualElement panel = document.rootVisualElement.Q<VisualElement>("onlinePanel");
            dialog = new Dialog(panel);
            statusLabel = panel.Q<Label>("onlineStatusLabel");
            hostLabel = panel.Q<Label>("hostLabel");
            hostButton = panel.Q<Button>("hostButton");
            joinButton = panel.Q<Button>("joinButton");
            backButton = panel.Q<Button>("onlineBackButton");
            addressField = panel.Q<TextField>("addressField");
            hostGroup = panel.Q<VisualElement>("hostGroup");
            joinGroup = panel.Q<VisualElement>("joinGroup");
            addressField.value = PlayerPrefs.GetString(AddressKey, "");

            online.Changed += OnChanged;
            hostButton.clicked += HostOrStop;
            joinButton.clicked += JoinOrStop;
            backButton.clicked += Close;
            Refresh();
        }

        private void OnDisable()
        {
            online.Changed -= OnChanged;
            hostButton.clicked -= HostOrStop;
            joinButton.clicked -= JoinOrStop;
            backButton.clicked -= Close;
        }

        private void Update()
        {
            if (!dialog.IsOpen || Keyboard.current == null) return;
            if (Keyboard.current.escapeKey.wasPressedThisFrame) Close();
        }

        /// <param name="chosen">What the host of the match wants to play.</param>
        public void Open(MatchSettings chosen, Button opener)
        {
            settings = chosen;
            Refresh();
            dialog.Open(hostButton, opener);
        }

        private void Close()
        {
            online.Leave(); // nobody can join a screen that is closed
            dialog.Close();
        }

        private void OnChanged()
        {
            Refresh();
            if (online.State == OnlineState.Playing) dialog.Close();
            else if (online.Problem != null) dialog.Open(hostButton); // also after a match that broke off
        }

        private void HostOrStop()
        {
            if (IsWaiting) online.Leave();
            else online.Host(settings);
        }

        private void JoinOrStop()
        {
            if (IsConnecting)
            {
                online.Leave();
                return;
            }

            string address = addressField.value.Trim();
            if (address.Length == 0)
            {
                addressField.Focus();
                return;
            }
            PlayerPrefs.SetString(AddressKey, address);
            online.Join(address);
        }

        private void Refresh()
        {
            statusLabel.text = online.Problem ?? "";
            statusLabel.EnableInClassList("hidden", online.Problem == null);
            hostGroup.SetEnabled(!IsConnecting);
            joinGroup.SetEnabled(!IsWaiting);
            hostButton.text = IsWaiting ? "Stop waiting" : "Host this match";
            joinButton.text = IsConnecting ? "Cancel" : "Join";
            hostLabel.text = IsWaiting
                ? $"Waiting for your friend. They type: {AddressText()}"
                : $"{MenuText.ModeName(settings)}, {MenuText.GameName(settings.Mode)}. Your friend joins with the address of this computer.";
        }

        private static string AddressText()
        {
            List<string> addresses = LocalAddress.Find();
            return addresses.Count == 0 ? "no network found" : string.Join("  or  ", addresses);
        }
    }
}
