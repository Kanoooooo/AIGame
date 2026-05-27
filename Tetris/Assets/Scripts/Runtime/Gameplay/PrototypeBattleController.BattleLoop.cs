using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace AIGame.Tetris
{
    public sealed partial class PrototypeBattleController
    {
        private void Update()
        {
            PruneCombatEvents();
            RefreshBlockVisualStates();
            SyncBlockDrag();

            if (FlowPhase != PrototypeFlowPhase.Battle)
            {
                return;
            }

            if (actionInProgress)
            {
                MonitorMotion();
                return;
            }

            if (GetEligibleBlocks(ActiveTeamIndex).Count == 0)
            {
                AdvanceTurnOrder();
                return;
            }

            if (ActiveTeamIndex == 0)
            {
                HandlePlayerInput();
                return;
            }

            if (!aiTurnQueued)
            {
                StartCoroutine(RunAiTurn());
            }
        }

        private void HandlePlayerInput()
        {
            var worldPoint = mainCamera.ScreenToWorldPoint(Input.mousePosition);
            var mousePosition = new Vector2(worldPoint.x, worldPoint.y);

            if (Input.GetMouseButtonDown(0))
            {
                selectedBlock = FindSelectablePlayerBlock(mousePosition);
            }

            if (selectedBlock == null)
            {
                aimLine.enabled = false;
                return;
            }

            UpdateAimLine(mousePosition);
            if (Input.GetMouseButtonUp(0))
            {
                TryLaunchSelectedBlock(mousePosition);
            }
        }

        private BlockActor FindSelectablePlayerBlock(Vector2 mousePosition)
        {
            return GetEligibleBlocks(0)
                .Where(block => Vector2.Distance((Vector2)block.transform.position, mousePosition) <= 0.85f)
                .OrderBy(block => Vector2.Distance((Vector2)block.transform.position, mousePosition))
                .FirstOrDefault();
        }

        private void UpdateAimLine(Vector2 mousePosition)
        {
            var launchVector = (Vector2)selectedBlock.transform.position - mousePosition;
            var clampedLength = Mathf.Clamp(launchVector.magnitude, 0f, selectedBlock.MaxLaunchForce / 1.5f);
            var endPoint = (Vector2)selectedBlock.transform.position + launchVector.normalized * clampedLength;

            aimLine.enabled = true;
            aimLine.SetPosition(0, selectedBlock.transform.position);
            aimLine.SetPosition(1, endPoint);
        }

        private void TryLaunchSelectedBlock(Vector2 mousePosition)
        {
            if (!selectedBlock.ApplyActionStartEffects())
            {
                selectedBlock = null;
                aimLine.enabled = false;
                return;
            }

            var launchVector = (Vector2)selectedBlock.transform.position - mousePosition;
            var launchStrength = Mathf.Clamp(launchVector.magnitude * launchForceSensitivity, 0f, selectedBlock.MaxLaunchForce * launchForceCapMultiplier);
            if (launchStrength < 1.2f)
            {
                selectedBlock = null;
                aimLine.enabled = false;
                return;
            }

            currentActionBlock = selectedBlock;
            currentActionEnemyHitCount = 0;
            currentActionHitCountsByActor.Clear();
            processedFriendlyPairsThisAction.Clear();
            selectedBlock.HasActedThisRound = true;
            selectedBlock.Launch(launchVector.normalized * launchStrength);
            selectedBlock = null;
            aimLine.enabled = false;
            actionInProgress = true;
        }

        private IEnumerator RunAiTurn()
        {
            aiTurnQueued = true;
            yield return new WaitForSeconds(0.65f);

            if (FlowPhase != PrototypeFlowPhase.Battle || actionInProgress || ActiveTeamIndex != 1)
            {
                aiTurnQueued = false;
                yield break;
            }

            var candidates = GetEligibleBlocks(1);
            if (candidates.Count == 0)
            {
                aiTurnQueued = false;
                AdvanceTurnOrder();
                yield break;
            }

            var actingBlock = candidates[Random.Range(0, candidates.Count)];
            if (!actingBlock.ApplyActionStartEffects())
            {
                aiTurnQueued = false;
                AdvanceTurnOrder();
                yield break;
            }

            var target = GetNearestLivingEnemy(actingBlock);
            var direction = ((Vector2)target.transform.position - (Vector2)actingBlock.transform.position).normalized;
            direction = (direction + Random.insideUnitCircle * 0.16f).normalized;
            var magnitude = Mathf.Clamp(Vector2.Distance((Vector2)actingBlock.transform.position, (Vector2)target.transform.position) * (launchForceSensitivity * 0.4f), 10f, actingBlock.MaxLaunchForce * launchForceCapMultiplier);

            currentActionBlock = actingBlock;
            currentActionEnemyHitCount = 0;
            currentActionHitCountsByActor.Clear();
            processedFriendlyPairsThisAction.Clear();
            actingBlock.HasActedThisRound = true;
            actingBlock.Launch(direction * magnitude);
            actionInProgress = true;
            stationaryTimer = 0f;
            aiTurnQueued = false;
        }

        private void MonitorMotion()
        {
            var livingBlocks = teams.SelectMany(team => team).Where(block => block.IsAlive).ToList();
            var allStopped = livingBlocks.All(block => block.CurrentSpeed <= 0.14f);
            stationaryTimer = allStopped ? stationaryTimer + Time.deltaTime : 0f;
            if (stationaryTimer < 0.12f)
            {
                return;
            }

            foreach (var block in livingBlocks)
            {
                block.StopMotion();
            }

            actionInProgress = false;
            stationaryTimer = 0f;
            currentActionBlock = null;
            currentActionEnemyHitCount = 0;
            currentActionHitCountsByActor.Clear();
            processedFriendlyPairsThisAction.Clear();
            if (!CheckRoundEnd())
            {
                AdvanceTurnOrder();
            }
        }

        private void AdvanceTurnOrder()
        {
            var opponentIndex = 1 - ActiveTeamIndex;
            if (GetEligibleBlocks(opponentIndex).Count > 0)
            {
                // 对方还有可行动方块，切换到对方
                ActiveTeamIndex = opponentIndex;
                return;
            }

            // 对方没有可行动方块（全部已行动或已死亡），直接结束本回合进入下一回合
            // 不允许当前方连续行动多次
            StartNextTurn();
        }

        private void StartNextTurn()
        {
            TurnNumber++;
            OpeningTeamIndex = 1 - OpeningTeamIndex;
            ActiveTeamIndex = OpeningTeamIndex;
            foreach (var block in teams.SelectMany(team => team).Where(block => block.IsAlive))
            {
                block.HasActedThisRound = false;
            }
        }

        private bool CheckRoundEnd()
        {
            var playerAlive = teams[0].Any(block => block.IsAlive);
            var aiAlive = teams[1].Any(block => block.IsAlive);
            if (playerAlive && aiAlive)
            {
                return false;
            }

            var winnerTeamIndex = playerAlive ? 0 : 1;
            var roundLabel = $"第 {PlayerWins + AiWins + 1} 局 {(winnerTeamIndex == 0 ? "玩家" : "AI")}胜";
            if (winnerTeamIndex == 0)
            {
                PlayerWins++;
            }
            else
            {
                AiWins++;
            }

            roundHistory.Add(roundLabel);
            lastRoundResultText = $"第 {PlayerWins + AiWins} 局：{(winnerTeamIndex == 0 ? "玩家" : "AI")} 获胜。";
            selectedBlock = null;
            currentActionBlock = null;
            currentActionEnemyHitCount = 0;
            currentActionHitCountsByActor.Clear();
            processedFriendlyPairsThisAction.Clear();
            aimLine.enabled = false;
            FlowPhase = PlayerWins >= 3 || AiWins >= 3 ? PrototypeFlowPhase.MatchResult : PrototypeFlowPhase.RoundResult;
            if (FlowPhase == PrototypeFlowPhase.MatchResult)
            {
                matchResultText = $"整场胜者：{(PlayerWins >= 3 ? "玩家" : "AI")}\n对局历史：{string.Join(" / ", roundHistory)}";
            }

            return true;
        }

        private List<BlockActor> GetEligibleBlocks(int teamIndex)
        {
            return teams[teamIndex].Where(block => block.IsAlive && !block.HasActedThisRound).ToList();
        }

        private BlockActor GetNearestLivingEnemy(BlockActor source)
        {
            return teams[1 - source.TeamIndex]
                .Where(block => block.IsAlive)
                .OrderBy(block => Vector2.Distance((Vector2)block.transform.position, (Vector2)source.transform.position))
                .First();
        }

        private void PreparePhysics()
        {
            blockMaterial = new PhysicsMaterial2D("PrototypeBlockMaterial")
            {
                bounciness = 1f,
                friction = 0f
            };
            // 默认值 1.0 会导致低速碰撞不反弹，降到极低值确保任何速度都正确弹开
            Physics2D.velocityThreshold = 0.01f;
            Physics2D.queriesStartInColliders = false;
        }

        private void CreateAimLine()
        {
            var lineObject = new GameObject("AimLine");
            lineObject.transform.SetParent(transform, false);
            aimLine = lineObject.AddComponent<LineRenderer>();
            aimLine.positionCount = 2;
            aimLine.startWidth = 0.08f;
            aimLine.endWidth = 0.02f;
            aimLine.material = new Material(Shader.Find("Sprites/Default"));
            aimLine.startColor = new Color(0.91f, 0.9f, 0.36f, 0.95f);
            aimLine.endColor = new Color(1f, 0.45f, 0.18f, 0.25f);
            aimLine.sortingOrder = 30;
            aimLine.enabled = false;
        }

        private void CleanupRoundObjects()
        {
            if (arenaRoot != null)
            {
                arenaRoot.gameObject.SetActive(false);
                Destroy(arenaRoot.gameObject);
                arenaRoot = null;
            }

            foreach (var block in teams.SelectMany(team => team).Where(block => block != null).ToList())
            {
                block.gameObject.SetActive(false);
                Destroy(block.gameObject);
            }

            teams[0].Clear();
            teams[1].Clear();
        }

        private void DisableSceneLights()
        {
            foreach (var lightSource in FindObjectsOfType<Light>())
            {
                lightSource.enabled = false;
            }
        }

        private long GetPairKey(BlockActor a, BlockActor b)
        {
            var first = Mathf.Min(a.GetInstanceID(), b.GetInstanceID());
            var second = Mathf.Max(a.GetInstanceID(), b.GetInstanceID());
            return ((long)first << 32) ^ (uint)second;
        }

        private void SyncBlockDrag()
        {
            for (var t = 0; t < teams.Length; t++)
            {
                for (var i = 0; i < teams[t].Count; i++)
                {
                    var block = teams[t][i];
                    if (block != null && block.IsAlive)
                    {
                        block.SyncDrag();
                    }
                }
            }
        }
    }
}
