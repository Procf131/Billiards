using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Billiards.Game
{
    /// <summary>Everything a key can do. Names end up in the saved settings, so renaming one resets that key.</summary>
    public enum GameAction
    {
        SwitchView,
        Peek,
        Look,
        FineAim,
        AimLines,
        Follow,
        Draw,
        SpinLeft,
        SpinRight,
        NoSpin,
        NextBridge,
        RaiseCue,
        LowerCue,
        MoveCueBall,
        NextPocket,
        PreviousPocket,
        Safety,
        PushOut,
        Perk1,
        Perk2,
        Perk3,
        Perk4,
        Perk5,
        Mute,
        Restart,
        CallBall,
        Guide,
        Walk
    }

    /// <summary>Which key triggers which action. Changes are kept between sessions. Escape is fixed: it always means back.</summary>
    public static class KeyMap
    {
        private const string SavePrefix = "Key.";

        private static readonly Dictionary<GameAction, Key> Defaults = new Dictionary<GameAction, Key>
        {
            { GameAction.SwitchView, Key.V },
            { GameAction.Peek, Key.Tab },
            { GameAction.Look, Key.LeftAlt },
            { GameAction.Walk, Key.LeftCtrl },
            { GameAction.FineAim, Key.LeftShift },
            { GameAction.AimLines, Key.G },
            { GameAction.Follow, Key.W },
            { GameAction.Draw, Key.S },
            { GameAction.SpinLeft, Key.A },
            { GameAction.SpinRight, Key.D },
            { GameAction.NoSpin, Key.X },
            { GameAction.NextBridge, Key.B },
            { GameAction.RaiseCue, Key.R },
            { GameAction.LowerCue, Key.C },
            { GameAction.MoveCueBall, Key.Space },
            { GameAction.NextPocket, Key.E },
            { GameAction.PreviousPocket, Key.Q },
            { GameAction.CallBall, Key.Z },
            { GameAction.Safety, Key.F },
            { GameAction.PushOut, Key.P },
            { GameAction.Perk1, Key.Digit1 },
            { GameAction.Perk2, Key.Digit2 },
            { GameAction.Perk3, Key.Digit3 },
            { GameAction.Perk4, Key.Digit4 },
            { GameAction.Perk5, Key.Digit5 },
            { GameAction.Mute, Key.M },
            { GameAction.Restart, Key.T },
            { GameAction.Guide, Key.H }
        };

        private static readonly Dictionary<GameAction, Key> Keys = Load();

        /// <summary>Raised after any change, so that key hints on screen can update.</summary>
        public static event Action Changed;

        public static IEnumerable<GameAction> Actions => Defaults.Keys;

        public static Key KeyOf(GameAction action)
        {
            return Keys[action];
        }

        /// <summary>Two actions never share a key: the action that had it before gets the old key of this one.</summary>
        public static void Assign(GameAction action, Key key)
        {
            foreach (GameAction other in Defaults.Keys)
            {
                if (other != action && Keys[other] == key) Store(other, Keys[action]);
            }
            Store(action, key);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        public static void ResetAll()
        {
            foreach (KeyValuePair<GameAction, Key> entry in Defaults) Store(entry.Key, entry.Value);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        /// <summary>What is printed on the key with the player's keyboard layout.</summary>
        public static string LabelOf(GameAction action)
        {
            Key key = Keys[action];
            return Keyboard.current != null ? Keyboard.current[key].displayName : key.ToString();
        }

        private static void Store(GameAction action, Key key)
        {
            Keys[action] = key;
            PlayerPrefs.SetInt(SavePrefix + action, (int)key);
        }

        private static Dictionary<GameAction, Key> Load()
        {
            var keys = new Dictionary<GameAction, Key>();
            foreach (KeyValuePair<GameAction, Key> entry in Defaults)
            {
                keys[entry.Key] = (Key)PlayerPrefs.GetInt(SavePrefix + entry.Key, (int)entry.Value);
            }
            return keys;
        }
    }
}
