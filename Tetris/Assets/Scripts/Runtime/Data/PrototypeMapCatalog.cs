using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace AIGame.Tetris
{
    public static class PrototypeMapCatalog
    {
        private static IReadOnlyList<PrototypeMapDefinition> resolvedMaps;
        private static bool usingAuthoredPrefabs;

        private static readonly IReadOnlyList<PrototypeMapDefinition> BuiltInMaps = new List<PrototypeMapDefinition>
        {
            // --- 当前只保留 1 张无障碍元素的空地图 ---
            new PrototypeMapDefinition(
                "plain-arena",
                "空旷竞技场",
                "无障碍纯对战地图",
                new Color(0.1f, 0.12f, 0.18f),
                new Color(0.3f, 0.35f, 0.45f),
                new Color(0.5f, 0.6f, 0.75f),
                new[] { 2.1f, 0f, -2.1f },
                new List<RuntimeMapElementDefinition>())
        };

        public static IReadOnlyList<PrototypeMapDefinition> GetAll()
        {
            return GetResolvedMaps();
        }

        public static bool IsUsingAuthoredPrefabs()
        {
            GetResolvedMaps();
            return usingAuthoredPrefabs;
        }

        public static PrototypeMapDefinition GetRandom()
        {
            var maps = GetResolvedMaps();
            return maps[Random.Range(0, maps.Count)];
        }

        public static PrototypeMapDefinition GetById(string id)
        {
            return GetResolvedMaps().First(map => map.Id == id);
        }

        private static IReadOnlyList<PrototypeMapDefinition> GetResolvedMaps()
        {
            if (resolvedMaps != null)
            {
                return resolvedMaps;
            }

            var registry = Resources.Load<MapPrefabRegistry>("MapPrefabRegistry");
            if (registry == null || registry.MapPrefabs == null || registry.MapPrefabs.Count == 0)
            {
                usingAuthoredPrefabs = false;
                resolvedMaps = BuiltInMaps;
                return resolvedMaps;
            }

            var maps = new List<PrototypeMapDefinition>();
            for (var i = 0; i < registry.MapPrefabs.Count; i++)
            {
                var prefab = registry.MapPrefabs[i];
                if (prefab == null)
                {
                    continue;
                }

                var authoring = prefab.GetComponent<MapPrefabAuthoring>();
                if (authoring == null)
                {
                    continue;
                }

                var fallback = BuiltInMaps.FirstOrDefault(map => map.Id == authoring.MapId);
                if (fallback == null)
                {
                    continue;
                }

                maps.Add(BuildAuthoredDefinition(authoring, fallback));
            }

            usingAuthoredPrefabs = maps.Count > 0;
            resolvedMaps = maps.Count > 0 ? maps : BuiltInMaps;
            return resolvedMaps;
        }

        private static PrototypeMapDefinition BuildAuthoredDefinition(MapPrefabAuthoring authoring, PrototypeMapDefinition fallback)
        {
            var playerSpawns = new Vector2[3];
            var aiSpawns = new Vector2[3];
            for (var i = 0; i < 3; i++)
            {
                playerSpawns[i] = fallback.GetSpawnPosition(0, i);
                aiSpawns[i] = fallback.GetSpawnPosition(1, i);
            }

            var spawnPoints = authoring.GetSpawnPoints();
            for (var i = 0; i < spawnPoints.Count; i++)
            {
                var spawn = spawnPoints[i];
                if (spawn.SlotIndex < 0 || spawn.SlotIndex >= 3)
                {
                    continue;
                }

                if (spawn.TeamIndex == 0)
                {
                    playerSpawns[spawn.SlotIndex] = spawn.transform.localPosition;
                }
                else if (spawn.TeamIndex == 1)
                {
                    aiSpawns[spawn.SlotIndex] = spawn.transform.localPosition;
                }
            }

            var elements = new List<RuntimeMapElementDefinition>();
            var authoredElements = authoring.GetMapElements();
            for (var i = 0; i < authoredElements.Count; i++)
            {
                var element = authoredElements[i];
                elements.Add(new RuntimeMapElementDefinition(
                    element.gameObject.name,
                    element.ElementType,
                    element.transform.localPosition,
                    element.transform.localScale,
                    element.transform.localEulerAngles.z,
                    element.Strength,
                    element.Clockwise));
            }

            return new PrototypeMapDefinition(
                fallback.Id,
                fallback.DisplayName,
                fallback.Summary,
                fallback.BackgroundColor,
                fallback.WallColor,
                fallback.LineColor,
                fallback.SpawnYPositions,
                playerSpawns,
                aiSpawns,
                elements.Count > 0 ? elements : fallback.Elements);
        }
    }
}
