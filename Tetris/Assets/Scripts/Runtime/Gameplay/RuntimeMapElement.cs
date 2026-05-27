using System.Collections.Generic;
using UnityEngine;

namespace AIGame.Tetris
{
    public sealed class RuntimeMapElement : MonoBehaviour
    {
        private readonly Dictionary<int, float> blackHoleCooldownByActor = new Dictionary<int, float>();

        private PrototypeBattleController controller;
        private RuntimeMapElementDefinition definition;
        private SpriteRenderer renderer;
        private SpriteRenderer accentRenderer;
        private TextMesh label;
        private int breakableHits;
        private bool destroyed;

        public void Initialize(PrototypeBattleController owner, RuntimeMapElementDefinition elementDefinition, Color color)
        {
            controller = owner;
            definition = elementDefinition;
            transform.localPosition = elementDefinition.Position;
            transform.localRotation = Quaternion.Euler(0f, 0f, elementDefinition.RotationDegrees);

            renderer = gameObject.AddComponent<SpriteRenderer>();
            renderer.sprite = elementDefinition.Type == RuntimeMapElementType.Pillar || elementDefinition.Type == RuntimeMapElementType.SpikePillar || elementDefinition.Type == RuntimeMapElementType.BlackHole
                ? RuntimeSpriteFactory.GetCircleSprite()
                : RuntimeSpriteFactory.GetWhiteSprite();
            renderer.color = color;
            renderer.sortingOrder = -12;
            transform.localScale = new Vector3(elementDefinition.Size.x, elementDefinition.Size.y, 1f);

            BuildAccentVisuals();
            UpdateLabelText();

            ConfigureCollider();
        }

        private void BuildAccentVisuals()
        {
            var accent = new GameObject("Accent");
            accent.transform.SetParent(transform, false);
            accent.transform.localScale = new Vector3(0.8f, 0.8f, 1f);
            accentRenderer = accent.AddComponent<SpriteRenderer>();
            accentRenderer.sprite = renderer.sprite;
            accentRenderer.sortingOrder = -11;
            accentRenderer.color = ResolveAccentColor();

            var labelObject = new GameObject("Label");
            labelObject.transform.SetParent(transform, false);
            labelObject.transform.localPosition = new Vector3(0f, 0f, 0f);
            label = labelObject.AddComponent<TextMesh>();
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            label.characterSize = 0.14f;
            label.fontSize = 54;
            label.color = Color.white;
            label.GetComponent<MeshRenderer>().sortingOrder = -10;
        }

        private Color ResolveAccentColor()
        {
            switch (definition.Type)
            {
                case RuntimeMapElementType.Pillar:
                    return new Color(0.23f, 0.28f, 0.33f, 0.95f);
                case RuntimeMapElementType.SpikePillar:
                    return new Color(0.35f, 0.08f, 0.1f, 0.95f);
                case RuntimeMapElementType.Vortex:
                    return new Color(0.1f, 0.35f, 0.4f, 0.55f);
                case RuntimeMapElementType.SpeedZone:
                    return new Color(0.12f, 0.45f, 0.2f, 0.5f);
                case RuntimeMapElementType.BounceWall:
                    return new Color(0.55f, 0.34f, 0.08f, 0.92f);
                case RuntimeMapElementType.BlackHole:
                    return new Color(0.12f, 0.05f, 0.18f, 0.95f);
                case RuntimeMapElementType.SlowZone:
                    return new Color(0.08f, 0.21f, 0.42f, 0.5f);
                case RuntimeMapElementType.IceZone:
                    return new Color(0.55f, 0.73f, 0.86f, 0.45f);
                case RuntimeMapElementType.BreakableWall:
                    return new Color(0.4f, 0.24f, 0.08f, 0.92f);
                default:
                    return new Color(0f, 0f, 0f, 0.35f);
            }
        }

        private void UpdateLabelText()
        {
            if (label == null)
            {
                return;
            }

            switch (definition.Type)
            {
                case RuntimeMapElementType.Pillar:
                    label.text = "P";
                    break;
                case RuntimeMapElementType.SpikePillar:
                    label.text = "SP";
                    break;
                case RuntimeMapElementType.Vortex:
                    label.text = "VX";
                    break;
                case RuntimeMapElementType.SpeedZone:
                    label.text = "UP";
                    break;
                case RuntimeMapElementType.BounceWall:
                    label.text = "BO";
                    break;
                case RuntimeMapElementType.BlackHole:
                    label.text = "BH";
                    break;
                case RuntimeMapElementType.SlowZone:
                    label.text = "DN";
                    break;
                case RuntimeMapElementType.IceZone:
                    label.text = "ICE";
                    break;
                case RuntimeMapElementType.BreakableWall:
                    label.text = $"B{Mathf.Max(0, 3 - breakableHits)}";
                    break;
            }
        }

