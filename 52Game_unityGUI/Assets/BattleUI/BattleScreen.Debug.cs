#if UNITY_EDITOR || GAME52_TEST_LEVEL
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Game.Content;
using Game.Contracts;
using Game.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Game.UnityUI
{
    public sealed partial class BattleScreen
    {
        private const string TestLevelPath = "Assets/Scenes/BattleDemo.unity";
        private const string MainMenuScene = "Assets/Scenes/RunDemo.unity";
        private const string CommandHelp =
            "help  显示命令\n" +
            "status / hand / queue  查看战况、手牌和槽位\n" +
            "scenario [剧本 ID]  查看剧本或换剧本并重开\n" +
            "cards [名称或 ID]  查找当前剧本的卡牌\n" +
            "deck <卡牌 ID>...  用指定牌组重开，可重复同一 ID\n" +
            "setup <回合数> <收益目标> <每回合抽牌数>  应用配置并重开\n" +
            "reset [种子]  用当前配置重开\n" +
            "play <实例 ID> <槽位>  入队或换槽，槽位从 1 开始\n" +
            "choice / choose <实例 ID>  查看或选择本次弃牌，编号 0 跳过\n" +
            "return <实例 ID>  从队列撤回\n" +
            "end / finish  结束回合或提前完成挑战";

        private ChallengeDefinition _debugChallenge;
        private IReadOnlyDictionary<string, CardDefinition> _debugCards;
        private int _debugSeed;
        private Button _debugOpen;
        private VisualElement _debugConsole;
        private ScrollView _debugOutput;
        private TextField _debugInput;

        internal static bool CanOpenTestLevel()
        {
#if UNITY_EDITOR
            return UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEditor.SceneAsset>(TestLevelPath) != null;
#else
            return Debug.isDebugBuild && SceneUtility.GetBuildIndexByScenePath(TestLevelPath) >= 0;
#endif
        }

        internal static void OpenTestLevel()
        {
#if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(TestLevelPath,
                new LoadSceneParameters(LoadSceneMode.Single));
#else
            SceneManager.LoadScene(TestLevelPath);
#endif
        }

        private void AttachDebugConsole()
        {
            _debugSeed = seed;
            SelectDebugScenario(_standaloneScenario);
            var tools = new VisualElement();
            tools.style.flexDirection = FlexDirection.Row;
            tools.style.marginTop = 5;
            _screen.Q<VisualElement>(className: "mission-identity").Add(tools);
            _debugOpen = DebugButton("控制台", "debug-console-open", OpenDebugConsole);
            _debugOpen.style.marginRight = 5;
            tools.Add(_debugOpen);
            tools.Add(DebugButton("返回主菜单", "debug-return-menu", () => SceneManager.LoadScene(MainMenuScene)));

            _debugConsole = new VisualElement { name = "debug-console" };
            _debugConsole.AddToClassList("pile-inspector");
            _debugConsole.AddToClassList("is-visible");
            _screen.Add(_debugConsole);

            var panel = new VisualElement();
            panel.AddToClassList("pile-panel");
            panel.style.maxWidth = 680;
            _debugConsole.Add(panel);
            var header = new VisualElement();
            header.AddToClassList("pile-panel-header");
            panel.Add(header);
            header.Add(CreateViewLabel("战斗控制台", "pile-title"));
            var close = DebugButton("关闭", "debug-console-close", CloseDebugConsole);
            close.AddToClassList("close-pile-button");
            header.Add(close);

            _debugOutput = new ScrollView(ScrollViewMode.Vertical) { name = "debug-console-output" };
            _debugOutput.style.flexGrow = 1;
            _debugOutput.style.minHeight = 0;
            _debugOutput.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            panel.Add(_debugOutput);

            var prompt = new VisualElement();
            prompt.style.flexDirection = FlexDirection.Row;
            prompt.style.marginTop = 8;
            panel.Add(prompt);
            _debugInput = new TextField { name = "debug-console-input", tooltip = "输入命令后按回车" };
            _debugInput.style.flexGrow = 1;
            prompt.Add(_debugInput);
            var submit = DebugButton("执行", "debug-console-submit", SubmitDebugInput);
            submit.AddToClassList("close-pile-button");
            prompt.Add(submit);
            _debugConsole.RegisterCallback<KeyDownEvent>(evt =>
            {
                if (evt.keyCode == KeyCode.Escape)
                {
                    evt.StopPropagation();
                    CloseDebugConsole();
                }
                else if ((evt.keyCode == KeyCode.Return || evt.keyCode == KeyCode.KeypadEnter)
                    && evt.target is VisualElement target && (_debugInput == target || _debugInput.Contains(target)))
                {
                    evt.StopPropagation();
                    SubmitDebugInput();
                }
            }, TrickleDown.TrickleDown);
            AppendDebugOutput("输入 help 查看命令。");
        }

        private void DetachDebugConsole()
        {
            if (_debugConsole == null)
                return;

            _debugOpen.parent?.RemoveFromHierarchy();
            _debugConsole.RemoveFromHierarchy();
            _debugConsole = null;
            _debugChallenge = null;
        }

        private Button DebugButton(string text, string elementName, Action action)
        {
            var button = new Button(() =>
            {
                PlayButtonSound();
                action();
            }) { name = elementName, text = text };
            button.AddToClassList("battle-button");
            return button;
        }

        private void OpenDebugConsole()
        {
            ResetDrag();
            ClosePile();
            _debugConsole.style.display = DisplayStyle.Flex;
            _debugInput.Focus();
        }

        private void CloseDebugConsole()
        {
            _debugConsole.style.display = DisplayStyle.None;
            _debugOpen.Focus();
        }

        private void SubmitDebugInput()
        {
            string line = _debugInput.value?.Trim() ?? string.Empty;
            if (line.Length == 0)
                return;

            _debugInput.SetValueWithoutNotify(string.Empty);
            AppendDebugOutput("> " + line);
            AppendDebugOutput(ExecuteDebugCommand(line.Split((char[])null, StringSplitOptions.RemoveEmptyEntries)));
            _debugInput.Focus();
        }

        private void AppendDebugOutput(string text)
        {
            var line = CreateViewLabel(text, "pile-card-name");
            line.style.paddingBottom = 5;
            line.style.flexGrow = 0;
            _debugOutput.Add(line);
            if (_debugOutput.childCount > 80)
                _debugOutput.RemoveAt(0);
            line.schedule.Execute(() => _debugOutput.ScrollTo(line));
        }

        private string ExecuteDebugCommand(string[] args)
        {
            string command = args[0].ToLowerInvariant();
            var snapshot = _session.Snapshot;
            switch (command)
            {
                case "help" when args.Length == 1:
                    return CommandHelp;
                case "status" when args.Length == 1:
                    return DebugStatus();
                case "hand" when args.Length == 1:
                    return snapshot.Hand.Count == 0 ? "手牌为空。" :
                        string.Join("\n", snapshot.Hand.Select(DescribeDebugCard));
                case "queue" when args.Length == 1:
                    return string.Join("\n", snapshot.Queue.Select((card, index) => $"{index + 1}　{DescribeDebugCard(card)}"));
                case "choice" when args.Length == 1:
                    return snapshot.PendingCardChoice == null ? "当前没有待选的弃牌。" :
                        string.Join("\n", snapshot.PendingCardChoice.Candidates.Select(DescribeDebugCard));
                case "cards":
                    string query = string.Join(" ", args.Skip(1));
                    var matches = _debugCards.Values.Where(card =>
                        card.Id.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
                        card.Name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
                        .OrderBy(card => card.Id, StringComparer.Ordinal).Select(card => $"{card.Id}　{card.Name}").ToArray();
                    return matches.Length == 0 ? "没有找到卡牌。" : string.Join("\n", matches);
                case "scenario" when args.Length == 1:
                    return string.Join("\n", ScenarioCatalog.All.Select(scenario => $"{scenario.Id}　{scenario.Terms.Name}"));
            }

            if (_animatingTurn)
                return "结算演出进行中，请等当前结算结束。";

            switch (command)
            {
                case "scenario" when args.Length == 2:
                    if (!ScenarioCatalog.TryGet(args[1].ToLowerInvariant(), out var scenario))
                        return $"找不到剧本 {args[1]}。输入 scenario 查看可用剧本。";
                    SelectDebugScenario(scenario);
                    return RestartDebugBattle();
                case "deck" when args.Length > 1:
                    var deck = new List<CardDefinition>();
                    foreach (string id in args.Skip(1))
                    {
                        if (!_debugCards.TryGetValue(id, out var card))
                            return $"找不到卡牌 {id}。输入 cards 查看当前剧本的卡牌。";
                        deck.Add(card);
                    }
                    _debugChallenge = new ChallengeDefinition(_standaloneScenario.Terms, _debugChallenge.TurnLimit,
                        _debugChallenge.BenefitTarget, _debugChallenge.CardsPerTurn, deck);
                    return RestartDebugBattle();
                case "setup" when args.Length == 4 && DebugNumber(args[1], out int turns) && turns is >= 1 and <= 30
                    && long.TryParse(args[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out long target) && target > 0
                    && DebugNumber(args[3], out int draw) && draw is >= 1 and <= BattleSnapshot.HandCapacity:
                    _debugChallenge = new ChallengeDefinition(_standaloneScenario.Terms, turns, target, draw,
                        _debugChallenge.StartingDeck);
                    return RestartDebugBattle();
                case "reset" when args.Length == 1:
                    return RestartDebugBattle();
                case "reset" when args.Length == 2 && DebugNumber(args[1], out int newSeed):
                    _debugSeed = newSeed;
                    return RestartDebugBattle();
                case "play" when args.Length == 3 && DebugNumber(args[1], out int instance)
                    && DebugNumber(args[2], out int slot) && slot >= 1:
                    return SubmitDebugBattleCommand(new PlaceCard(instance, slot - 1));
                case "return" when args.Length == 2 && DebugNumber(args[1], out int returnId):
                    return SubmitDebugBattleCommand(new ReturnCard(returnId));
                case "choose" when args.Length == 2 && DebugNumber(args[1], out int choiceId):
                    return SubmitDebugBattleCommand(new ChooseBattleCard(choiceId));
                case "end" when args.Length == 1:
                    return SubmitDebugBattleCommand(new EndTurn());
                case "finish" when args.Length == 1:
                    return SubmitDebugBattleCommand(new FinishChallenge());
                default:
                    return "命令或参数无效。输入 help 查看用法。";
            }
        }

        private void SelectDebugScenario(ScenarioDefinition scenario)
        {
            _standaloneScenario = scenario;
            _debugChallenge = scenario.StandaloneBattle;
            _debugCards = CardCatalog.ForRun(scenario.Run).Concat(_debugChallenge.StartingDeck)
                .GroupBy(card => card.Id, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);
        }

        private string RestartDebugBattle()
        {
            ResetDrag();
            _audio?.PlayMusic(GameMusicCue.Battle, _standaloneScenario.Id);
            _session = new BattleSession(_debugChallenge, _debugSeed);
            ApplyBattleBackdrop(_standaloneScenario.Id);
            _screen.Q<Label>("battle-title").text = $"测试关卡 · {_standaloneScenario.Terms.Name}";
            _handScroll.scrollOffset = Vector2.zero;
            Render(_session.Snapshot, animateHand: true);
            return DebugStatus();
        }

        private string SubmitDebugBattleCommand(BattleCommand command)
        {
            var result = Submit(command, _session.Snapshot.Revision);
            return result.Accepted ? $"已执行。{DebugStatus()}" : BattleScreenText.Error(result.Error);
        }

        private string DebugStatus()
        {
            var state = _session.Snapshot;
            string phase = state.Phase switch
            {
                BattlePhase.Won => "挑战成功",
                BattlePhase.Lost => "挑战失败",
                _ => state.PendingCardChoice == null ? "规划中" : "等待选择弃牌"
            };
            return $"{state.Scenario.Name} · {phase} · 种子 {_debugSeed}\n" +
                $"回合 {state.Turn} / {state.TurnLimit} · {state.Scenario.BenefitName} {state.Benefit} / {state.BenefitTarget}\n" +
                $"手牌 {state.Hand.Count} · 队列 {state.Queue.Count(card => card != null)} / {state.Queue.Count}" +
                $" · 抽牌堆 {state.DrawCount} · 弃牌堆 {state.DiscardCount}";
        }

        private static string DescribeDebugCard(CardInstance card) =>
            card == null ? "空槽" : $"{card.InstanceId}　{card.Definition.Name}（{card.Definition.Id}）";

        private static bool DebugNumber(string value, out int number) =>
            int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out number);
    }
}
#endif
