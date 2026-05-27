using UnityEngine;

namespace AIGame.Tetris
{
    /// <summary>
    /// 战斗视觉反馈工具：飘字、命中爆点、连携提示。
    /// 所有效果均为纯代码驱动，不依赖外部资源。
    /// </summary>
    public static class BattleVfx
    {
        // ------------------------------------------------------------------
        //  1. 飘字（伤害 / 治疗 / 攻击变化）
        // ------------------------------------------------------------------

        /// <summary>在世界坐标 position 生成一段向上飘动并淡出的文字。</summary>
        public static void SpawnFloatingText(Vector3 position, string text, Color color, float scale = 1f)
        {
            var go = new GameObject("FloatingText");
            go.transform.position = position + new Vector3(Random.Range(-0.15f, 0.15f), 0.35f, 0f);

            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.color = color;
            tm.characterSize = 0.12f * scale;
            tm.fontSize = 48;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;

            var mr = go.GetComponent<MeshRenderer>();
            mr.sortingOrder = 100;

            go.AddComponent<FloatingTextAnimation>();
        }

        /// <summary>掉血飘字（红色，向上偏移）。</summary>
        public static void SpawnDamageText(Vector3 position, int amount)
        {
            SpawnFloatingText(position, $"-{amount}", new Color(1f, 0.3f, 0.25f, 1f), 1.2f);
        }

        /// <summary>治疗飘字（绿色）。</summary>
        public static void SpawnHealText(Vector3 position, int amount)
        {
            SpawnFloatingText(position, $"+{amount}", new Color(0.3f, 1f, 0.5f, 1f));
        }

        /// <summary>攻击力变化飘字。</summary>
        public static void SpawnAttackChangeText(Vector3 position, int delta)
        {
            var text = delta > 0 ? $"ATK+{delta}" : $"ATK{delta}";
            var color = delta > 0 ? new Color(1f, 0.85f, 0.3f, 1f) : new Color(0.6f, 0.75f, 1f, 1f);
            SpawnFloatingText(position, text, color);
        }

        // ------------------------------------------------------------------
        //  2. 命中爆点（碰撞点短促闪光圆环）
        // ------------------------------------------------------------------

        /// <summary>在碰撞点生成一个短促扩散并淡出的爆点效果。</summary>
        public static void SpawnImpactBurst(Vector3 position, Color color)
        {
            var go = new GameObject("ImpactBurst");
            go.transform.position = position;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = RuntimeSpriteFactory.GetCircleSprite();
            sr.color = color;
            sr.sortingOrder = 50;
            go.transform.localScale = new Vector3(0.3f, 0.3f, 1f);

            go.AddComponent<ImpactBurstAnimation>();
        }

        /// <summary>敌方命中爆点（橙红色）。</summary>
        public static void SpawnEnemyHitBurst(Vector3 position)
        {
            SpawnImpactBurst(position, new Color(1f, 0.55f, 0.2f, 0.95f));
        }

        /// <summary>墙壁碰撞火花（白色较小）。</summary>
        public static void SpawnWallHitSpark(Vector3 position)
        {
            SpawnImpactBurst(position, new Color(1f, 1f, 1f, 0.7f));
        }

        // ------------------------------------------------------------------
        //  3. 连携提示（两方块之间短暂连线 + 碰撞点符号）
        // ------------------------------------------------------------------

        /// <summary>在两个方块之间生成短暂的能量连线和中心提示文字。</summary>
        public static void SpawnSynergyLink(Vector3 posA, Vector3 posB, string label)
        {
            var go = new GameObject("SynergyLink");
            var midPoint = (posA + posB) * 0.5f;
            go.transform.position = midPoint;

            // 连线
            var lr = go.AddComponent<LineRenderer>();
            lr.positionCount = 2;
            lr.SetPosition(0, posA);
            lr.SetPosition(1, posB);
            lr.startWidth = 0.12f;
            lr.endWidth = 0.12f;
            lr.material = new Material(Shader.Find("Sprites/Default"));
            var linkColor = new Color(0.4f, 0.9f, 1f, 0.9f);
            lr.startColor = linkColor;
            lr.endColor = linkColor;
            lr.sortingOrder = 45;

            // 中心提示文字
            var textGo = new GameObject("SynergyLabel");
            textGo.transform.SetParent(go.transform, false);
            textGo.transform.position = midPoint + new Vector3(0f, 0.5f, 0f);
            var tm = textGo.AddComponent<TextMesh>();
            tm.text = label;
            tm.color = new Color(0.4f, 1f, 0.95f, 1f);
            tm.characterSize = 0.1f;
            tm.fontSize = 44;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            var mr = textGo.GetComponent<MeshRenderer>();
            mr.sortingOrder = 101;

            go.AddComponent<SynergyLinkAnimation>();
        }
    }