        private void ConfigureCollider()
        {
            switch (definition.Type)
            {
                case RuntimeMapElementType.Pillar:
                case RuntimeMapElementType.SpikePillar:
                    gameObject.AddComponent<CircleCollider2D>();
                    AddBounceSurface(1f, 1.1f);
                    break;
                case RuntimeMapElementType.BlackHole:
                case RuntimeMapElementType.Vortex:
                    var circleTrigger = gameObject.AddComponent<CircleCollider2D>();
                    circleTrigger.isTrigger = true;
                    break;
                case RuntimeMapElementType.SpeedZone:
                case RuntimeMapElementType.SlowZone:
                case RuntimeMapElementType.IceZone:
                    var boxTrigger = gameObject.AddComponent<BoxCollider2D>();
                    boxTrigger.isTrigger = true;
                    break;
                case RuntimeMapElementType.BounceWall:
                case RuntimeMapElementType.BreakableWall:
                    gameObject.AddComponent<BoxCollider2D>();
                    AddBounceSurface(definition.Type == RuntimeMapElementType.BounceWall ? 1.22f : 1f, definition.Type == RuntimeMapElementType.BounceWall ? 1.45f : 1.05f);
                    break;
            }
        }

        private void AddBounceSurface(float multiplier, float minimumSpeed)
        {
            var surface = gameObject.AddComponent<BounceSurface>();
            surface.BounceMultiplier = multiplier;
            surface.MinimumBounceSpeed = minimumSpeed;
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            var actor = collision.rigidbody != null ? collision.rigidbody.GetComponent<BlockActor>() : null;
            if (actor == null || destroyed)
            {
                return;
            }

            switch (definition.Type)
            {
                case RuntimeMapElementType.SpikePillar:
                    actor.ApplyDamage(1, null);
                    controller.AddCombatEvent($"地图效果：尖刺柱子 -> {actor.Definition.DisplayName} -1HP");
                    break;
                case RuntimeMapElementType.BreakableWall:
                    breakableHits++;
                    if (breakableHits >= 3)
                    {
                        destroyed = true;
                        controller.AddCombatEvent("地图效果：可破坏墙已破碎");
                        Destroy(gameObject);
                    }
                    else
                    {
                        renderer.color = Color.Lerp(renderer.color, Color.white, 0.25f);
                        accentRenderer.color = Color.Lerp(accentRenderer.color, Color.white, 0.18f);
                        UpdateLabelText();
                        controller.AddCombatEvent($"地图效果：可破坏墙受击 {breakableHits}/3");
                    }
                    break;
                case RuntimeMapElementType.BounceWall:
                    actor.Body.velocity *= 1.18f;
                    controller.AddCombatEvent($"地图效果：弹力墙增强反弹");
                    break;
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            var actor = other.attachedRigidbody != null ? other.attachedRigidbody.GetComponent<BlockActor>() : null;
            if (actor == null || destroyed)
            {
                return;
            }

            switch (definition.Type)
            {
                case RuntimeMapElementType.BlackHole:
                    var actorId = actor.GetInstanceID();
                    if (blackHoleCooldownByActor.TryGetValue(actorId, out var readyAt) && readyAt > Time.time)
                    {
                        return;
                    }

                    blackHoleCooldownByActor[actorId] = Time.time + 0.8f;
                    var cachedVelocity = actor.Body.velocity;
                    actor.TeleportToSpawn(cachedVelocity);
                    controller.AddCombatEvent($"地图效果：黑洞 -> {actor.Definition.DisplayName} 返回起点");
                    break;
                case RuntimeMapElementType.IceZone:
                    actor.SetIceZoneActive(true);
                    break;
            }
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            var actor = other.attachedRigidbody != null ? other.attachedRigidbody.GetComponent<BlockActor>() : null;
            if (actor == null || destroyed)
            {
                return;
            }

            switch (definition.Type)
            {
                case RuntimeMapElementType.Vortex:
                    actor.RotateVelocity(definition.Clockwise ? -80f : 80f, 0.06f * definition.Strength);
                    break;
                case RuntimeMapElementType.SpeedZone:
                    actor.ScaleVelocity(definition.Strength);
                    break;
                case RuntimeMapElementType.SlowZone:
                    actor.ScaleVelocity(definition.Strength);
                    break;
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            var actor = other.attachedRigidbody != null ? other.attachedRigidbody.GetComponent<BlockActor>() : null;
            if (actor == null)
            {
                return;
            }

            if (definition.Type == RuntimeMapElementType.IceZone)
            {
                actor.SetIceZoneActive(false);
            }
        }
    }
}
