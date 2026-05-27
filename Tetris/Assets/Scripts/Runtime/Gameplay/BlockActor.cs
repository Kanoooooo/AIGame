using UnityEngine;

namespace AIGame.Tetris
{
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public sealed class BlockActor : MonoBehaviour
    {
        private const float ColliderRadius = 0.55f;

        private PrototypeBattleController controller;
        private Rigidbody2D body;
        private CircleCollider2D hitCollider;
        private SpriteRenderer baseDiscRenderer;
        private SpriteRenderer patternShadowRenderer;
        private SpriteRenderer patternRenderer;
        private TextMesh attackLabel;
        private TextMesh healthLabel;
        private TextMesh statusLabel;
        private Vector2 spawnPosition;
        private int pendingSelfDamageOnNextAction;
        private int synergySuppressedUntilTurn;
        private int flowImmunityTurn = -1;
        private int iceZoneContactCount;
        private Color baseDiscColor;
        private Color patternColor;
        private Color shadowColor;
        private float flashUntilTime;
        private Color flashColor;
        private TrailRenderer trail;

        public BlockDefinition Definition { get; private set; }

        public int TeamIndex { get; private set; }

        public int Attack { get; private set; }

        public int Health { get; private set; }

        public int DamageDealt { get; private set; }

        public bool IsAlive { get; private set; } = true;

        public bool HasActedThisRound { get; set; }

        public float MaxLaunchForce => Definition.MaxLaunchForce;

        public float CurrentSpeed => body.velocity.magnitude;

        public Rigidbody2D Body => body;

        public bool CanTriggerSynergy(int currentTurnNumber)
        {
            return IsAlive && currentTurnNumber > synergySuppressedUntilTurn;
        }

        public void Initialize(PrototypeBattleController owner, BlockDefinition definition, int teamIndex, Color teamColor, Vector2 startPosition, PhysicsMaterial2D physicsMaterial)
        {
            controller = owner;
            Definition = definition;
            TeamIndex = teamIndex;
            Attack = definition.Attack;
            Health = definition.Health;
            spawnPosition = startPosition;
            transform.position = startPosition;
            name = $"{definition.DisplayName}_{teamIndex}_{startPosition.y:F1}";
            baseDiscColor = teamColor;
            patternColor = definition.VisualColor;
            shadowColor = new Color(0f, 0f, 0f, 0.42f);

            body = GetComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.drag = owner.BlockDrag;
            body.angularDrag = owner.BlockDrag * 1.8f;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.freezeRotation = true;

            hitCollider = GetComponent<CircleCollider2D>();
            hitCollider.radius = ColliderRadius;
            hitCollider.sharedMaterial = physicsMaterial;

            BuildVisuals(teamColor);
            UpdateStatLabels();
        }

        public void Launch(Vector2 impulse)
        {
            body.velocity = Vector2.zero;
            body.angularVelocity = 0f;
            body.AddForce(impulse, ForceMode2D.Impulse);
            flashUntilTime = Time.time + 0.12f;
            flashColor = new Color(1f, 0.95f, 0.52f, 1f);
            if (trail != null)
            {
                trail.Clear();
                trail.emitting = true;
            }
        }

        public void StopMotion()
        {
            body.velocity = Vector2.zero;
            body.angularVelocity = 0f;
            if (trail != null)
            {
                trail.emitting = false;
            }
        }

        public void ApplySurfaceBounce(BounceSurface surface, Vector2 contactNormal)
        {
            if (!IsAlive)
            {
                return;
            }

            var velocity = body.velocity;
            var currentSpeed = velocity.magnitude;
            if (currentSpeed < 0.01f)
            {
                return;
            }

            // 检查速度方向是否朝向墙面（点积 < 0 说明正在撞入墙面）
            // 如果已经在远离墙面则不处理，避免重复反射
            var dot = Vector2.Dot(velocity, contactNormal);
            if (dot >= 0f)
            {
                return;
            }

            // 用碰撞法线做镜面反射，确保任何速度下都正确弹开
            var reflected = Vector2.Reflect(velocity, contactNormal);
            var targetSpeed = currentSpeed * surface.BounceMultiplier;
            body.velocity = reflected.normalized * targetSpeed;
        }

        public void ScaleVelocity(float multiplier)
        {
            if (!IsAlive || body.velocity.sqrMagnitude <= 0.0025f)
            {
                return;
            }

            body.velocity *= multiplier;
        }

        public void RotateVelocity(float degreesPerTick, float strength)
        {
            if (!IsAlive || body.velocity.sqrMagnitude <= 0.0025f)
            {
                return;
            }

            var rotated = Quaternion.Euler(0f, 0f, degreesPerTick * strength) * body.velocity;
            body.velocity = Vector2.Lerp(body.velocity, rotated, strength);
        }

        public void TeleportToSpawn(Vector2 preserveVelocity)
        {
            if (!IsAlive)
            {
                return;
            }

            body.position = spawnPosition;
            transform.position = spawnPosition;
            body.velocity = preserveVelocity;
        }

        public void SyncDrag()
        {
            if (body == null || controller == null)
            {
                return;
            }

            var baseDrag = controller.BlockDrag;
            body.drag = iceZoneContactCount > 0 ? baseDrag * 0.4f : baseDrag;
            body.angularDrag = iceZoneContactCount > 0 ? baseDrag * 0.7f : baseDrag * 1.8f;
        }

        public void SetIceZoneActive(bool isActive)
        {
            iceZoneContactCount += isActive ? 1 : -1;
            iceZoneContactCount = Mathf.Max(0, iceZoneContactCount);
            SyncDrag();
        }

        public bool ApplyActionStartEffects()
        {
            if (!IsAlive)
            {
                return false;
            }

            if (pendingSelfDamageOnNextAction > 0)
            {
                var damage = pendingSelfDamageOnNextAction;
                pendingSelfDamageOnNextAction = 0;
                ApplyDamage(damage, null);
                controller.AddCombatEvent($"{Definition.DisplayName} 持续效果：行动前 -{damage}HP");
            }

            return IsAlive;
        }

        public void RefreshVisualState(int currentTurnNumber, bool isCurrentActionBlock, bool canActNow)
        {
            if (!IsAlive)
            {
                return;
            }

            var displayDiscColor = baseDiscColor;
            var displayPatternColor = patternColor;
            var displayShadowColor = shadowColor;
            if (Time.time < flashUntilTime)
            {
                displayDiscColor = Color.Lerp(displayDiscColor, flashColor, 0.45f);
                displayPatternColor = Color.Lerp(displayPatternColor, Color.white, 0.35f);
            }
            else if (isCurrentActionBlock)
            {
                displayDiscColor = Color.Lerp(displayDiscColor, Color.white, 0.24f);
            }
            else if (canActNow)
            {
                displayDiscColor = Color.Lerp(displayDiscColor, Color.white, 0.12f);
            }

            baseDiscRenderer.color = displayDiscColor;
            patternRenderer.color = displayPatternColor;
            patternShadowRenderer.color = displayShadowColor;
            statusLabel.text = BuildStatusText(currentTurnNumber, isCurrentActionBlock, canActNow);
        }

        public void ApplyDamage(int amount, BlockActor source)
        {
            if (!IsAlive)
            {
                return;
            }

            var finalDamage = Mathf.Max(1, amount);
            Health -= finalDamage;
            if (source != null)
            {
                source.DamageDealt += finalDamage;
            }

            flashUntilTime = Time.time + 0.18f;
            flashColor = new Color(1f, 0.38f, 0.38f, 1f);
            BattleVfx.SpawnDamageText(transform.position, finalDamage);

            UpdateStatLabels();
            if (Health <= 0)
            {
                Eliminate();
            }
        }

        public void Heal(int amount)
        {
            if (!IsAlive || amount <= 0)
            {
                return;
            }

            Health += amount;
            flashUntilTime = Time.time + 0.15f;
            flashColor = new Color(0.46f, 1f, 0.55f, 1f);
            BattleVfx.SpawnHealText(transform.position, amount);
            UpdateStatLabels();
        }

        public void ModifyAttack(int delta)
        {
            if (!IsAlive || delta == 0)
            {
                return;
            }

            var oldAttack = Attack;
            Attack = Mathf.Max(1, Attack + delta);
            var actualDelta = Attack - oldAttack;
            flashUntilTime = Time.time + 0.15f;
            flashColor = delta > 0 ? new Color(1f, 0.84f, 0.36f, 1f) : new Color(0.7f, 0.8f, 1f, 1f);
            if (actualDelta != 0)
            {
                BattleVfx.SpawnAttackChangeText(transform.position, actualDelta);
            }
            UpdateStatLabels();
        }

        public void AddPendingSelfDamage(int amount)
        {
            if (!IsAlive || amount <= 0)
            {
                return;
            }

            pendingSelfDamageOnNextAction += amount;
        }

        public void GrantFlowImmunityForTurn(int currentTurnNumber)
        {
            flowImmunityTurn = currentTurnNumber;
        }

        public void TryApplySynergySuppression(int currentTurnNumber)
        {
            if (flowImmunityTurn == currentTurnNumber)
            {
                return;
            }

            synergySuppressedUntilTurn = Mathf.Max(synergySuppressedUntilTurn, currentTurnNumber + 1);
        }

        private void BuildVisuals(Color teamColor)
        {
            baseDiscRenderer = CreateSpriteChild("BaseDisc", RuntimeSpriteFactory.GetCircleSprite(), teamColor, Vector3.zero, new Vector3(1.12f, 1.12f, 1f), 10);
            patternShadowRenderer = CreateSpriteChild("PieceShadow", RuntimeSpriteFactory.GetPatternSprite(Definition.PatternRows), shadowColor, new Vector3(0.03f, -0.03f, 0f), new Vector3(0.78f, 0.78f, 1f), 11);
            patternRenderer = CreateSpriteChild("PieceVisual", RuntimeSpriteFactory.GetPatternSprite(Definition.PatternRows), patternColor, new Vector3(0f, 0.04f, 0f), new Vector3(0.72f, 0.72f, 1f), 12);
            attackLabel = CreateLabel("AttackText", new Vector3(-0.34f, -0.95f, 0f), Color.yellow);
            healthLabel = CreateLabel("HealthText", new Vector3(0.34f, -0.95f, 0f), new Color(0.36f, 1f, 0.61f));
            statusLabel = CreateLabel("StatusText", new Vector3(0f, 0.97f, 0f), new Color(0.94f, 0.94f, 0.94f, 1f));
            statusLabel.characterSize = 0.05f;
            statusLabel.fontSize = 42;

            // 拖尾效果
            var trailGo = new GameObject("Trail");
            trailGo.transform.SetParent(transform, false);
            trail = trailGo.AddComponent<TrailRenderer>();
            trail.material = new Material(Shader.Find("Sprites/Default"));
            trail.startWidth = 0.45f;
            trail.endWidth = 0f;
            trail.time = 0.25f;
            trail.minVertexDistance = 0.05f;
            var trailColor = new Color(teamColor.r, teamColor.g, teamColor.b, 0.6f);
            trail.startColor = trailColor;
            trail.endColor = new Color(trailColor.r, trailColor.g, trailColor.b, 0f);
            trail.sortingOrder = 5;
            trail.emitting = false;
        }

        private SpriteRenderer CreateSpriteChild(string childName, Sprite sprite, Color color, Vector3 localPosition, Vector3 localScale, int sortingOrder)
        {
            var child = new GameObject(childName);
            child.transform.SetParent(transform, false);
            child.transform.localPosition = localPosition;
            child.transform.localScale = localScale;

            var renderer = child.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingOrder = sortingOrder;
            return renderer;
        }

        private TextMesh CreateLabel(string childName, Vector3 localPosition, Color color)
        {
            var child = new GameObject(childName);
            child.transform.SetParent(transform, false);
            child.transform.localPosition = localPosition;

            var label = child.AddComponent<TextMesh>();
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            label.characterSize = 0.08f;
            label.fontSize = 52;
            label.color = color;

            var renderer = child.GetComponent<MeshRenderer>();
            renderer.sortingOrder = 12;
            return label;
        }

        private void UpdateStatLabels()
        {
            attackLabel.text = Attack.ToString();
            healthLabel.text = Mathf.Max(Health, 0).ToString();
        }

        private string BuildStatusText(int currentTurnNumber, bool isCurrentActionBlock, bool canActNow)
        {
            var status = string.Empty;
            if (isCurrentActionBlock)
            {
                status += "ACT ";
            }
            else if (canActNow)
            {
                status += "RDY ";
            }

            if (pendingSelfDamageOnNextAction > 0)
            {
                status += "DOT ";
            }

            if (currentTurnNumber <= synergySuppressedUntilTurn)
            {
                status += "LOCK ";
            }

            if (flowImmunityTurn == currentTurnNumber)
            {
                status += "SAFE ";
            }

            return status.TrimEnd();
        }

        private void Eliminate()
        {
            IsAlive = false;
            HasActedThisRound = true;
            body.simulated = false;
            hitCollider.enabled = false;
            baseDiscRenderer.color *= new Color(0.4f, 0.4f, 0.4f, 0.7f);
            patternShadowRenderer.color = new Color(0f, 0f, 0f, 0.18f);
            patternRenderer.color = new Color(0.25f, 0.25f, 0.25f, 0.7f);
            attackLabel.color = new Color(0.5f, 0.5f, 0.5f, 1f);
            healthLabel.color = new Color(0.5f, 0.5f, 0.5f, 1f);
            UpdateStatLabels();
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            var bounceSurface = collision.collider.GetComponent<BounceSurface>();
            if (bounceSurface != null && collision.contactCount > 0)
            {
                ApplySurfaceBounce(bounceSurface, collision.GetContact(0).normal);
                // 墙壁碰撞火花（速度足够时才显示）
                if (body.velocity.magnitude > 1.5f)
                {
                    BattleVfx.SpawnWallHitSpark(collision.GetContact(0).point);
                }
            }

            controller.HandleBlockCollision(this, collision);
        }
    }
}
