using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Game.Contracts;
using Game.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.UnityUI
{
    /// <summary>独立显示房间的选项与结算结果，使用地图会话的同一份运营状态。</summary>
    [DisallowMultipleComponent]
    public sealed partial class RoomEventScreen : MonoBehaviour
    {
        private RunSession _run;
        private Action _onReturn;
        private Action<RoomChoiceResult> _onDefeat;
        private RoomChoiceResult _result;
        private string _choiceNotice;
        private VisualElement _root;
        private ScrollView _options;
        private PanelSettings _ownedPanel;
        private UiTypography _typography;
        private GameAudio _audio;

        public static bool Supports(RunPhase phase) =>
            phase is RunPhase.ChooseStarter or RunPhase.ChooseEvent or RunPhase.ChooseReward;

        /// <summary>地图以 Additive 模式载入本场景后传入原会话。继续时由调用方卸载本场景。</summary>
        public void Bind(RunSession run, Action onReturn, Action<RoomChoiceResult> onDefeat = null,
            GameAudio audio = null)
        {
            if (run == null)
            {
                throw new ArgumentNullException(nameof(run));
            }

            if (!Supports(run.Phase))
            {
                throw new InvalidOperationException($"The room interface cannot display phase {run.Phase}.");
            }

            _onReturn = onReturn ?? throw new ArgumentNullException(nameof(onReturn));
            _onDefeat = onDefeat;
            _run = run;
            _audio = audio;
            _chapter = StoryChapter.ForRoom(run);
            if (_root != null)
            {
                bool alreadyChose = run.SelectedCardReward != null || (run.ActiveRewardReceipt != null
                    && (run.ActiveEvent as StoryRoomEvent)?.FixedCard == null);
                if (alreadyChose || run.HasSeenCurrentBriefing)
                    Render(animate: true);
                else
                    ShowStoryPlayback();
                UiCurtain.Reveal(_root);
            }
        }

        private void OnEnable()
        {
            var document = GetComponent<UIDocument>() ?? gameObject.AddComponent<UIDocument>();
            if (document.panelSettings == null)
            {
                _ownedPanel = ScriptableObject.CreateInstance<PanelSettings>();
                _ownedPanel.themeStyleSheet = Resources.Load<ThemeStyleSheet>("BattleTheme");
                _ownedPanel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
                _ownedPanel.referenceResolution = new Vector2Int(1280, 720);
                _ownedPanel.screenMatchMode = PanelScreenMatchMode.Expand;
                _ownedPanel.sortingOrder = 20;
                document.panelSettings = _ownedPanel;
            }

            var documentRoot = document.rootVisualElement;
            if (documentRoot == null)
            {
                Debug.LogError("RoomEventScreen requires a runtime UI Toolkit panel.", this);
                return;
            }

            documentRoot.style.flexGrow = 1;
            documentRoot.pickingMode = PickingMode.Ignore;
            _root = Element("room-event-screen", "room-event-screen");
            _root.style.display = DisplayStyle.None;
            documentRoot.Add(_root);
            var sheet = Resources.Load<StyleSheet>("RoomEvent");
            if (sheet != null)
            {
                _root.styleSheets.Add(sheet);
            }

            _typography ??= new UiTypography();
            _typography.ApplyBody(_root);
            Render(animate: true);
        }

        private void OnDisable()
        {
            _root?.RemoveFromHierarchy();
            _root = null;
            _options = null;
        }

        private void OnDestroy()
        {
            if (_ownedPanel != null)
            {
                Destroy(_ownedPanel);
            }
        }

        private void Render(bool animate = false)
        {
            if (_root == null || _run == null)
            {
                return;
            }

            _root.style.display = DisplayStyle.Flex;
            _root.Clear();
            _options = null;

            var shell = Element("room-event-shell", "room-event-shell");
            UiArt.AddFrame(_root, 14f);
            _root.Add(shell);
            shell.Add(CreateHeader());

            var composition = Element("room-event-composition");
            shell.Add(composition);
            if (animate)
            {
                // 让内容在场景揭幕时开始入场。查看情报时保持列表位置。
                composition.AddToClassList("room-appearing");
                composition.schedule.Execute(() => composition.RemoveFromClassList("room-appearing")).StartingIn(55);
            }

            var context = new ScrollView(ScrollViewMode.Vertical);
            context.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            context.AddToClassList("room-event-context");
            composition.Add(context);
            if (_result == null && _run.ActiveRewardReceipt is RewardReceipt receipt)
            {
                RenderRewardReceipt(context, composition, receipt);
                return;
            }
            var stage = new ScrollView(ScrollViewMode.Vertical) { name = "room-event-options" };
            stage.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            stage.AddToClassList("room-event-stage");
            composition.Add(stage);
            _options = stage;

            if (_result != null)
            {
                RenderResult(context, stage);
                return;
            }

            if (_choiceNotice != null)
            {
                stage.Add(Label(_choiceNotice, "room-event-notice"));
            }

            if (_run.UsesRewardPackages)
            {
                RenderRewardPackages(context, stage);
                return;
            }

            switch (_run.Phase)
            {
                case RunPhase.ChooseStarter:
                    RenderStarter(context, stage);
                    break;
                case RunPhase.ChooseEvent:
                    RenderStory(context, stage, (StoryRoomEvent)_run.ActiveEvent);
                    break;
                case RunPhase.ChooseReward:
                    RenderRewards(context, stage, (RewardRoomEvent)_run.ActiveEvent);
                    break;
            }
        }

        private VisualElement CreateHeader()
        {
            var header = Element("room-event-header");
            header.Add(Label($"第 {_run.State.Floor:00} 层", "room-event-path"));

            var readouts = Element("room-event-readouts");
            readouts.Add(Metric(_run.Scenario.HealthName, _run.State.Funds, "room-funds"));
            readouts.Add(Metric("Insight", _run.State.Insight, "room-insight"));
            header.Add(readouts);
            return header;
        }

        private VisualElement Metric(string caption, int amount, string name)
        {
            var metric = Element("room-event-metric");
            metric.Add(Label(caption, "room-event-caption"));
            var value = Label(amount.ToString(CultureInfo.InvariantCulture), "room-event-value", name);
            _typography.ApplyHudNumber(value);
            metric.Add(value);
            return metric;
        }

        private void RenderStarter(VisualElement context, VisualElement stage)
        {
            var level = _run.CurrentLevel;
            string briefing = _run.Scenario.Text.Briefing;
            if (level == null)
            {
                AddContext(context, "出发准备", "选择初始套牌", string.IsNullOrEmpty(briefing)
                    ? "所选卡牌将组成这次行动的牌组。" : briefing);
            }
            else
            {
                AddContext(context, LevelText.Subtitle(MapRoomKind.Start, level), level.Name, LevelText.Narrative(level));
            }
            for (int index = 0; index < _run.StarterSets.Count; index++)
            {
                int selected = index;
                var set = _run.StarterSets[index];
                string cards = string.Join("、", set.Cards.Select(card => card.Name).Distinct());
                string deck = $"初始套牌 · {set.Cards.Count} 张\n{cards}";
                string description = set.OpeningChoice == null ? deck : $"{set.OpeningChoice.Description}\n\n{deck}";
                AddOption(stage, set.Name, description, null, $"run-starter-{index}", () =>
                {
                    if (_run.ChooseStarter(selected, out var result))
                    {
                        if (result == null)
                        {
                            ReturnToMap();
                        }
                        else
                        {
                            PresentResult(result);
                        }
                    }
                });
            }
        }

        private void RenderStory(VisualElement context, VisualElement stage, StoryRoomEvent story)
        {
            var level = _run.CurrentLevel;
            string narrative = _chapter.Text;
            if (story.FixedCard != null)
            {
                if (!string.IsNullOrEmpty(story.FixedOutcome))
                {
                    narrative += $"\n\n{story.FixedOutcome}";
                }
                AddContext(context, LevelText.Subtitle(MapRoomKind.Event, level), story.Name, narrative);
                var report = Element("room-event-report", "run-fixed-story-card");
                report.Add(Label("获得卡牌", "room-event-option-title"));
                var face = CreateRewardCard(story.FixedCard, "run-fixed-card-face");
                face.AddToClassList("room-reward-card-single");
                report.Add(face);
                stage.Add(report);
                stage.Add(Button("继续路线", "room-event-primary room-event-continue", "run-fixed-story-continue", () =>
                {
                    if (_run.ChooseEvent(0))
                    {
                        ReturnToMap();
                    }
                }));
                return;
            }
            AddContext(context, LevelText.Subtitle(MapRoomKind.Event, level), story.Name, narrative);
            AddStoryHints(context);
            bool hasMechanicalEffects = level == null || story.Choices.Any(choice =>
                choice.FundsDelta != 0 || choice.InsightGain != 0 || choice.Card != null || choice.Facility != null);
            for (int index = 0; index < story.Choices.Count; index++)
            {
                int selected = index;
                var choice = story.Choices[index];
                bool known = _run.IsOptionRevealed(index);
                // 保留已揭示选项的资金提示。核心实际结算仍由 RunSession 处理。
                bool affordable = !known || _run.State.Funds + (long)choice.FundsDelta >= 0;
                string effect = known ? FormatStoryEffects(choice, affordable) : null;
                var footer = AddOption(stage, choice.Name, choice.Description, effect, $"run-event-{index}", () =>
                {
                    if (_run.ChooseEvent(selected, out var result))
                    {
                        PresentResult(result);
                    }
                    else if (_result == null && _onReturn != null)
                    {
                        _choiceNotice = "无法选择此项，请尝试其他选项。";
                        Render();
                    }
                }, affordable);
                AddOptionHint(footer, RewardOptionHint.For(_run, index, known, choice));
                if (hasMechanicalEffects)
                {
                    AddInsightButton(footer, index, known);
                }
            }
        }

        private void RenderRewards(VisualElement context, VisualElement stage, RewardRoomEvent room)
        {
            string title = room.IsRare ? "稀有奖励" : room.Room.Kind == MapRoomKind.Battle ? "战斗奖励" : "领取奖励";
            var level = _run.CurrentLevel;
            if (level == null)
            {
                AddContext(context, "奖励", title, _chapter.Text);
            }
            else
            {
                AddContext(context, LevelText.Subtitle(MapRoomKind.Reward, level), level.Name, _chapter.Text);
            }
            var legacyCards = room.ShowCardChoices
                ? room.Options.Select((reward, index) => (reward.Card, Index: index)).Where(option => option.Card != null).ToArray()
                : Array.Empty<(CardDefinition Card, int Index)>();
            var indices = Enumerable.Range(0, room.Options.Count);
            if (legacyCards.Length > 0)
                indices = indices.Where(index => room.Options[index].Card == null || index == legacyCards[0].Index);

            foreach (int index in ShuffleRewardOptions(indices))
            {
                var reward = room.Options[index];
                if (room.ShowCardChoices && reward.Card != null)
                {
                    var cardFooter = AddOption(stage, "听取经验", "与参与者聊聊他们在现场用过的办法。",
                        null, "run-open-card-reward", () =>
                            OpenCardRewardDialog(legacyCards.Select(option => option.Card).ToArray(),
                                choice => ClaimReward(legacyCards[choice].Index),
                                opener: _root.Q<Button>("run-open-card-reward")));
                    AddOptionHint(cardFooter, RewardOptionHint.For(_run, index, false, reward));
                    continue;
                }
                bool known = _run.IsOptionRevealed(index);
                string effect = !known ? null : reward.RemovesCard
                    ? "稀有奖励 · 从当前牌组移除一张牌。"
                    : reward.RequiresCardSelection
                        ? $"卡牌奖励 · 从 {reward.CardChoices.Count} 张候选牌中选择一张。"
                        : FormatAward(reward.Card, reward.Facility);
                string actionName = reward.Title == null ? $"run-reward-{index}" : $"run-reward-option-{index}";
                var footer = AddOption(stage, reward.Title ?? reward.Description,
                    reward.Title == null ? null : reward.Description, effect, actionName, () =>
                    {
                        if (!reward.RequiresCardSelection)
                        {
                            ClaimReward(index);
                        }
                        else if (_run.BeginCardReward(index))
                        {
                            OpenSelectedCardReward();
                        }
                    });
                AddOptionHint(footer, RewardOptionHint.For(_run, index, known, reward));
                AddInsightButton(footer, index, known);
            }

            if (!room.IsRare || room.Options.Count == 0)
            {
                string skipLabel = room.Options.Count == 0 ? "继续" : "跳过奖励";
                stage.Add(Button(skipLabel, "room-event-secondary room-event-skip", "run-skip-reward", () =>
                {
                    if (_run.SkipReward(out var result))
                    {
                        PresentResult(result);
                    }
                }));
            }
            if (_run.SelectedCardReward != null)
            {
                OpenSelectedCardReward();
            }
        }

        private int[] ShuffleRewardOptions(IEnumerable<int> indices)
        {
            // 只洗显示索引。查阅、领取和存档仍使用原索引，重绘时顺序也保持一致。
            var order = indices.ToArray();
            var random = new RunRandom(unchecked(_run.Seed + 2_000_033L * _run.CurrentRoom.Id));
            random.Shuffle(order);
            return order;
        }

        private void OpenSelectedCardReward()
        {
            var reward = _run.SelectedCardReward;
            if (reward.RemovesCard)
            {
                var cards = _run.Deck.Cards.ToArray();
                OpenCardRewardDialog(cards.Select(card => card.Definition).ToArray(), index =>
                {
                    if (!_run.RemoveRewardCard(cards[index].InstanceId, out var result))
                        return false;
                    PresentResult(result);
                    return true;
                }, title: reward.Title, removing: true);
                return;
            }
            OpenCardRewardDialog(reward.CardChoices, index =>
            {
                if (!_run.ChooseCardReward(index, out var result))
                    return false;
                PresentResult(result);
                return true;
            }, title: reward.Title);
        }

        private void OpenCardRewardDialog(IReadOnlyList<CardDefinition> cards, Func<int, bool> choose,
            string title = null, Button opener = null, bool removing = false, bool canDefer = false)
        {
            if (_root.Q("run-card-reward-dialog") != null)
            {
                return;
            }

            var shell = _root.Q("room-event-shell");
            shell.SetEnabled(false);

            var overlay = Element("room-card-reward-overlay", "run-card-reward-dialog");
            overlay.AddToClassList("room-dialog-entering");
            var dialog = Element("room-card-reward-dialog");
            overlay.Add(dialog);
            _root.Add(overlay);
            bool closing = false;

            if (title != null)
            {
                dialog.Add(Label(title, "room-reward-dialog-title"));
            }
            var body = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            body.AddToClassList("room-reward-dialog-body");
            dialog.Add(body);
            RenderCardChoices(body, cards, index =>
            {
                if (!closing && choose(index) && canDefer)
                {
                    Close();
                }
            }, removing);
            overlay.schedule.Execute(() => overlay.RemoveFromClassList("room-dialog-entering")).StartingIn(35);

            if (opener != null)
            {
                var footer = Element("room-reward-dialog-footer");
                footer.Add(Button(canDefer ? "跳过" : "返回奖励", "room-event-secondary",
                    canDefer ? "run-reward-item-skip" : "run-close-card-reward", Close));
                dialog.Add(footer);
                overlay.RegisterCallback<KeyDownEvent>(evt =>
                {
                    if (evt.keyCode == KeyCode.Escape)
                    {
                        evt.StopPropagation();
                        Close();
                    }
                });
            }
            UiArt.AddFrame(dialog, 5f, bright: true);
            dialog.Q<Button>("run-reward-0")?.Focus();

            void Close()
            {
                if (closing)
                    return;
                closing = true;
                dialog.SetEnabled(false);
                overlay.AddToClassList("room-dialog-leaving");
                overlay.schedule.Execute(() =>
                {
                    overlay.RemoveFromHierarchy();
                    shell.SetEnabled(true);
                    (opener.enabledInHierarchy ? opener : shell.Q<Button>("run-receipt-continue"))?.Focus();
                }).StartingIn(155);
            }
        }

        private void RenderCardChoices(VisualElement stage, IReadOnlyList<CardDefinition> cards, Action<int> choose,
            bool removing)
        {
            string heading = removing ? "选择要从牌组移除的一张牌" : cards.Count == 3 ? "卡牌三选一" : "选择一张卡牌";
            stage.Add(Label(heading,
                "room-event-option-title room-event-action-heading", "run-card-reward-heading"));
            var choices = Element("room-reward-cards", "run-card-rewards");
            choices.EnableInClassList("room-removal-cards", removing);
            stage.Add(choices);
            for (int index = 0; index < cards.Count; index++)
            {
                int selected = index;
                var choice = Element("room-reward-choice", $"run-reward-card-{index}");
                choice.AddToClassList("room-reward-entering");
                choices.Add(choice);
                choice.Add(CreateRewardCard(cards[index], null));
                choice.Add(Button(removing ? "移除" : "选择", "room-event-primary room-reward-card-pick", $"run-reward-{index}",
                    () => choose(selected)));
                choice.schedule.Execute(() => choice.RemoveFromClassList("room-reward-entering"))
                    .StartingIn(55 + Math.Min(index, 2) * 36);
            }
        }

        private VisualElement CreateRewardCard(CardDefinition card, string name)
        {
            var face = Element("room-reward-card", name);
            bool rare = card.Rarity == CardRarity.Rare;
            face.EnableInClassList("is-rare", rare);
            if (!CardFrame.AddTo(face, _run.Scenario.Id))
                UiArt.AddFrame(face, 4f, bright: rare);
            face.Add(CardFrame.CreateIllustration(face, card, "room-reward-card-name", "reward-card-artwork", out var title));

            var copy = Element("room-reward-card-body");
            copy.AddToClassList("card-copy");
            face.Add(copy);
            string keywords = BattleScreenText.Keywords(card);
            string rarity = rare ? "稀有" : "普通";
            string tags = card.HasKeyword(CardKeyword.Curse) ? "诅咒 · 无法打出"
                : string.IsNullOrEmpty(keywords) ? rarity : $"{rarity} · {keywords}";
            var rarityLabel = Label(tags, "room-reward-card-rarity");
            var description = CardFrame.CreateDescription(card, _run.Scenario.BenefitName, "room-reward-card-effect");
            copy.Add(rarityLabel);
            copy.Add(description);
            CardFrame.ScaleTypography(face, title, rarityLabel, description, 0.068f);
            return face;
        }

        private bool ClaimReward(int index)
        {
            if (!_run.ChooseReward(index, out var result))
            {
                return false;
            }
            PresentResult(result);
            return true;
        }

        private string FormatStoryEffects(StoryChoice choice, bool affordable)
        {
            var effects = new List<string>();
            if (choice.FundsDelta != 0)
            {
                effects.Add($"{_run.Scenario.HealthName} {choice.FundsDelta:+#;-#}");
            }
            if (choice.InsightGain > 0)
            {
                effects.Add($"Insight +{choice.InsightGain}");
            }
            if (FormatAward(choice.Card, choice.Facility) is string award)
            {
                effects.Add(award);
            }
            if (!affordable)
            {
                effects.Add($"{_run.Scenario.HealthName}不足");
            }

            return effects.Count == 0 ? "无额外变化" : string.Join("\n", effects);
        }

        private string FormatAward(CardDefinition card, FacilityDefinition facility, int? receivedLevel = null)
        {
            var awards = new List<string>();
            if (card != null)
            {
                string effects = string.Join("\n", card.Effects.Select(effect =>
                    BattleScreenText.Effect(effect, _run.Scenario.BenefitName)));
                string keywords = BattleScreenText.Keywords(card, detailed: true);
                string details = string.IsNullOrEmpty(effects) ? string.Empty : "\n" + effects;
                if (!string.IsNullOrEmpty(keywords))
                {
                    details += "\n" + keywords;
                }

                string rarity = card.HasKeyword(CardKeyword.Curse) ? "诅咒牌"
                    : card.Rarity == CardRarity.Rare ? "稀有卡牌" : "卡牌";
                awards.Add($"获得{rarity} · {card.Name}" + details);
            }

            if (facility != null)
            {
                int level = _run.UpgradesRepeatedBonuses ? receivedLevel ?? _run.GetFacilityLevel(facility.Id) + 1 : 1;
                string caption = level > 1 ? $"{_run.Scenario.BonusName}升级" : $"获得{_run.Scenario.BonusName}";
                string name = _run.UpgradesRepeatedBonuses ? $"{facility.Name} · {level} 级" : facility.Name;
                awards.Add($"{caption} · {name}\n{BattleScreenText.Bonus(facility, _run.Scenario, level)}");
            }
            return awards.Count == 0 ? null : string.Join("\n", awards);
        }

        private void PresentResult(RoomChoiceResult result)
        {
            if (_run.Phase == RunPhase.Lost && _onDefeat != null)
            {
                _root.SetEnabled(false);
                var onDefeat = _onDefeat;
                _onDefeat = null;
                UiCurtain.Cover(_root, () => onDefeat(result));
                return;
            }

            _result = result;
            _choiceNotice = null;
            Render(animate: true);
        }

        private void RenderResult(VisualElement context, VisualElement stage)
        {
            AddContext(context, "结算结果", _result.Title, _result.Outcome, "run-choice-result-title");
            AddStoryRecall(context, _result.Outcome);
            var report = Element("room-event-report");
            if (_result.FundsDelta != 0)
            {
                report.Add(Label($"{_run.Scenario.HealthName} {_result.FundsDelta:+#;-#} · 现有 {_run.State.Funds}",
                    "room-event-result", "run-choice-result-funds"));
            }
            if (_result.InsightGain > 0)
            {
                report.Add(Label($"Insight +{_result.InsightGain} · 现有 {_run.State.Insight}",
                    "room-event-result", "run-choice-result-insight"));
            }

            if (_result.Starter != null)
            {
                report.Add(Label($"获得初始套牌 · {_result.Starter.Cards.Count} 张", "room-event-result"));
            }
            if (_result.Card != null)
            {
                report.Add(Label(_result.Card.HasKeyword(CardKeyword.Curse) ? "获得诅咒牌" : "获得卡牌", "room-event-option-title"));
                var face = CreateRewardCard(_result.Card, "run-choice-result-card");
                face.AddToClassList("room-reward-card-single");
                report.Add(face);
            }
            if (_result.RemovedCard != null)
            {
                report.Add(Label($"已移除卡牌 · {_result.RemovedCard.Name}",
                    "room-event-result", "run-choice-result-removed-card"));
            }
            string award = FormatAward(null, _result.Facility, _result.FacilityLevel);
            if (award != null)
            {
                report.Add(Label(award, "room-event-result", "run-choice-result-facility"));
            }

            if (_result.FundsDelta == 0 && _result.InsightGain == 0
                && _result.Card == null && _result.RemovedCard == null && _result.Starter == null && award == null)
            {
                report.Add(Label(_run.CurrentLevel == null ? "本次选择没有改变运营状态。" : "已记录本次抉择。", "room-event-result"));
            }

            stage.Add(report);
            string label = _run.Phase is RunPhase.Lost or RunPhase.Won ? "查看挑战结果" : "继续路线";
            stage.Add(Button(label, "room-event-primary room-event-continue", "run-choice-result-continue", ReturnToMap));
        }

        private static void AddContext(
            VisualElement context, string category, string title, string description, string titleName = null)
        {
            context.Add(Label(category, "room-event-kind"));
            context.Add(Label(title, "room-event-title", titleName));
            if (!string.IsNullOrWhiteSpace(description))
            {
                context.Add(Label(description, "room-event-narrative"));
            }
        }

        private VisualElement AddOption(
            VisualElement stage, string title, string description, string effect, string name, Action action, bool enabled = true)
        {
            var option = Element("room-event-option");
            stage.Add(option);
            option.Add(Label(title, "room-event-option-title", name + "-title"));
            if (!string.IsNullOrWhiteSpace(description))
            {
                option.Add(Label(description, "room-event-option-description"));
            }

            if (!string.IsNullOrWhiteSpace(effect))
            {
                option.Add(Label(effect, "room-event-option-effect", name + "-effect"));
            }

            var footer = Element("room-event-option-footer");
            var choose = Button("选择", "room-event-primary", name, action);
            choose.SetEnabled(enabled);
            footer.Add(choose);
            option.Add(footer);
            return footer;
        }

        private void AddInsightButton(VisualElement footer, int index, bool revealed, string subject = "效果")
        {
            var button = Button(revealed ? $"已查看{subject}" : $"查看{subject} · 1 Insight", "room-event-secondary",
                $"run-insight-option-{index}", () =>
                {
                    if (_run.RevealOption(index))
                    {
                        Vector2 offset = _options.scrollOffset;
                        _choiceNotice = null;
                        Render();
                        var updated = _options;
                        updated.schedule.Execute(() => updated.scrollOffset = offset);
                    }
                });
            button.SetEnabled(!revealed && _run.State.Insight > 0);
            footer.Insert(0, button);
        }

        private static void AddOptionHint(VisualElement footer, (string Text, bool IsImportant) hint)
        {
            if (string.IsNullOrEmpty(hint.Text))
                return;

            var label = Label(hint.Text, "room-event-option-description");
            label.AddToClassList(hint.IsImportant ? "room-event-commitment" : "room-event-reward-hint");
            footer.parent.Insert(footer.parent.childCount - 1, label);
        }

        private void ReturnToMap()
        {
            // 选择产生的检查点已由会话发出。继续只交还画面控制权，避免重复写入。
            var callback = _onReturn;
            _onReturn = null;
            _root.SetEnabled(false);
            if (callback != null)
            {
                UiCurtain.Cover(_root, callback);
            }
        }

        private static VisualElement Element(string className, string name = null)
        {
            var element = new VisualElement { name = name };
            element.AddToClassList(className);
            return element;
        }

        private static Label Label(string text, string className, string name = null)
        {
            var label = new Label(text) { name = name };
            label.AddToClassList(className);
            return label;
        }

        private Button Button(string text, string classes, string name, Action action)
        {
            var button = new Button(() =>
            {
                _audio?.PlaySound(GameSoundCue.ButtonClick);
                action();
            }) { text = text, name = name };
            foreach (string className in classes.Split(' '))
            {
                button.AddToClassList(className);
            }

            return button;
        }
    }
}
