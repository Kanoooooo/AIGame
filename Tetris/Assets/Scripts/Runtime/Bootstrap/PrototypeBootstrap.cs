using UnityEngine;

namespace AIGame.Tetris
{
    public static class PrototypeBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsurePrototypeController()
        {
            if (Object.FindObjectOfType<PrototypeBattleController>() != null)
            {
                return;
            }

            var bootstrap = new GameObject("PrototypeBattleBootstrap");
            bootstrap.AddComponent<PrototypeBattleController>();
            bootstrap.AddComponent<PrototypeBattleHud>();
        }
    }
}
