using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace AIGame.Tetris.Editor
{
    public static class PrototypeMapPrefabGenerator
    {
        private const string GeneratedRoot = "Assets/Generated/MapAuthoring";
        private const string ElementPrefabFolder = "Assets/Prefabs/MapElements";
        private const string MapPrefabFolder = "Assets/Prefabs/Maps";
        private const string RegistryFolder = "Assets/Resources";
        private const string RegistryAssetPath = "Assets/Resources/MapPrefabRegistry.asset";

        [MenuItem("Tools/Tetris/Generate Prototype Map Prefabs")]
        public static void GeneratePrototypeMapPrefabs()
        {
            EnsureFolder("Assets/Generated");
            EnsureFolder(GeneratedRoot);
            EnsureFolder("Assets/Prefabs");
            EnsureFolder(ElementPrefabFolder);
            EnsureFolder(MapPrefabFolder);
            EnsureFolder(RegistryFolder);

            var squareSprite = EnsureSprite("Square.png", false);
            var circleSprite = EnsureSprite("Circle.png", true);
            var elementPrefabs = GenerateElementPrefabs(squareSprite, circleSprite);
            var generatedPrefabs = GenerateMapPrefabs(squareSprite, elementPrefabs);
            UpdateRegistry(generatedPrefabs);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Prototype map prefabs generated under Assets/Prefabs/Maps and Assets/Prefabs/MapElements.");
        }

        public static bool EnsurePrototypeMapPrefabsPresent()
        {
            if (!NeedsGeneration())
            {
                return false;
            }

            GeneratePrototypeMapPrefabs();
            ValidatePrototypeMapPrefabs();
            return true;
        }

        [MenuItem("Tools/Tetris/Validate Prototype Map Prefabs")]
        public static void ValidatePrototypeMapPrefabs()
        {
            var prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { MapPrefabFolder });
            var seenMapIds = new HashSet<string>();
            foreach (var guid in prefabGuids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var prefabRoot = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var authoring = prefabRoot != null ? prefabRoot.GetComponent<MapPrefabAuthoring>() : null;
                if (authoring == null)
                {
                    Debug.LogWarning($"Map prefab missing MapPrefabAuthoring: {path}");
                    continue;
                }

                if (string.IsNullOrEmpty(authoring.MapId))
                {
                    Debug.LogWarning($"Map prefab missing mapId: {path}");
                }
                else if (!seenMapIds.Add(authoring.MapId))
                {
                    Debug.LogWarning($"Duplicate mapId detected: {authoring.MapId} ({path})");
                }

                var spawns = authoring.GetSpawnPoints();
                var elements = authoring.GetMapElements();
                var typeCounts = new Dictionary<RuntimeMapElementType, int>();
                var spawnSlotKeys = new HashSet<string>();
                for (var i = 0; i < elements.Count; i++)
                {
                    if (!typeCounts.ContainsKey(elements[i].ElementType))
                    {
                        typeCounts[elements[i].ElementType] = 0;
                    }

                    typeCounts[elements[i].ElementType]++;
                }

                for (var i = 0; i < spawns.Count; i++)
                {
                    var key = $"{spawns[i].TeamIndex}:{spawns[i].SlotIndex}";
                    if (!spawnSlotKeys.Add(key))
                    {
                        Debug.LogWarning($"Duplicate spawn slot {key}: {path}");
                    }
                }

                if (spawns.Count < 6)
                {
                    Debug.LogWarning($"Map prefab has fewer than 6 spawn points: {path}");
                }

                for (var teamIndex = 0; teamIndex < 2; teamIndex++)
                {
                    for (var slotIndex = 0; slotIndex < 3; slotIndex++)
                    {
                        var key = $"{teamIndex}:{slotIndex}";
                        if (!spawnSlotKeys.Contains(key))
                        {
                            Debug.LogWarning($"Map prefab missing spawn slot {key}: {path}");
                        }
                    }
                }

                if (typeCounts.Count > 3)
                {
                    Debug.LogWarning($"Map prefab has more than 3 element types: {path}");
                }

                foreach (var pair in typeCounts)
                {
                    if (pair.Value > 2)
                    {
                        Debug.LogWarning($"Map prefab has more than 2 instances of {pair.Key}: {path}");
                    }
                }
            }

            var registry = AssetDatabase.LoadAssetAtPath<MapPrefabRegistry>(RegistryAssetPath);
            if (registry == null)
            {
                Debug.LogWarning("Map prefab registry asset missing: Assets/Resources/MapPrefabRegistry.asset");
            }
            else if (registry.MapPrefabs == null || registry.MapPrefabs.Count == 0)
            {
                Debug.LogWarning("Map prefab registry exists but contains no prefabs.");
            }

            Debug.Log("Prototype map prefab validation finished.");
        }

        private static Dictionary<RuntimeMapElementType, GameObject> GenerateElementPrefabs(Sprite squareSprite, Sprite circleSprite)
        {
            var prefabs = new Dictionary<RuntimeMapElementType, GameObject>();
            foreach (RuntimeMapElementType type in System.Enum.GetValues(typeof(RuntimeMapElementType)))
            {
                var root = new GameObject(type.ToString());
                var authoring = root.AddComponent<MapElementAuthoring>();
                authoring.ElementType = type;
                authoring.Strength = 1f;
                authoring.Clockwise = true;

                var renderer = root.AddComponent<SpriteRenderer>();
                renderer.sprite = UsesCircleSprite(type) ? circleSprite : squareSprite;
                renderer.color = ResolveElementColor(type);
                root.transform.localScale = DefaultScale(type);

                var path = $"{ElementPrefabFolder}/{type}.prefab";
                prefabs[type] = PrefabUtility.SaveAsPrefabAsset(root, path);
                Object.DestroyImmediate(root);
            }

            return prefabs;
        }

        private static List<GameObject> GenerateMapPrefabs(Sprite squareSprite, Dictionary<RuntimeMapElementType, GameObject> elementPrefabs)
        {
            var maps = PrototypeMapCatalog.GetAll();
            var generatedPrefabs = new List<GameObject>();
            for (var mapIndex = 0; mapIndex < maps.Count; mapIndex++)
            {
                var map = maps[mapIndex];
                var root = new GameObject(map.DisplayName.Replace('.', '_').Replace(' ', '_'));
                var authoring = root.AddComponent<MapPrefabAuthoring>();
                authoring.MapId = map.Id;
                authoring.DisplayName = map.DisplayName;

                CreateArenaVisual(root.transform, squareSprite, map);
                CreateSpawnPoints(root.transform, map);
                CreateElements(root.transform, map, elementPrefabs);

                var path = $"{MapPrefabFolder}/{map.DisplayName.Replace('.', '_').Replace(' ', '_')}.prefab";
                generatedPrefabs.Add(PrefabUtility.SaveAsPrefabAsset(root, path));
                Object.DestroyImmediate(root);
            }

            return generatedPrefabs;
        }

        private static void CreateArenaVisual(Transform root, Sprite squareSprite, PrototypeMapDefinition map)
        {
            CreateVisual(root, "Background", squareSprite, map.BackgroundColor, Vector2.zero, new Vector2(ArenaBuilder.ArenaRect.width, ArenaBuilder.ArenaRect.height));
            CreateVisual(root, "WallTop", squareSprite, map.WallColor, new Vector2(0f, ArenaBuilder.ArenaRect.yMax + 0.15f), new Vector2(ArenaBuilder.ArenaRect.width + 0.6f, 0.3f));
            CreateVisual(root, "WallBottom", squareSprite, map.WallColor, new Vector2(0f, ArenaBuilder.ArenaRect.yMin - 0.15f), new Vector2(ArenaBuilder.ArenaRect.width + 0.6f, 0.3f));
            CreateVisual(root, "WallLeft", squareSprite, map.WallColor, new Vector2(ArenaBuilder.ArenaRect.xMin - 0.15f, 0f), new Vector2(0.3f, ArenaBuilder.ArenaRect.height + 0.6f));
            CreateVisual(root, "WallRight", squareSprite, map.WallColor, new Vector2(ArenaBuilder.ArenaRect.xMax + 0.15f, 0f), new Vector2(0.3f, ArenaBuilder.ArenaRect.height + 0.6f));
        }

        private static void CreateSpawnPoints(Transform root, PrototypeMapDefinition map)
        {
            var spawnRoot = new GameObject("SpawnPoints").transform;
            spawnRoot.SetParent(root, false);
            CreateSpawn(spawnRoot, 0, 0, map.GetSpawnPosition(0, 0));
            CreateSpawn(spawnRoot, 0, 1, map.GetSpawnPosition(0, 1));
            CreateSpawn(spawnRoot, 0, 2, map.GetSpawnPosition(0, 2));
            CreateSpawn(spawnRoot, 1, 0, map.GetSpawnPosition(1, 0));
            CreateSpawn(spawnRoot, 1, 1, map.GetSpawnPosition(1, 1));
            CreateSpawn(spawnRoot, 1, 2, map.GetSpawnPosition(1, 2));
        }

        private static void CreateElements(Transform root, PrototypeMapDefinition map, Dictionary<RuntimeMapElementType, GameObject> elementPrefabs)
        {
            var elementsRoot = new GameObject("Elements").transform;
            elementsRoot.SetParent(root, false);
            for (var i = 0; i < map.Elements.Count; i++)
            {
                var element = map.Elements[i];
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(elementPrefabs[element.Type]);
                instance.name = element.Id;
                instance.transform.SetParent(elementsRoot, false);
                instance.transform.localPosition = element.Position;
                instance.transform.localRotation = Quaternion.Euler(0f, 0f, element.RotationDegrees);
                instance.transform.localScale = new Vector3(element.Size.x, element.Size.y, 1f);
                var authoring = instance.GetComponent<MapElementAuthoring>();
                authoring.Strength = element.Strength;
                authoring.Clockwise = element.Clockwise;
            }
        }

        private static void CreateVisual(Transform parent, string name, Sprite sprite, Color color, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingOrder = -30;
        }

        private static void CreateSpawn(Transform parent, int teamIndex, int slotIndex, Vector2 position)
        {
            var go = new GameObject($"Spawn_T{teamIndex}_{slotIndex}");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            var spawn = go.AddComponent<MapSpawnPoint>();
            spawn.TeamIndex = teamIndex;
            spawn.SlotIndex = slotIndex;
        }

        private static Sprite EnsureSprite(string fileName, bool circle)
        {
            var path = $"{GeneratedRoot}/{fileName}";
            if (!File.Exists(path))
            {
                var texture = circle ? BuildCircleTexture() : BuildSquareTexture();
                File.WriteAllBytes(path, texture.EncodeToPNG());
                AssetDatabase.ImportAsset(path);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.filterMode = FilterMode.Point;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Texture2D BuildSquareTexture()
        {
            var texture = new Texture2D(16, 16, TextureFormat.RGBA32, false);
            for (var y = 0; y < 16; y++) for (var x = 0; x < 16; x++) texture.SetPixel(x, y, Color.white);
            texture.Apply();
            return texture;
        }

        private static Texture2D BuildCircleTexture()
        {
            var texture = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            var center = new Vector2(31.5f, 31.5f);
            for (var y = 0; y < 64; y++)
            {
                for (var x = 0; x < 64; x++)
                {
                    texture.SetPixel(x, y, Vector2.Distance(new Vector2(x, y), center) <= 28f ? Color.white : Color.clear);
                }
            }
            texture.Apply();
            return texture;
        }

        private static bool UsesCircleSprite(RuntimeMapElementType type)
        {
            return type == RuntimeMapElementType.Pillar || type == RuntimeMapElementType.SpikePillar || type == RuntimeMapElementType.BlackHole || type == RuntimeMapElementType.Vortex;
        }

        private static Vector3 DefaultScale(RuntimeMapElementType type)
        {
            return UsesCircleSprite(type) ? new Vector3(1.1f, 1.1f, 1f) : new Vector3(2f, 0.6f, 1f);
        }

        private static Color ResolveElementColor(RuntimeMapElementType type)
        {
            switch (type)
            {
                case RuntimeMapElementType.Pillar: return new Color(0.53f, 0.62f, 0.72f, 1f);
                case RuntimeMapElementType.SpikePillar: return new Color(0.92f, 0.36f, 0.41f, 1f);
                case RuntimeMapElementType.Vortex: return new Color(0.42f, 0.88f, 0.92f, 0.75f);
                case RuntimeMapElementType.SpeedZone: return new Color(0.25f, 0.85f, 0.56f, 0.33f);
                case RuntimeMapElementType.BounceWall: return new Color(0.96f, 0.71f, 0.28f, 0.95f);
                case RuntimeMapElementType.BlackHole: return new Color(0.44f, 0.28f, 0.72f, 0.9f);
                case RuntimeMapElementType.SlowZone: return new Color(0.28f, 0.56f, 0.96f, 0.3f);
                case RuntimeMapElementType.IceZone: return new Color(0.78f, 0.94f, 1f, 0.34f);
                case RuntimeMapElementType.BreakableWall: return new Color(0.82f, 0.64f, 0.43f, 0.95f);
                default: return Color.white;
            }
        }

        private static void EnsureFolder(string path)
        {
            if (!AssetDatabase.IsValidFolder(path))
            {
                var parent = Path.GetDirectoryName(path)?.Replace("\\", "/");
                var name = Path.GetFileName(path);
                AssetDatabase.CreateFolder(parent, name);
            }
        }

        private static void UpdateRegistry(List<GameObject> generatedPrefabs)
        {
            var registry = AssetDatabase.LoadAssetAtPath<MapPrefabRegistry>(RegistryAssetPath);
            if (registry == null)
            {
                registry = ScriptableObject.CreateInstance<MapPrefabRegistry>();
                AssetDatabase.CreateAsset(registry, RegistryAssetPath);
            }

            registry.SetMapPrefabs(generatedPrefabs);
            EditorUtility.SetDirty(registry);
        }

        private static bool NeedsGeneration()
        {
            var mapGuids = AssetDatabase.FindAssets("t:Prefab", new[] { MapPrefabFolder });
            var elementGuids = AssetDatabase.FindAssets("t:Prefab", new[] { ElementPrefabFolder });
            var registry = AssetDatabase.LoadAssetAtPath<MapPrefabRegistry>(RegistryAssetPath);
            if (mapGuids.Length < 10)
            {
                return true;
            }

            if (elementGuids.Length < System.Enum.GetValues(typeof(RuntimeMapElementType)).Length)
            {
                return true;
            }

            if (registry == null || registry.MapPrefabs == null || registry.MapPrefabs.Count < 10)
            {
                return true;
            }

            return false;
        }
    }
}
