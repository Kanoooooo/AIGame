using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace AIGame.Tetris
{
    public sealed partial class PrototypeBattleController : MonoBehaviour
    {
        private const string GuideSeenPrefsKey = "PrototypeGuideSeen";

        [Header("运行时调参 —— 在 Inspector 中修改后立即生效")]
        [Tooltip("发射力灵敏度：鼠标拖拽距离乘以此值得到发射力大小")]
        [SerializeField] private float launchForceSensitivity = 9f;
        [Tooltip("发射力上限倍率：最终力度不超过方块 MaxLaunchForce × 此值")]
        [SerializeField] private float launchForceCapMultiplier = 4f;
        [Tooltip("方块线性阻力：越大停得越快，越小滑得越远")]
        [SerializeField] private float blockDrag = 1.4f;

        public float LaunchForceSensitivity => launchForceSensitivity;
        public float LaunchForceCapMultiplier => launchForceCapMultiplier;
        public float BlockDrag => blockDrag;

        private sealed class CombatEventEntry
        {
            public string Message;
            public float ExpireAt;
        }

        private readonly List<BlockActor>[] teams = { new List<BlockActor>(), new List<BlockActor>() };
        private readonly HashSet<long> processedCollisionPairs = new HashSet<long>();
        private readonly HashSet<long> processedFriendlyPairsThisAction = new HashSet<long>();
        private readonly Dictionary<int, int> currentActionHitCountsByActor = new Dictionary<int, int>();
        private readonly List<BlockDefinition> playerSelectedLineup = new List<BlockDefinition>();
        private readonly List<BlockDefinition> aiSelectedLineup = new List<BlockDefinition>();
        private readonly List<CombatEventEntry> combatEvents = new List<CombatEventEntry>();
        private readonly List<string> roundHistory = new List<string>();

        private Camera mainCamera;
        private PhysicsMaterial2D blockMaterial;
        private LineRenderer aimLine;
        private Transform arenaRoot;
        private BlockActor selectedBlock;
        private BlockActor currentActionBlock;
        private int currentActionEnemyHitCount;
        private bool actionInProgress;
        private bool aiTurnQueued;
        private int collisionFrame = -1;
        private float stationaryTimer;
        private int selectedFirstTeamIndex = -1;
        private bool hasShownGuideInSession;
        private string setupSummary = string.Empty;
        private string lastRoundResultText = string.Empty;
        private string matchResultText = string.Empty;
        private string lobbySummary = string.Empty;
        private string guideSummary = string.Empty;
        private string currentModeLabel = "单人原型";

        public PrototypeFlowPhase FlowPhase { get; private set; }

        public PlayerDecisionType CurrentPlayerDecision { get; private set; }

        public PrototypeMapDefinition SelectedMap { get; private set; }

        public int PriorityOwnerTeamIndex { get; private set; }

        public int OpeningTeamIndex { get; private set; }

        public int ActiveTeamIndex { get; private set; }

        public int TurnNumber { get; private set; } = 1;

        public int PlayerWins { get; private set; }

        public int AiWins { get; private set; }

        public int RoundNumber => Mathf.Min(PlayerWins + AiWins + 1, 5);

        public string SetupSummary => setupSummary;

        public string LastRoundResultText => lastRoundResultText;

        public string MatchResultText => matchResultText;

        public IReadOnlyList<string> RoundHistory => roundHistory;

        public string LobbySummary => lobbySummary;

        public string GuideSummary => guideSummary;

        public string CurrentModeLabel => currentModeLabel;

        public IReadOnlyList<string> CombatEventMessages
        {
            get
            {
                var messages = new string[combatEvents.Count];
                for (var i = 0; i < combatEvents.Count; i++)
                {
                    messages[i] = combatEvents[i].Message;
                }

                return messages;
            }
        }

        public IReadOnlyList<BlockDefinition> PlayerSelectedLineup => playerSelectedLineup;

        public IReadOnlyList<BlockDefinition> AiSelectedLineup => aiSelectedLineup;

        private void Start()
        {
            mainCamera = Camera.main != null ? Camera.main : new GameObject("Main Camera").AddComponent<Camera>();
            ArenaBuilder.ConfigureCamera(mainCamera);
            DisableSceneLights();
            CreateAimLine();
            PreparePhysics();
            hasShownGuideInSession = PlayerPrefs.GetInt(GuideSeenPrefsKey, 0) == 1;
            EnterLobby();
        }

        public IEnumerable<BlockActor> GetTeamBlocks(int teamIndex)
        {
            return teams[teamIndex];
        }

        public IEnumerable<BlockActor> GetWinningTeamBlocks()
        {
            return PlayerWins > AiWins ? teams[0] : teams[1];
        }

        public IReadOnlyList<BlockDefinition> GetAllBlockDefinitions()
        {
            return BlockCatalog.GetAll();
        }

        public bool IsPlayerLineupSelected(string blockId)
        {
            for (var i = 0; i < playerSelectedLineup.Count; i++)
            {
                if (playerSelectedLineup[i].Id == blockId)
                {
                    return true;
                }
            }

            return false;
        }

        public void PlayerChoosePriorityCategory(bool chooseFirstTurn)
        {
            if (CurrentPlayerDecision != PlayerDecisionType.ChoosePriorityCategory)
            {
                return;
            }

            if (chooseFirstTurn)
            {
                CurrentPlayerDecision = PlayerDecisionType.ChooseFirstTurnForSelf;
                setupSummary = "你选择了“先后手”。请决定本局自己先手还是后手，AI 将获得地图选择权。";
                return;
            }

            CurrentPlayerDecision = PlayerDecisionType.ChooseMap;
            setupSummary = "你选择了“地图”。请从 10 张固定地图中选择 1 张，AI 将获得先后手选择权。";
        }

        public void PlayerChooseFirstTurnForSelf(bool playerGoesFirst)
        {
            if (CurrentPlayerDecision != PlayerDecisionType.ChooseFirstTurnForSelf)
            {
                return;
            }

            selectedFirstTeamIndex = playerGoesFirst ? 0 : 1;
            if (SelectedMap == null)
            {
                SelectedMap = PrototypeMapCatalog.GetRandom();
            }

            BeginLineupSelection();
        }

        public void PlayerChooseMap(string mapId)
        {
            if (CurrentPlayerDecision != PlayerDecisionType.ChooseMap)
            {
                return;
            }

            SelectedMap = PrototypeMapCatalog.GetById(mapId);
            if (selectedFirstTeamIndex < 0)
            {
                selectedFirstTeamIndex = ResolveAiFirstTurnChoice();
            }

            BeginLineupSelection();
        }

        public void TogglePlayerLineupChoice(string blockId)
        {
            if (CurrentPlayerDecision != PlayerDecisionType.ChooseLineup)
            {
                return;
            }

            for (var i = 0; i < playerSelectedLineup.Count; i++)
            {
                if (playerSelectedLineup[i].Id == blockId)
                {
                    playerSelectedLineup.RemoveAt(i);
                    setupSummary = BuildLineupSetupSummary(false);
                    return;
                }
            }

            if (playerSelectedLineup.Count >= 3)
            {
                return;
            }

            var definition = BlockCatalog.GetById(blockId);
            if (definition == null)
            {
                return;
            }

            playerSelectedLineup.Add(definition);
            setupSummary = BuildLineupSetupSummary(false);
        }

        public void ConfirmPlayerLineup()
        {
            if (CurrentPlayerDecision != PlayerDecisionType.ChooseLineup || playerSelectedLineup.Count != 3)
            {
                return;
            }

            CurrentPlayerDecision = PlayerDecisionType.ConfirmLineup;
            setupSummary = BuildLineupSetupSummary(true);
        }

        public void StartBattleFromSelectedLineups()
        {
            if (CurrentPlayerDecision != PlayerDecisionType.ConfirmLineup || playerSelectedLineup.Count != 3 || aiSelectedLineup.Count != 3)
            {
                return;
            }

            StartBattleRound();
        }

        public void ContinueToNextRound()
        {
            if (FlowPhase != PrototypeFlowPhase.RoundResult)
            {
                return;
            }

            PriorityOwnerTeamIndex = 1 - PriorityOwnerTeamIndex;
            BeginRoundSetup();
        }

        public void RestartMatch()
        {
            PlayerWins = 0;
            AiWins = 0;
            roundHistory.Clear();
            PriorityOwnerTeamIndex = Random.Range(0, 2);
            BeginRoundSetup();
        }

        public void EnterLobby()
        {
            CleanupRoundObjects();
            CleanupStaleSceneObjects();
            ResetRoundState();
            FlowPhase = PrototypeFlowPhase.Lobby;
            currentModeLabel = "单人原型";
            lobbySummary = "游戏大厅：当前提供单人原型主入口。多人入口保留，但仍走本地原型流程。";
            guideSummary = BuildGuideSummary();
        }

        private void CleanupStaleSceneObjects()
        {
            var rootObjects = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects();
            for (var i = 0; i < rootObjects.Length; i++)
            {
                var rootObject = rootObjects[i];
                if (rootObject == gameObject)
                {
                    continue;
                }

                if (rootObject.GetComponent<Camera>() != null)
                {
                    continue;
                }

                if (rootObject.GetComponent<Light>() != null)
                {
                    continue;
                }

                if (rootObject.GetComponent<MapPrefabAuthoring>() != null)
                {
                    rootObject.SetActive(false);
                    Destroy(rootObject);
                }
            }
        }

        public void SelectLobbyMode(bool multiplayerEntry)
        {
            currentModeLabel = multiplayerEntry ? "多人入口（本地占位）" : "单人原型";
            if (!hasShownGuideInSession)
            {
                hasShownGuideInSession = true;
                guideSummary = BuildGuideSummary();
                FlowPhase = PrototypeFlowPhase.Guide;
                return;
            }

            RestartMatch();
        }

        public void ContinueFromGuide()
        {
            if (FlowPhase != PrototypeFlowPhase.Guide)
            {
                return;
            }

            PlayerPrefs.SetInt(GuideSeenPrefsKey, 1);
            PlayerPrefs.Save();
            RestartMatch();
        }

        public void OpenGuideFromLobby()
        {
            guideSummary = BuildGuideSummary();
            FlowPhase = PrototypeFlowPhase.Guide;
        }

        public void HandleBlockCollision(BlockActor source, Collision2D collision)
        {
            var other = collision.rigidbody != null ? collision.rigidbody.GetComponent<BlockActor>() : null;
            if (other == null || !source.IsAlive || !other.IsAlive)
            {
                return;
            }

            if (collisionFrame != Time.frameCount)
            {
                processedCollisionPairs.Clear();
                collisionFrame = Time.frameCount;
            }

            var pairKey = GetPairKey(source, other);
            if (!processedCollisionPairs.Add(pairKey))
            {
                return;
            }

            if (currentActionBlock == null || !currentActionBlock.IsAlive)
            {
                return;
            }

            if (source.TeamIndex == other.TeamIndex)
            {
                HandleFriendlyCollision(source, other);
                return;
            }

            var actingTeamIndex = currentActionBlock.TeamIndex;
            var sourceIsActingTeam = source.TeamIndex == actingTeamIndex;
            var otherIsActingTeam = other.TeamIndex == actingTeamIndex;
            if (sourceIsActingTeam == otherIsActingTeam)
            {
                return;
            }

            var attacker = sourceIsActingTeam ? source : other;
            var target = sourceIsActingTeam ? other : source;
            if (attacker.CurrentSpeed < 0.12f)
            {
                return;
            }

            var attackerId = attacker.GetInstanceID();
            currentActionHitCountsByActor.TryGetValue(attackerId, out var hitCount);
            hitCount++;
            currentActionHitCountsByActor[attackerId] = hitCount;

            var damage = PrototypeEffectResolver.GetEnemyHitDamage(attacker, hitCount);
            target.ApplyDamage(damage, attacker);
            AddCombatEvent($"{attacker.Definition.DisplayName} -> {target.Definition.DisplayName} -{damage}HP");
            // 命中爆点
            var hitPoint = (attacker.transform.position + target.transform.position) * 0.5f;
            BattleVfx.SpawnEnemyHitBurst(hitPoint);
            PrototypeEffectResolver.ApplyEnemyHitEffect(this, attacker, target, TurnNumber);
        }

        private void BeginRoundSetup()
        {
            CleanupRoundObjects();
            ResetRoundState();
            FlowPhase = PrototypeFlowPhase.RoundSetup;

            // --- 屏蔽局前选择：先后手和地图均自动随机决定，直接进入阵容选配 ---
            selectedFirstTeamIndex = Random.value < 0.5f ? 0 : 1;
            SelectedMap = PrototypeMapCatalog.GetRandom();
            setupSummary = $"第 {RoundNumber} 局开始。先手：{(selectedFirstTeamIndex == 0 ? "玩家" : "AI")}，地图：{SelectedMap.DisplayName}（自动随机）。";
            BeginLineupSelection();
        }

        private void ResetRoundState()
        {
            actionInProgress = false;
            aiTurnQueued = false;
            stationaryTimer = 0f;
            selectedBlock = null;
            currentActionBlock = null;
            currentActionEnemyHitCount = 0;
            currentActionHitCountsByActor.Clear();
            processedFriendlyPairsThisAction.Clear();
            CurrentPlayerDecision = PlayerDecisionType.None;
            SelectedMap = null;
            selectedFirstTeamIndex = -1;
            playerSelectedLineup.Clear();
            aiSelectedLineup.Clear();
            TurnNumber = 1;
            lastRoundResultText = string.Empty;
            matchResultText = string.Empty;
            aimLine.enabled = false;
        }

        private void ResolveAiPriorityChoice()
        {
            var aiChoosesFirstTurn = Random.value < 0.5f;
            if (aiChoosesFirstTurn)
            {
                selectedFirstTeamIndex = ResolveAiFirstTurnChoice();
                CurrentPlayerDecision = PlayerDecisionType.ChooseMap;
                setupSummary += " AI 选择了“先后手”，现在由你选择地图。";
                return;
            }

            SelectedMap = PrototypeMapCatalog.GetRandom();
            CurrentPlayerDecision = PlayerDecisionType.ChooseFirstTurnForSelf;
            setupSummary += $" AI 选择了地图：{SelectedMap.DisplayName}。现在由你决定自己先手还是后手。";
        }

        private int ResolveAiFirstTurnChoice()
        {
            return Random.value < 0.5f ? 1 : 0;
        }

        private void StartBattleRound()
        {
            BuildArena();
            SpawnTeams();
            OpeningTeamIndex = selectedFirstTeamIndex;
            ActiveTeamIndex = OpeningTeamIndex;
            FlowPhase = PrototypeFlowPhase.Battle;
            CurrentPlayerDecision = PlayerDecisionType.None;
        }

        private void BeginLineupSelection()
        {
            EnsureAiLineupSelection();
            playerSelectedLineup.Clear();
            CurrentPlayerDecision = PlayerDecisionType.ChooseLineup;
            setupSummary = BuildLineupSetupSummary(false);
        }

        private void EnsureAiLineupSelection()
        {
            aiSelectedLineup.Clear();
            var allBlocks = BlockCatalog.GetAll();
            var usedIndices = new HashSet<int>();
            while (aiSelectedLineup.Count < 3)
            {
                var index = Random.Range(0, allBlocks.Count);
                if (!usedIndices.Add(index))
                {
                    continue;
                }

                aiSelectedLineup.Add(allBlocks[index]);
            }
        }

        private string BuildLineupSetupSummary(bool revealOpponent)
        {
            var builder = new StringBuilder();
            builder.Append($"地图：{SelectedMap.DisplayName}。本局先手：{(selectedFirstTeamIndex == 0 ? "玩家" : "AI")}。请选择 3 个互不重复的棋子出战。\n");
            builder.Append($"你已选择 {playerSelectedLineup.Count}/3：{FormatLineup(playerSelectedLineup)}");
            if (revealOpponent)
            {
                builder.Append($"\nAI 阵容：{FormatLineup(aiSelectedLineup)}\n双方阵容已公开，可以开始对战。\n");
                builder.Append("已接入固定连携：T+U、S+L、长矛+T/S/L/U、堡垒+T/S/L/U。\n");
                builder.Append("已接入单体效果：长矛、堡垒、节点、回旋、重锤、圣杯、十字、引流、王冠。\n");
            }
            else
            {
                builder.Append("\n选满 3 个后可锁定阵容并查看双方公开阵容。\n");
            }

            return builder.ToString();
        }

        private string BuildGuideSummary()
        {
            return "首次引导：\n"
                + "1. 目标是淘汰对方全部方块。\n"
                + "2. 基础操作是拖拽、蓄力、发射。\n"
                + "3. 敌方碰撞会造成伤害，己方碰撞会触发效果与连携。\n"
                + "4. 每个方块每回合只能行动 1 次。\n"
                + "5. 回合结束后会交换先手。\n"
                + "6. 整场采用五局三胜制。\n"
                + "7. 每局开始前需要决定先后手和地图。\n"
                + "8. 小局结算只显示胜者和比分，整场结算显示伤害柱状图。";
        }

        private string FormatLineup(IReadOnlyList<BlockDefinition> lineup)
        {
            if (lineup == null || lineup.Count == 0)
            {
                return "未选择";
            }

            var builder = new StringBuilder();
            for (var i = 0; i < lineup.Count; i++)
            {
                if (i > 0)
                {
                    builder.Append(" / ");
                }

                builder.Append(lineup[i].DisplayName);
            }

            return builder.ToString();
        }

        private void HandleFriendlyCollision(BlockActor source, BlockActor other)
        {
            if (source.TeamIndex != currentActionBlock.TeamIndex || other.TeamIndex != currentActionBlock.TeamIndex)
            {
                return;
            }

            if (source != currentActionBlock && other != currentActionBlock)
            {
                return;
            }

            var pairKey = GetPairKey(source, other);
            if (!processedFriendlyPairsThisAction.Add(pairKey))
            {
                return;
            }

            var ally = source == currentActionBlock ? other : source;
            PrototypeEffectResolver.ApplyFriendlyCollisionEffect(this, currentActionBlock, ally, teams[currentActionBlock.TeamIndex], TurnNumber);
        }

        public void AddCombatEvent(string message)
        {
            if (string.IsNullOrEmpty(message))
            {
                return;
            }

            combatEvents.Add(new CombatEventEntry
            {
                Message = message,
                ExpireAt = Time.time + 4.5f
            });

            if (combatEvents.Count > 8)
            {
                combatEvents.RemoveAt(0);
            }
        }

        private void PruneCombatEvents()
        {
            for (var i = combatEvents.Count - 1; i >= 0; i--)
            {
                if (combatEvents[i].ExpireAt <= Time.time)
                {
                    combatEvents.RemoveAt(i);
                }
            }
        }

        private void RefreshBlockVisualStates()
        {
            for (var teamIndex = 0; teamIndex < teams.Length; teamIndex++)
            {
                var canActBlocks = GetEligibleBlocks(teamIndex);
                for (var i = 0; i < teams[teamIndex].Count; i++)
                {
                    var block = teams[teamIndex][i];
                    if (block == null)
                    {
                        continue;
                    }

                    var canActNow = false;
                    for (var j = 0; j < canActBlocks.Count; j++)
                    {
                        if (canActBlocks[j] == block)
                        {
                            canActNow = true;
                            break;
                        }
                    }

                    block.RefreshVisualState(TurnNumber, block == currentActionBlock, canActNow && teamIndex == ActiveTeamIndex && FlowPhase == PrototypeFlowPhase.Battle);
                }
            }
        }

        private void BuildArena()
        {
            arenaRoot = new GameObject("ArenaRoot").transform;
            arenaRoot.SetParent(transform, false);
            ArenaBuilder.BuildArena(arenaRoot, SelectedMap, this);
        }

        private void SpawnTeams()
        {
            SpawnTeam(0, new Color(0.18f, 0.68f, 1f));
            SpawnTeam(1, new Color(1f, 0.38f, 0.38f));
        }

        private void SpawnTeam(int teamIndex, Color teamColor)
        {
            var lineup = teamIndex == 0 ? playerSelectedLineup : aiSelectedLineup;

            for (var i = 0; i < lineup.Count; i++)
            {
                var blockObject = new GameObject($"Team{teamIndex}_{lineup[i].DisplayName}");
                blockObject.transform.SetParent(transform, false);
                var actor = blockObject.AddComponent<BlockActor>();

                var spawnPosition = SelectedMap.GetSpawnPosition(teamIndex, i);
                actor.Initialize(this, lineup[i], teamIndex, teamColor, spawnPosition, blockMaterial);
                teams[teamIndex].Add(actor);
            }
        }

    }
}
