using UnityEngine;

namespace Threadbound
{
    // Starts the game automatically when you press Play in any scene.
    // No scene setup needed: everything (level, art, sound, UI) is built in code.
    public static class GameBoot
    {
        // Set to false if you later want to place the Game object in a scene yourself.
        public static bool AutoStart = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (!AutoStart) return;
            if (Object.FindAnyObjectByType<Game>() != null) return;
            var go = new GameObject("Threadbound Game");
            go.AddComponent<Game>();
        }
    }
}
