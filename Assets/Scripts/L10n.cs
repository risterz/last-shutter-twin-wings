using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace LastShutter
{
    // A locale belongs to this browser tab, never to the room, player name or
    // game state. The lobby saves the selection and starts a fresh player when
    // a different language is needed, so mesh text and UI share one locale.
    internal static partial class L10n
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern int LSNet_IsMalay();
#endif
        internal static bool BM { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void SelectLanguage()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            BM = LSNet_IsMalay() == 1;
#else
            // Leave the existing English editor/standalone default intact.
            BM = PlayerPrefs.GetString("LastShutter.Language", "en") == "ms";
#endif
        }

        // Pairs are authored at each presentation boundary, never inferred
        // from incoming strings. Brand names, IDs and keys remain literal.
        internal static string T(string en, string ms) => BM && !string.IsNullOrEmpty(ms) ? ms : en;
    }
}
