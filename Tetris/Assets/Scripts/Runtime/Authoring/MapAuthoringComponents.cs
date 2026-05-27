using System.Collections.Generic;
using UnityEngine;

namespace AIGame.Tetris
{
    public sealed class MapPrefabAuthoring : MonoBehaviour
    {
        [SerializeField] private string mapId;
        [SerializeField] private string displayName;

        public string MapId
        {
            get => mapId;
            set => mapId = value;
        }

        public string DisplayName
        {
            get => displayName;
            set => displayName = value;
        }

        public IReadOnlyList<MapSpawnPoint> GetSpawnPoints()
        {
            return GetComponentsInChildren<MapSpawnPoint>(true);
        }

        public IReadOnlyList<MapElementAuthoring> GetMapElements()
        {
            return GetComponentsInChildren<MapElementAuthoring>(true);
        }
    }

    public sealed class MapSpawnPoint : MonoBehaviour
    {
        [SerializeField] private int teamIndex;
        [SerializeField] private int slotIndex;

        public int TeamIndex
        {
            get => teamIndex;
            set => teamIndex = value;
        }

        public int SlotIndex
        {
            get => slotIndex;
            set => slotIndex = value;
        }
    }

    public sealed class MapElementAuthoring : MonoBehaviour
    {
        [SerializeField] private RuntimeMapElementType elementType;
        [SerializeField] private float strength = 1f;
        [SerializeField] private bool clockwise = true;

        public RuntimeMapElementType ElementType
        {
            get => elementType;
            set => elementType = value;
        }

        public float Strength
        {
            get => strength;
            set => strength = value;
        }

        public bool Clockwise
        {
            get => clockwise;
            set => clockwise = value;
        }
    }
}
