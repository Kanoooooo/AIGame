using System.Linq;
using UnityEngine;

namespace AIGame.Tetris
{
    public sealed class PrototypeBattleHud : MonoBehaviour
    {
        private PrototypeBattleController controller;
        private Vector2 mapScroll;

        private void Awake()
        {
            controller = GetComponent<PrototypeBattleController>();
        }

        private void OnGUI()
        {
            if (controller == null)
            {
                return;
            }

            DrawStatusPanel();
            if (controller.FlowPhase != PrototypeFlowPhase.Lobby && controller.FlowPhase != PrototypeFlowPhase.Guide)
            {
                DrawTeamStatus(16f, Screen.height - 152f, 0, "玩家队伍");
                DrawTeamStatus(Screen.width - 316f, Screen.height - 152f, 1, "AI 队伍");
                DrawCombatEventPanel();
                DrawRoundHistoryPanel();
            }

            switch (controller.FlowPhase)
            {
                case PrototypeFlowPhase.Lobby:
                    DrawLobbyDialog();
                    break;
                case PrototypeFlowPhase.Guide:
                    DrawGuideDialog();
                    break;
                case PrototypeFlowPhase.RoundSetup:
                    DrawRoundSetupDialog();
                    break;
                case PrototypeFlowPhase.RoundResult:
                    DrawRoundResultDialog();
                    break;
                case PrototypeFlowPhase.MatchResult:
                    DrawMatchResultDialog();
                    break;
            }
        }

        private void DrawStatusPanel()
        {
            GUI.color = new Color(0f, 0f, 0f, 0.72f);
            GUI.Box(new Rect(16f, 16f, 440f, 230f), string.Empty);
            GUI.color = Color.white;

            GUILayout.BeginArea(new Rect(28f, 28f, 416f, 206f));
            GUILayout.Label("Tetris Arena Prototype 0.2");
            GUILayout.Label($"当前模式: {controller.CurrentModeLabel}");
            GUILayout.Label($"当前流程: {GetPhaseLabel()}");

            if (controller.FlowPhase == PrototypeFlowPhase.Lobby || controller.FlowPhase == PrototypeFlowPhase.Guide)
            {
                GUILayout.Label("大厅/引导阶段不显示战场与地图信息。");
                GUILayout.Space(8f);
                GUILayout.Label("临时表现：当前大厅和引导仍是原型 UI。" );
                GUILayout.Label("正式结构：主流程已接通，大厅仅保留必要入口与说明。" );
                GUILayout.EndArea();
                return;
            }

            GUILayout.Label($"整场比分: 玩家 {controller.PlayerWins} : {controller.AiWins} AI");
            GUILayout.Label($"当前小局: 第 {controller.RoundNumber} 局");
            GUILayout.Label($"本局优先选择权: {(controller.PriorityOwnerTeamIndex == 0 ? "玩家" : "AI")}");
            GUILayout.Label($"当前地图: {(controller.SelectedMap != null ? controller.SelectedMap.DisplayName : "未确定")}");
            GUILayout.Label($"地图来源: {(PrototypeMapCatalog.IsUsingAuthoredPrefabs() ? "Prefab 注册表" : "内置原型数据")}");

            if (controller.FlowPhase == PrototypeFlowPhase.Battle)
            {
                GUILayout.Label($"本局回合: {controller.TurnNumber}");
                GUILayout.Label($"当前行动方: {(controller.ActiveTeamIndex == 0 ? "玩家" : "AI")}");
                GUILayout.Label($"本局先手: {(controller.OpeningTeamIndex == 0 ? "玩家" : "AI")}");
                GUILayout.Label("玩家操作：左键拖拽己方未行动方块，松手发射。拖拽越长，蓄力越大。");
            }
            else
            {
                GUILayout.Label("当前阶段：局前流程 / 小局结算 / 整场结算。");
            }

            GUILayout.Space(8f);
            GUILayout.Label("临时表现：运行时 GUI、瞄准线、地图配色、数值栏、结算栏仍是临时原型。" );
            GUILayout.Label("正式结构：棋子底盘 + 形状层 + 底部数值 的信息层级保持不变。" );
            GUILayout.Label("状态缩写：ACT 当前行动 / RDY 可行动 / DOT 下次行动前掉血 / LOCK 连携封锁 / SAFE 本回合免疫封锁");
            GUILayout.EndArea();
        }

