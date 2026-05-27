using System.Collections.Generic;
using UnityEngine;

namespace AIGame.Tetris
{
    [CreateAssetMenu(fileName = "MapPrefabRegistry", menuName = "Tetris/Map Prefab Registry")]
    public sealed class MapPrefabRegistry : ScriptableObject
    {
        [SerializeField] private List<GameObject> mapPrefabs = new List<GameObject>();

        public IReadOnlyList<GameObject> MapPrefabs => mapPrefabs;

        public void SetMapPrefabs(List<GameObject> prefabs)
        {
            mapPrefabs = prefabs;
        }
    }
}