    // ======================================================================
    //  动画驱动组件（挂在临时 GameObject 上，播完自毁）
    // ======================================================================

    /// <summary>飘字动画：向上飘动 + 缩放弹出 + 淡出，播完自毁。</summary>
    public sealed class FloatingTextAnimation : MonoBehaviour
    {
        private const float Duration = 0.9f;
        private const float RiseSpeed = 1.8f;
        private float elapsed;
        private TextMesh textMesh;
        private Color startColor;
        private Vector3 startScale;

        private void Start()
        {
            textMesh = GetComponent<TextMesh>();
            startColor = textMesh.color;
            startScale = transform.localScale;
            // 初始放大弹出
            transform.localScale = startScale * 1.5f;
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            var t = elapsed / Duration;
            if (t >= 1f)
            {
                Destroy(gameObject);
                return;
            }

            // 向上飘动
            transform.position += new Vector3(0f, RiseSpeed * Time.deltaTime, 0f);

            // 缩放回弹：从 1.5x 快速回到 1x
            var scaleT = Mathf.Min(t * 3f, 1f);
            transform.localScale = Vector3.Lerp(startScale * 1.5f, startScale, scaleT);

            // 后半段淡出
            var alpha = t < 0.5f ? 1f : 1f - (t - 0.5f) * 2f;
            textMesh.color = new Color(startColor.r, startColor.g, startColor.b, alpha);
        }
    }

    /// <summary>爆点动画：快速扩大 + 淡出，播完自毁。</summary>
    public sealed class ImpactBurstAnimation : MonoBehaviour
    {
        private const float Duration = 0.25f;
        private float elapsed;
        private SpriteRenderer sr;
        private Color startColor;

        private void Start()
        {
            sr = GetComponent<SpriteRenderer>();
            startColor = sr.color;
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            var t = elapsed / Duration;
            if (t >= 1f)
            {
                Destroy(gameObject);
                return;
            }

            // 快速扩大
            var scale = Mathf.Lerp(0.3f, 1.6f, t);
            transform.localScale = new Vector3(scale, scale, 1f);

            // 淡出
            sr.color = new Color(startColor.r, startColor.g, startColor.b, startColor.a * (1f - t));
        }
    }

    /// <summary>连携连线动画：短暂显示后淡出自毁。</summary>
    public sealed class SynergyLinkAnimation : MonoBehaviour
    {
        private const float Duration = 0.7f;
        private float elapsed;
        private LineRenderer lr;
        private TextMesh label;
        private Color lineStartColor;
        private Color labelStartColor;

        private void Start()
        {
            lr = GetComponent<LineRenderer>();
            label = GetComponentInChildren<TextMesh>();
            lineStartColor = lr.startColor;
            labelStartColor = label != null ? label.color : Color.white;
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            var t = elapsed / Duration;
            if (t >= 1f)
            {
                Destroy(gameObject);
                return;
            }

            // 后半段淡出
            var alpha = t < 0.4f ? 1f : 1f - (t - 0.4f) / 0.6f;
            lr.startColor = new Color(lineStartColor.r, lineStartColor.g, lineStartColor.b, lineStartColor.a * alpha);
            lr.endColor = lr.startColor;

            if (label != null)
            {
                label.color = new Color(labelStartColor.r, labelStartColor.g, labelStartColor.b, labelStartColor.a * alpha);
            }

            // 连线轻微加粗后收回
            var width = Mathf.Lerp(0.12f, 0.04f, t);
            lr.startWidth = width;
            lr.endWidth = width;
        }
    }
}
