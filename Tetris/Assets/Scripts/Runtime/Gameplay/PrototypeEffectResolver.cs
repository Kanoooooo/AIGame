using System.Collections.Generic;

namespace AIGame.Tetris
{
    public static class PrototypeEffectResolver
    {
        public static int GetEnemyHitDamage(BlockActor attacker, int hitIndex)
        {
            if (attacker.Definition.Id != "spear")
            {
                return attacker.Attack;
            }

            switch (hitIndex)
            {
                case 1:
                    return attacker.Attack * 2;
                case 2:
                    return attacker.Attack;
                case 3:
                    return System.Math.Max(1, attacker.Attack / 2);
                default:
                    return 1;
            }
        }

        public static void ApplyEnemyHitEffect(PrototypeBattleController controller, BlockActor attacker, BlockActor target, int currentTurnNumber)
        {
            switch (attacker.Definition.Id)
            {
                case "node":
                    target.ModifyAttack(-1);
                    controller.AddCombatEvent($"{attacker.Definition.DisplayName} 触发：{target.Definition.DisplayName} 攻击 -1");
                    break;
                case "spiral":
                    target.AddPendingSelfDamage(1);
                    controller.AddCombatEvent($"{attacker.Definition.DisplayName} 触发：{target.Definition.DisplayName} 下次行动前 -1HP");
                    break;
                case "flow":
                    target.TryApplySynergySuppression(currentTurnNumber);
                    controller.AddCombatEvent($"{attacker.Definition.DisplayName} 触发：{target.Definition.DisplayName} 连携封锁");
                    break;
            }
        }

        public static void ApplyFriendlyCollisionEffect(PrototypeBattleController controller, BlockActor actionBlock, BlockActor ally, List<BlockActor> teamBlocks, int currentTurnNumber)
        {
            switch (actionBlock.Definition.Id)
            {
                case "fortress":
                    ally.Heal(actionBlock.Health);
                    controller.AddCombatEvent($"{actionBlock.Definition.DisplayName} 触发：{ally.Definition.DisplayName} +{actionBlock.Health}HP");
                    break;
                case "hammer":
                    ally.ModifyAttack(1);
                    controller.AddCombatEvent($"{actionBlock.Definition.DisplayName} 触发：{ally.Definition.DisplayName} 攻击 +1");
                    break;
                case "grail":
                    ally.Heal(1);
                    controller.AddCombatEvent($"{actionBlock.Definition.DisplayName} 触发：{ally.Definition.DisplayName} +1HP");
                    break;
                case "cross":
                    ally.GrantFlowImmunityForTurn(currentTurnNumber);
                    controller.AddCombatEvent($"{actionBlock.Definition.DisplayName} 触发：{ally.Definition.DisplayName} 本回合免疫封锁");
                    break;
                case "crown":
                    ally.ModifyAttack(1);
                    ally.Heal(2);
                    controller.AddCombatEvent($"{actionBlock.Definition.DisplayName} 触发：{ally.Definition.DisplayName} 攻击 +1 / HP +2");
                    break;
            }

            ApplySynergy(controller, actionBlock, ally, teamBlocks, currentTurnNumber);
        }

        private static void ApplySynergy(PrototypeBattleController controller, BlockActor first, BlockActor second, List<BlockActor> teamBlocks, int currentTurnNumber)
        {
            if (!first.CanTriggerSynergy(currentTurnNumber) || !second.CanTriggerSynergy(currentTurnNumber))
            {
                return;
            }

            if (MatchPair(first, second, "node", "grail"))
            {
                foreach (var block in teamBlocks)
                {
                    if (block.IsAlive)
                    {
                        block.Heal(block.Health);
                    }
                }

                controller.AddCombatEvent("固定连携：节点 + 圣杯，全队血量翻倍");
                BattleVfx.SpawnSynergyLink(first.transform.position, second.transform.position, "HP x2");

                return;
            }

            if (MatchPair(first, second, "spiral", "hammer"))
            {
                foreach (var block in teamBlocks)
                {
                    if (block.IsAlive)
                    {
                        block.ModifyAttack(block.Attack);
                    }
                }

                controller.AddCombatEvent("固定连携：回旋 + 重锤，全队攻击力翻倍");
                BattleVfx.SpawnSynergyLink(first.transform.position, second.transform.position, "ATK x2");

                return;
            }

            if (MatchWithGroup(first, second, "spear", "node", "spiral", "hammer", "grail"))
            {
                first.ModifyAttack(5);
                second.ModifyAttack(5);
                controller.AddCombatEvent($"固定连携：长矛组，{first.Definition.DisplayName} / {second.Definition.DisplayName} 攻击各 +5");
                BattleVfx.SpawnSynergyLink(first.transform.position, second.transform.position, "ATK +5");
                return;
            }

            if (MatchWithGroup(first, second, "fortress", "node", "spiral", "hammer", "grail"))
            {
                first.Heal(10);
                second.Heal(10);
                controller.AddCombatEvent($"固定连携：堡垒组，{first.Definition.DisplayName} / {second.Definition.DisplayName} HP 各 +10");
                BattleVfx.SpawnSynergyLink(first.transform.position, second.transform.position, "HP +10");
            }
        }

        private static bool MatchPair(BlockActor first, BlockActor second, string idA, string idB)
        {
            return (first.Definition.Id == idA && second.Definition.Id == idB)
                || (first.Definition.Id == idB && second.Definition.Id == idA);
        }

        private static bool MatchWithGroup(BlockActor first, BlockActor second, string specialId, params string[] groupIds)
        {
            if (first.Definition.Id == specialId)
            {
                for (var i = 0; i < groupIds.Length; i++)
                {
                    if (second.Definition.Id == groupIds[i])
                    {
                        return true;
                    }
                }
            }

            if (second.Definition.Id == specialId)
            {
                for (var i = 0; i < groupIds.Length; i++)
                {
                    if (first.Definition.Id == groupIds[i])
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
}