        private string GetPhaseLabel()
        {
            switch (controller.FlowPhase)
            {
                case PrototypeFlowPhase.Lobby:
                    return "大厅";
                case PrototypeFlowPhase.Guide:
                    return "首次引导";
                case PrototypeFlowPhase.RoundSetup:
                    return "局前流程";
                case PrototypeFlowPhase.Battle:
                    return "正式对战";
                case PrototypeFlowPhase.RoundResult:
                    return "小局结算";
                case PrototypeFlowPhase.MatchResult:
                    return "整场结算";
                default:
                    return "未知";
            }
        }

        private void DrawLobbyDialog()
        {
            var rect = new Rect(Screen.width * 0.5f - 250f, Screen.height * 0.5f - 145f, 500f, 290f);
            GUI.color = new Color(0f, 0f, 0f, 0.82f);
            GUI.Box(rect, string.Empty);
            GUI.color = Color.white;

            GUILayout.BeginArea(new Rect(rect.x + 20f, rect.y + 18f, rect.width - 40f, rect.height - 36f));
            GUILayout.Label("游戏大厅");
            GUILayout.Label(controller.LobbySummary);
            GUILayout.Space(18f);
            if (GUILayout.Button("进入单人游戏", GUILayout.Height(42f)))
            {
                controller.SelectLobbyMode(false);
            }

            if (GUILayout.Button("进入多人入口（占位）", GUILayout.Height(42f)))
            {
                controller.SelectLobbyMode(true);
            }

            if (GUILayout.Button("查看引导说明", GUILayout.Height(34f)))
            {
                controller.OpenGuideFromLobby();
            }
            GUILayout.EndArea();
        }

        private void DrawGuideDialog()
        {
            var rect = new Rect(Screen.width * 0.5f - 320f, Screen.height * 0.5f - 190f, 640f, 380f);
            GUI.color = new Color(0f, 0f, 0f, 0.85f);
            GUI.Box(rect, string.Empty);
            GUI.color = Color.white;

            GUILayout.BeginArea(new Rect(rect.x + 24f, rect.y + 18f, rect.width - 48f, rect.height - 78f));
            GUILayout.Label("首次引导说明");
            GUILayout.Label(controller.GuideSummary);
            GUILayout.EndArea();

            if (GUI.Button(new Rect(rect.x + 24f, rect.yMax - 50f, rect.width - 48f, 34f), "我已了解，进入局前流程"))
            {
                controller.ContinueFromGuide();
            }
        }

