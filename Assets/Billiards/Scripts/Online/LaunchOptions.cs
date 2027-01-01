using System;
using UnityEngine;

namespace Billiards.Online
{
    /// <summary>
    /// Starts the program straight into an online match, for testing with two windows:
    /// Billiards.exe -join 127.0.0.1 [-bot]. With -bot the computer plays for the guest.
    /// </summary>
    public sealed class LaunchOptions : MonoBehaviour
    {
        [SerializeField] private OnlineMatch online;

        private void Start()
        {
            string[] arguments = Environment.GetCommandLineArgs();
            int join = Array.IndexOf(arguments, "-join");
            if (join < 0 || join + 1 >= arguments.Length) return;

            online.ComputerPlaysForGuest = Array.IndexOf(arguments, "-bot") >= 0;
            online.Join(arguments[join + 1]);
        }
    }
}
