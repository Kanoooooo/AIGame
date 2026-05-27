using UnityEditor;

namespace AIGame.Tetris.Editor
{
    [InitializeOnLoad]
    public static class PrototypeMapPrefabBootstrap
    {
        static PrototypeMapPrefabBootstrap()
        {
            EditorApplication.delayCall += EnsureGenerated;
        }

        private static void EnsureGenerated()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += EnsureGenerated;
                return;
            }

            PrototypeMapPrefabGenerator.EnsurePrototypeMapPrefabsPresent();
        }
    }
}