        private void DrawRoundSetupDialog()
        {
            var isLineupStep = controller.CurrentPlayerDecision == PlayerDecisionType.ChooseLineup
                || controller.CurrentPlayerDecision == PlayerDecisionType.ConfirmLineup;
            var dialogRect = isLineupStep
                ? new Rect(Screen.width * 0.5f - 390f, 26f, 780f, 640f)
                : new Rect(Screen.width * 0.5f - 270f, 58f, 540f, 360f);
            var contentRect = isLineupStep
                ? new Rect(dialogRect.x + 22f, dialogRect.y + 18f, dialogRect.width - 44f, dialogRect.height - 96f)
                : new Rect(dialogRect.x + 22f, dialogRect.y + 18f, dialogRect.width - 44f, dialogRect.height - 36f);

            GUI.color = new Color(0f, 0f, 0f, 0.82f);
            GUI.Box(dialogRect, string.Empty);
            GUI.color = Color.white;

            GUILayout.BeginArea(contentRect);
            GUILayout.Label("局前选择");
            GUILayout.Label(controller.SetupSummary);
            GUILayout.Space(10f);

            switch (controller.CurrentPlayerDecision)
            {
                case PlayerDecisionType.ChoosePriorityCategory:
                    if (GUILayout.Button("我来决定先后手", GUILayout.Height(42f)))
                    {
                        controller.PlayerChoosePriorityCategory(true);
                    }

                    if (GUILayout.Button("我来决定地图", GUILayout.Height(42f)))
                    {
                        controller.PlayerChoosePriorityCategory(false);
                    }
                    break;
                case PlayerDecisionType.ChooseFirstTurnForSelf:
                    if (GUILayout.Button("我先手", GUILayout.Height(42f)))
                    {
                        controller.PlayerChooseFirstTurnForSelf(true);
                    }

                    if (GUILayout.Button("我后手", GUILayout.Height(42f)))
                    {
                        controller.PlayerChooseFirstTurnForSelf(false);
                    }
                    break;
                case PlayerDecisionType.ChooseMap:
                    GUILayout.Label("请选择本局地图：");
                    mapScroll = GUILayout.BeginScrollView(mapScroll, GUILayout.Height(220f));
                    foreach (var map in PrototypeMapCatalog.GetAll())
                    {
                        if (GUILayout.Button($"{map.DisplayName}  |  {map.Summary}", GUILayout.Height(34f)))
                        {
                            controller.PlayerChooseMap(map.Id);
                        }
                    }
                    GUILayout.EndScrollView();
                    break;
                case PlayerDecisionType.ChooseLineup:
                    DrawLineupSelection();
                    break;
                case PlayerDecisionType.ConfirmLineup:
                    DrawLineupConfirmation();
                    break;
                default:
                    GUILayout.Label("等待进入本局战斗...");
                    break;
            }

            GUILayout.EndArea();

            if (controller.CurrentPlayerDecision == PlayerDecisionType.ChooseLineup)
            {
                DrawFixedConfirmLineupButton(dialogRect);
            }

            if (controller.CurrentPlayerDecision == PlayerDecisionType.ConfirmLineup)
            {
                DrawFixedStartBattleButton(dialogRect);
            }
        }

        private void DrawLineupSelection()
        {
            GUILayout.Label($"请选择 3 个棋子出战：{controller.PlayerSelectedLineup.Count}/3");
            GUILayout.Space(6f);

            var allBlocks = controller.GetAllBlockDefinitions();
            const float cardWidth = 220f;
            const float cardHeight = 148f;
            const float cardGap = 12f;

            for (var row = 0; row < 3; row++)
            {
                GUILayout.BeginHorizontal();
                for (var column = 0; column < 3; column++)
                {
                    var index = row * 3 + column;
                    var block = allBlocks[index];
                    var rect = GUILayoutUtility.GetRect(cardWidth, cardHeight, GUILayout.Width(cardWidth), GUILayout.Height(cardHeight));
                    DrawLineupCard(rect, block, controller.IsPlayerLineupSelected(block.Id));
                    if (column < 2)
                    {
                        GUILayout.Space(cardGap);
                    }
                }
                GUILayout.EndHorizontal();
                if (row < 2)
                {
                    GUILayout.Space(cardGap);
                }
            }
        }

        private void DrawLineupConfirmation()
        {
            GUILayout.Label("双方阵容已公开：");
            GUILayout.Label($"玩家：{FormatLineup(controller.PlayerSelectedLineup)}");
            GUILayout.Label($"AI：{FormatLineup(controller.AiSelectedLineup)}");
        }

        private void DrawFixedConfirmLineupButton(Rect dialogRect)
        {
            var buttonRect = new Rect(dialogRect.x + 22f, dialogRect.yMax - 54f, dialogRect.width - 44f, 36f);
            GUI.enabled = controller.PlayerSelectedLineup.Count == 3;
            if (GUI.Button(buttonRect, "锁定阵容并公开双方选择"))
            {
                controller.ConfirmPlayerLineup();
            }
            GUI.enabled = true;
        }

