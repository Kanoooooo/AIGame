using UnityEngine;

namespace AIGame.Tetris
{
    public static class ArenaBuilder
    {
        public static readonly Rect ArenaRect = new Rect(-7.5f, -4.25f, 15f, 8.5f);

        public static void ConfigureCamera(Camera camera)
        {
            camera.transform.position = new Vector3(0f, 0f, -10f);
            camera.orthographic = true;
            camera.orthographicSize = 5.4f;
            camera.backgroundColor = new Color(0.08f, 0.11f, 0.18f);
            camera.clearFlags = CameraClearFlags.SolidColor;
        }

        public static void BuildArena(Transform root, PrototypeMapDefinition map, PrototypeBattleController controller)
        {
            CreateVisualBox(root, "Background", new Vector2(0f, 0f), new Vector2(ArenaRect.width, ArenaRect.height), map.BackgroundColor);
            CreateWall(root, "WallTop", new Vector2(0f, ArenaRect.yMax + 0.15f), new Vector2(ArenaRect.width + 0.6f, 0.3f), map.WallColor);
            CreateWall(root, "WallBottom", new Vector2(0f, ArenaRect.yMin - 0.15f), new Vector2(ArenaRect.width + 0.6f, 0.3f), map.WallColor);
            CreateWall(root, "WallLeft", new Vector2(ArenaRect.xMin - 0.15f, 0f), new Vector2(0.3f, ArenaRect.height + 0.6f), map.WallColor);
            CreateWall(root, "WallRight", new Vector2(ArenaRect.xMax + 0.15f, 0f), new Vector2(0.3f, ArenaRect.height + 0.6f), map.WallColor);
            CreateCenterLine(root, map.LineColor);

            for (var i = 0; i < map.Elements.Count; i++)
            {
                CreateMapElement(root, map.Elements[i], controller);
            }
        }

        private static PhysicsMaterial2D wallMaterial;

        private static PhysicsMaterial2D GetWallMaterial()
        {
            if (wallMaterial == null)
            {
                wallMaterial = new PhysicsMaterial2D("WallBounceMaterial")
                {
                    bounciness = 1f,
                    friction = 0f
                };
            }

            return wallMaterial;
        }

        private static void CreateWall(Transform root, string name, Vector2 position, Vector2 size, Color color)
        {
            var wall = CreateVisualBox(root, name, position, size, color);
            var collider = wall.AddComponent<BoxCollider2D>();
            collider.size = Vector2.one;
            collider.sharedMaterial = GetWallMaterial();
            var bounceSurface = wall.AddComponent<BounceSurface>();
            bounceSurface.BounceMultiplier = 1f;
            bounceSurface.MinimumBounceSpeed = 1.2f;
        }

        private static GameObject CreateVisualBox(Transform root, string name, Vector2 position, Vector2 size, Color color)
        {
            var gameObject = new GameObject(name);
            gameObject.transform.SetParent(root, false);
            gameObject.transform.localPosition = position;
            gameObject.transform.localScale = new Vector3(size.x, size.y, 1f);

            var renderer = gameObject.AddComponent<SpriteRenderer>();
            renderer.sprite = RuntimeSpriteFactory.GetWhiteSprite();
            renderer.color = color;
            renderer.sortingOrder = -20;
            return gameObject;
        }

        private static void CreateCenterLine(Transform root, Color color)
        {
            var lineObject = new GameObject("CenterLine");
            lineObject.transform.SetParent(root, false);
            var lineRenderer = lineObject.AddComponent<LineRenderer>();
            lineRenderer.positionCount = 2;
            lineRenderer.SetPosition(0, new Vector3(0f, ArenaRect.yMin, 0f));
            lineRenderer.SetPosition(1, new Vector3(0f, ArenaRect.yMax, 0f));
            lineRenderer.startWidth = 0.06f;
            lineRenderer.endWidth = 0.06f;
            lineRenderer.material = new Material(Shader.Find("Sprites/Default"));
            lineRenderer.startColor = new Color(color.r, color.g, color.b, 0.45f);
            lineRenderer.endColor = new Color(color.r, color.g, color.b, 0.45f);
            lineRenderer.sortingOrder = -10;
            lineRenderer.useWorldSpace = false;
        }

        private static void CreateMapElement(Transform root, RuntimeMapElementDefinition definition, PrototypeBattleController controller)
        {
            var element = new GameObject(definition.Id);
            element.transform.SetParent(root, false);
            element.AddComponent<RuntimeMapElement>().Initialize(controller, definition, ResolveElementColor(definition.Type));
        }

        private static Color ResolveElementColor(RuntimeMapElementType type)
        {
            switch (type)
            {
                case RuntimeMapElementType.Pillar:
                    return new Color(0.53f, 0.62f, 0.72f, 1f);
                case RuntimeMapElementType.SpikePillar:
                    return new Color(0.92f, 0.36f, 0.41f, 1f);
                case RuntimeMapElementType.Vortex:
                    return new Color(0.42f, 0.88f, 0.92f, 0.75f);
                case RuntimeMapElementType.SpeedZone:
                    return new Color(0.25f, 0.85f, 0.56f, 0.33f);
                case RuntimeMapElementType.BounceWall:
                    return new Color(0.96f, 0.71f, 0.28f, 0.95f);
                case RuntimeMapElementType.BlackHole:
                    return new Color(0.44f, 0.28f, 0.72f, 0.9f);
                case RuntimeMapElementType.SlowZone:
                    return new Color(0.28f, 0.56f, 0.96f, 0.3f);
                case RuntimeMapElementType.IceZone:
                    return new Color(0.78f, 0.94f, 1f, 0.34f);
                case RuntimeMapElementType.BreakableWall:
                    return new Color(0.82f, 0.64f, 0.43f, 0.95f);
                default:
                    return Color.white;
            }
        }
    }
}
