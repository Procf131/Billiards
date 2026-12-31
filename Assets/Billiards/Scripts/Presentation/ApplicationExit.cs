using UnityEngine;

namespace Billiards.Presentation
{
    public static class ApplicationExit
    {
        /// <summary>Application.Quit does nothing in the editor, so there it stops Play mode instead.</summary>
        public static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