        private void DrawFixedStartBattleButton(Rect dialogRect)
        {
            var buttonRect = new Rect(dialogRect.x + 22f, dialogRect.yMax - 54f, dialogRect.width - 44f, 36f);
            if (GUI.Button(buttonRect, "开始对战"))
            {
                controller.StartBattleFromSelectedLineups();
            }
        }

        private void DrawLineupCard(Rect rect, BlockDefinition block, bool selected)
        {
            var backgroundColor = selected ? new Color(0.2f, 0.44f, 0.25f, 0.96f) : new Color(0.16f, 0.18f, 0.23f, 0.96f);
            GUI.color = backgroundColor;
            GUI.Box(rect, string.Empty);
            GUI.color = Color.white;

            var buttonRect = new Rect(rect.x + 2f, rect.y + 2f, rect.width - 4f, rect.height - 4f);
            if (GUI.Button(buttonRect, GUIContent.none, GUIStyle.none))
            {
                controller.TogglePlayerLineupChoice(block.Id);
            }

            var discRect = new Rect(rect.x + 58f, rect.y + 8f, 82f, 82f);
            GUI.color = new Color(0.15f, 0.17f, 0.2f, 1f);
            GUI.DrawTexture(discRect, RuntimeSpriteFactory.GetCircleSprite().texture, ScaleMode.ScaleToFit, true);
            GUI.color = block.VisualColor;
            GUI.DrawTexture(new Rect(discRect.x + 4f, discRect.y + 4f, discRect.width - 8f, discRect.height - 8f), RuntimeSpriteFactory.GetPatternSprite(block.PatternRows).texture, ScaleMode.ScaleToFit, true);
            GUI.color = Color.white;

            GUI.Label(new Rect(rect.x + 10f, rect.y + 92f, rect.width - 20f, 18f), block.DisplayName);
            GUI.Label(new Rect(rect.x + 10f, rect.y + 108f, 72f, 18f), $"{block.Attack}/{block.Health}");

            if (selected)
            {
                GUI.color = new Color(0.22f, 0.82f, 0.36f, 1f);
                GUI.Box(new Rect(rect.x + rect.width - 34f, rect.y + 8f, 22f, 22f), string.Empty);
                GUI.color = Color.white;
                GUI.Label(new Rect(rect.x + rect.width - 30f, rect.y + 8f, 20f, 22f), "[x]");
            }
        }

        private void DrawRoundResultDialog()
        {
            GUI.color = new Color(0f, 0f, 0f, 0.82f);
            GUI.Box(new Rect(Screen.width * 0.5f - 240f, Screen.height * 0.5f - 130f, 480f, 260f), string.Empty);
            GUI.color = Color.white;

            GUILayout.BeginArea(new Rect(Screen.width * 0.5f - 214f, Screen.height * 0.5f - 108f, 428f, 216f));
            GUILayout.Label("小局结算");
            GUILayout.Label(controller.LastRoundResultText);
            GUILayout.Label($"当前比分：玩家 {controller.PlayerWins} : {controller.AiWins} AI");
            GUILayout.Space(10f);
            if (GUILayout.Button("进入下一局", GUILayout.Height(38f)))
            {
                controller.ContinueToNextRound();
            }
            if (GUILayout.Button("返回大厅", GUILayout.Height(30f)))
            {
                controller.EnterLobby();
            }
            GUILayout.EndArea();
        }

        private void DrawCombatEventPanel()
        {
            var messages = controller.CombatEventMessages;
            if (messages.Count == 0)
            {
                return;
            }

            var panelHeight = 28f + messages.Count * 24f;
            var panelRect = new Rect(Screen.width - 378f, 16f, 350f, panelHeight);
            GUI.color = new Color(0f, 0f, 0f, 0.74f);
            GUI.Box(panelRect, string.Empty);
            GUI.color = Color.white;

            GUILayout.BeginArea(new Rect(panelRect.x + 12f, panelRect.y + 10f, panelRect.width - 24f, panelRect.height - 16f));
            GUILayout.Label("战斗事件");
            for (var i = 0; i < messages.Count; i++)
            {
                GUILayout.Label(messages[i]);
            }
            GUILayout.EndArea();
        }

