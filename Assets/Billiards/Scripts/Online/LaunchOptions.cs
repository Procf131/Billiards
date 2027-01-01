using System;
using UnityEngine;

namespace Billiards.Online
{
    /// <summary>
    /// Starts the program straight into an online match, for testing with two windows:
    /// Billiards.exe -join (address or code) [-bot]. With -bot the computer plays for the guest.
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
            RelayLink.Profile = "second"; // this is a second copy on the same computer
            online.Join(arguments[join + 1]);
        }
    }
}
