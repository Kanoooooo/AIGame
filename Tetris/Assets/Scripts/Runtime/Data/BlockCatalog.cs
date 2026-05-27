using System.Collections.Generic;

namespace AIGame.Tetris
{
    public sealed class BlockDefinition
    {
        public BlockDefinition(string id, string displayName, int attack, int health, float maxLaunchForce, string effectSummary, params string[] patternRows)
        {
            Id = id;
            DisplayName = displayName;
            Attack = attack;
            Health = health;
            MaxLaunchForce = maxLaunchForce;
            EffectSummary = effectSummary;
            PatternRows = patternRows;
            VisualColor = ResolveVisualColor(id);
        }

        public string Id { get; }

        public string DisplayName { get; }

        public int Attack { get; }

        public int Health { get; }

        public float MaxLaunchForce { get; }

        public string EffectSummary { get; }

        public IReadOnlyList<string> PatternRows { get; }

        public UnityEngine.Color VisualColor { get; }

        private static UnityEngine.Color ResolveVisualColor(string id)
        {
            switch (id)
            {
                case "spear":
                    return new UnityEngine.Color(0.38f, 0.88f, 0.97f);
                case "fortress":
                    return new UnityEngine.Color(0.95f, 0.79f, 0.37f);
                case "node":
                    return new UnityEngine.Color(0.65f, 0.76f, 1f);
                case "spiral":
                    return new UnityEngine.Color(0.56f, 1f, 0.69f);
                case "hammer":
                    return new UnityEngine.Color(1f, 0.55f, 0.35f);
                case "grail":
                    return new UnityEngine.Color(0.78f, 0.67f, 1f);
                case "cross":
                    return new UnityEngine.Color(1f, 0.92f, 0.47f);
                case "flow":
                    return new UnityEngine.Color(0.99f, 0.49f, 0.73f);
                case "crown":
                    return new UnityEngine.Color(1f, 0.63f, 0.86f);
                default:
                    return UnityEngine.Color.white;
            }
        }
    }

    public static class BlockCatalog
    {
        private static readonly IReadOnlyList<BlockDefinition> AllBlocks = new List<BlockDefinition>
        {
            new BlockDefinition("spear", "长矛", 8, 10, 11f, "连续命中递减伤害", "###"),
            new BlockDefinition("fortress", "堡垒", 4, 20, 6f, "撞友方后按自身当前血量回血", "##", "##"),
            new BlockDefinition("node", "节点", 5, 14, 8f, "命中敌方后攻击 -1", "###", ".#."),
            new BlockDefinition("spiral", "回旋", 6, 12, 10f, "命中敌方后下次行动前掉 1 血", ".##", "##."),
            new BlockDefinition("hammer", "重锤", 9, 16, 7f, "撞友方后攻击 +1", "#..", "###"),
            new BlockDefinition("grail", "圣杯", 4, 14, 7f, "撞友方后血量 +1", "#.#", "###"),
            new BlockDefinition("cross", "十字", 4, 15, 8f, "撞友方后本回合免疫引流封锁", ".#.", "###", ".#."),
            new BlockDefinition("flow", "引流", 5, 13, 9f, "命中敌方后封锁连携到其下回合结束", "#.#", ".#.", ".#."),
            new BlockDefinition("crown", "王冠", 5, 16, 8f, "撞友方后攻击 +1、血量 +2", ".#.", "###", "#.#")
        };

        public static IReadOnlyList<BlockDefinition> GetAll()
        {
            return AllBlocks;
        }

        public static BlockDefinition GetById(string id)
        {
            for (var i = 0; i < AllBlocks.Count; i++)
            {
                if (AllBlocks[i].Id == id)
                {
                    return AllBlocks[i];
                }
            }

            return null;
        }
    }
}