        private void DrawRoundHistoryPanel()
        {
            var history = controller.RoundHistory;
            if (history.Count == 0)
            {
                return;
            }

            var panelHeight = 28f + history.Count * 22f;
            var panelRect = new Rect(Screen.width - 378f, 170f, 350f, panelHeight);
            GUI.color = new Color(0f, 0f, 0f, 0.7f);
            GUI.Box(panelRect, string.Empty);
            GUI.color = Color.white;

            GUILayout.BeginArea(new Rect(panelRect.x + 12f, panelRect.y + 10f, panelRect.width - 24f, panelRect.height - 16f));
            GUILayout.Label("对局历史");
            for (var i = 0; i < history.Count; i++)
            {
                GUILayout.Label(history[i]);
            }
            GUILayout.EndArea();
        }

        private void DrawMatchResultDialog()
        {
            GUI.color = new Color(0f, 0f, 0f, 0.85f);
            GUI.Box(new Rect(Screen.width * 0.5f - 280f, Screen.height * 0.5f - 240f, 560f, 480f), string.Empty);
            GUI.color = Color.white;

            GUILayout.BeginArea(new Rect(Screen.width * 0.5f - 254f, Screen.height * 0.5f - 220f, 508f, 440f));
            GUILayout.Label("整场结算");
            GUILayout.Label(controller.MatchResultText);
            GUILayout.Label($"最终比分：玩家 {controller.PlayerWins} : {controller.AiWins} AI");
            GUILayout.Space(12f);
            GUILayout.Label("胜方伤害统计（临时 GUI 柱状图）");

            var winnerBlocks = controller.GetWinningTeamBlocks().ToList();
            var maxDamage = Mathf.Max(1, winnerBlocks.Max(block => block.DamageDealt));
            foreach (var block in winnerBlocks)
            {
                GUILayout.Label($"{block.Definition.DisplayName}  {block.DamageDealt}");
                var barRect = GUILayoutUtility.GetRect(360f, 18f);
                GUI.color = new Color(0.18f, 0.18f, 0.18f, 1f);
                GUI.Box(barRect, string.Empty);
                GUI.color = block.Definition.VisualColor;
                GUI.Box(new Rect(barRect.x, barRect.y, Mathf.Max(8f, barRect.width * block.DamageDealt / maxDamage), barRect.height), string.Empty);
                GUI.color = Color.white;
            }

            GUILayout.Space(10f);
            if (GUILayout.Button("重新开始整场比赛", GUILayout.Height(38f)))
            {
                controller.RestartMatch();
            }
            if (GUILayout.Button("返回大厅", GUILayout.Height(34f)))
            {
                controller.EnterLobby();
            }
            GUILayout.EndArea();
        }

        private void DrawTeamStatus(float x, float y, int teamIndex, string title)
        {
            GUI.color = new Color(0f, 0f, 0f, 0.65f);
            GUI.Box(new Rect(x, y, 300f, 120f), string.Empty);
            GUI.color = Color.white;

            GUILayout.BeginArea(new Rect(x + 12f, y + 10f, 280f, 100f));
            GUILayout.Label(title);
            foreach (var block in controller.GetTeamBlocks(teamIndex))
            {
                var aliveText = block.IsAlive ? "存活" : "淘汰";
                GUILayout.Label($"{block.Definition.DisplayName}  {block.Attack}/{Mathf.Max(block.Health, 0)}  DMG {block.DamageDealt}  {aliveText}");
            }
            GUILayout.EndArea();
        }

        private string FormatLineup(System.Collections.Generic.IReadOnlyList<BlockDefinition> lineup)
        {
            if (lineup == null || lineup.Count == 0)
            {
                return "未选择";
            }

            var parts = new string[lineup.Count];
            for (var i = 0; i < lineup.Count; i++)
            {
                parts[i] = lineup[i].DisplayName;
            }

            return string.Join(" / ", parts);
        }
    }
}
