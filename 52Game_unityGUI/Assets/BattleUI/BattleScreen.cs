using System.Collections.Generic;
using System.Linq;
using Game.Content;
using Game.Contracts;
using Game.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.UnityUI
{
    /// <summary>将战斗快照显示在 UI Toolkit 上，并把玩家操作提交给战斗会话。</summary>
    [DisallowMultipleComponent]
    public sealed partial class BattleScreen : MonoBehaviour
    {
        private const int NoSlot = -1;
        private const int NoPointer = -1;
        private const float DragThreshold = 6f;
        private const string DragHint = "将手牌拖到空槽，拖回手牌区可撤回。";

        [SerializeField] private int seed = 52;
        [SerializeField] private string standaloneScenarioId = "technology";
        [SerializeField] private Texture2D backgroundArtwork = null;

        private readonly List<VisualElement> _slots = new List<VisualElement>(BattleSnapshot.MaxQueueCapacity);
        private readonly Dictionary<string, PlayerDeck> _scenarioDecks = new Dictionary<string, PlayerDeck>();
        private readonly Dictionary<string, TextAsset> _descriptionByAddress = new Dictionary<string, TextAsset>();
        private readonly System.Random _pileDisplayRandom = new System.Random();
        private IBattleSession _session;
        private PanelSettings _ownedPanel;
        private UiTypography _typography;
        private GameAudio _audio;
        private VisualElement _screen;
        private string _themeClass;
        private VisualElement _battleShell;
        private VisualElement _queue;
        private VisualElement _hand;
        private ScrollView _handScroll;
        private VisualElement _settlement;
        private VisualElement _dragLayer;
        private Label _round;
        private Label _roundHealth;
        private VisualElement _roundSteps;
        private Label _benefitCaption;
        private Label _benefit;
        private Label _benefitTarget;
        private VisualElement _benefitFill;
        private Label _queueCount;
        private Label _handCount;
        private Button _drawPileButton;
        private Button _discardPileButton;
        private VisualElement _pileInspector;
        private ScrollView _pileScroll;
        private VisualElement _pileContents;
        private Label _pileTitle;
        private Button _closePileButton;
        private Button _inspectDrawButton;
        private Label _insightValue;
        private Label _feedback;
        private string _feedbackMessage;
        private bool _feedbackIsError;
        private Label _settlementHeading;
        private Label _settlementTotal;
        private int _lastAnimatedResolvedTurn;
        private int _lastAnimatedImmediateCount;
        private bool _animatingTurn;
        private Button _endTurn;
        private Button _finishChallenge;
        private Button _restart;
        private Button _continue;
        private System.Action _onEncounterFinished;
        private System.Action _onPracticeExit;
        private string _encounterTitle;
        private Texture2D _encounterBackground;
        private Sprite _battleBackdrop;
        private RunSession _encounterRun;
        private ScenarioDefinition _standaloneScenario;

        private int _dragPointer = NoPointer;
        private int _dragRevision;
        private int _dragSourceSlot;
        private Vector2 _dragStart;
        private CardInstance _dragCard;
        private VisualElement _dragSource;
        private VisualElement _dragGhost;
        private VisualElement _highlight;

        /// <summary>在启用本组件前传入地图房间的战斗，沿用该局牌组和随机序列。</summary>
        public void BindEncounter(
            IBattleSession session, string title, System.Action onFinished,
            Texture2D encounterBackground = null, RunSession encounterRun = null, GameAudio audio = null,
            System.Action onPracticeExit = null)
        {
            _session = session ?? throw new System.ArgumentNullException(nameof(session));
            _encounterTitle = title;
            _onEncounterFinished = onFinished ?? throw new System.ArgumentNullException(nameof(onFinished));
            _encounterBackground = encounterBackground;
            _encounterRun = encounterRun;
            _audio = audio;
            _onPracticeExit = onPracticeExit;
        }

        private void OnEnable()
        {
            var document = GetComponent<UIDocument>();
            if (!document)
            {
                document = gameObject.AddComponent<UIDocument>();
            }

            if (!document.panelSettings)
            {
                _ownedPanel = ScriptableObject.CreateInstance<PanelSettings>();
                _ownedPanel.themeStyleSheet = Resources.Load<ThemeStyleSheet>("BattleTheme");
                _ownedPanel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
                _ownedPanel.referenceResolution = new Vector2Int(1280, 720);
                _ownedPanel.screenMatchMode = PanelScreenMatchMode.Expand;
                document.panelSettings = _ownedPanel;
            }

            if (!document.visualTreeAsset)
            {
                document.visualTreeAsset = Resources.Load<VisualTreeAsset>("BattleView");
            }

            _screen = document.rootVisualElement?.Q<VisualElement>("battle-screen");
            if (_screen == null)
            {
                Debug.LogError("BattleView.uxml is missing the battle-screen element.", this);
                return;
            }

            document.rootVisualElement.style.flexGrow = 1;
            _typography ??= new UiTypography();
            _typography.ApplyBody(_screen);
            BindElements();
            var screen = _screen;
            screen.AddToClassList("is-entering");
            // 给样式系统一帧应用起始位置，下一帧开始过渡。
            screen.schedule.Execute(() => screen.RemoveFromClassList("is-entering")).StartingIn(55);

            if (_onEncounterFinished == null)
            {
                _standaloneScenario = ScenarioCatalog.TryGet(standaloneScenarioId, out var scenario)
                    ? scenario : ScenarioCatalog.All[0];
                _audio = GetComponent<GameAudio>();
#if UNITY_EDITOR || GAME52_TEST_LEVEL
                if (Debug.isDebugBuild && gameObject.scene.path == TestLevelPath)
                {
                    AttachDebugConsole();
                    RestartDebugBattle();
                    return;
                }
#endif
                ApplyBattleBackdrop(_standaloneScenario.Id);
                StartChallenge();
                return;
            }

            ApplyBattleBackdrop(_encounterRun?.IsPractice == true ? "ecology" : _session.Snapshot.Scenario.Id);
            _screen.Q<Label>("battle-title").text = _encounterTitle;
            if (_encounterRun != null)
            {
                var floor = _screen.Q<Label>("mission-floor");
                floor.text = $"第 {_encounterRun.State.Floor:00} 层";
                floor.style.display = DisplayStyle.Flex;
            }

            _restart.style.display = DisplayStyle.None;
            if (_onPracticeExit != null)
            {
                var exit = new Button(() =>
                {
                    PlayButtonSound();
                    PlayExit(_onPracticeExit);
                }) { text = "退出教程", name = "tutorial-exit-battle" };
                exit.AddToClassList("battle-button");
                exit.AddToClassList("restart-button");
                _restart.parent.Insert(0, exit);
                _feedback.AddToClassList("tutorial-feedback");
            }
            Render(_session.Snapshot, animateHand: true, handDelay: 110);
            UiCurtain.Reveal(_screen);
        }

        private void ApplyBattleBackdrop(string scenarioId)
        {
            var target = _screen.Q<VisualElement>("battle-backdrop");
            var custom = _encounterBackground ? _encounterBackground : backgroundArtwork;
            if (_battleBackdrop)
            {
                Destroy(_battleBackdrop);
                _battleBackdrop = null;
            }
            if (custom)
            {
                _screen.RemoveFromClassList("has-technology-backdrop");
                target.style.backgroundImage = new StyleBackground(custom);
                return;
            }

            int floor = _encounterRun?.State.Floor ?? 1;
            bool usesTechnologyArt = scenarioId == "technology"
                && (_encounterRun?.HasGradedEnding ?? (_standaloneScenario?.Id == scenarioId));
            if (usesTechnologyArt)
                _battleBackdrop = BattleArt.CreateTechnologyBackdrop(floor);
            _screen.EnableInClassList("has-technology-backdrop", _battleBackdrop != null);
            if (!_battleBackdrop)
                _battleBackdrop = BattleArt.CreateBackdrop(scenarioId, floor,
                    _encounterRun?.Map.Layers.Count ?? RunMap.PhasedFloorCount,
                    useNarrativeArt: scenarioId is "culture" or "economy" && (_encounterRun?.HasGradedEnding ?? true));
            target.style.backgroundImage = _battleBackdrop ? new StyleBackground(_battleBackdrop) : StyleKeyword.Null;
        }

        private void BindElements()
        {
            _battleShell = _screen.Q<VisualElement>("battle-shell");
            _screen.Q<VisualElement>("arena-grid").generateVisualContent += DrawArena;
            _queue = _screen.Q<VisualElement>("queue");
            UiArt.AddFrame(_queue.parent, 4f, bright: true);
            _hand = _screen.Q<VisualElement>("hand");
            _handScroll = _screen.Q<ScrollView>("hand-scroll");
            _settlement = _screen.Q<VisualElement>("settlement");
            _dragLayer = _screen.Q<VisualElement>("drag-layer");
            _dragLayer.pickingMode = PickingMode.Ignore;
            _round = _screen.Q<Label>("round");
            _roundHealth = _screen.Q<Label>("round-health");
            _roundSteps = _screen.Q<VisualElement>("round-steps");
            _benefitCaption = _screen.Q<Label>("benefit-caption");
            _benefit = _screen.Q<Label>("benefit");
            _benefitTarget = _screen.Q<Label>("benefit-target");
            _benefitFill = _screen.Q<VisualElement>("benefit-fill");
            _queueCount = _screen.Q<Label>("queue-count");
            _handCount = _screen.Q<Label>("hand-count");
            _drawPileButton = _screen.Q<Button>("draw-pile-button");
            _discardPileButton = _screen.Q<Button>("discard-pile-button");
            _pileInspector = _screen.Q<VisualElement>("pile-inspector");
            _pileScroll = _screen.Q<ScrollView>("pile-scroll");
            _pileContents = _screen.Q<VisualElement>("pile-contents");
            _pileTitle = _screen.Q<Label>("pile-title");
            _closePileButton = _screen.Q<Button>("close-pile-button");
            _inspectDrawButton = _screen.Q<Button>("inspect-draw-order");
            _insightValue = _screen.Q<Label>("battle-insight");
            _feedback = _screen.Q<Label>("feedback");
            _settlementHeading = _screen.Q<Label>("settlement-heading");
            _settlementTotal = _screen.Q<Label>("settlement-total");
            _endTurn = _screen.Q<Button>("end-turn");
            _finishChallenge = _screen.Q<Button>("finish-challenge");
            _restart = _screen.Q<Button>("restart");
            _continue = _screen.Q<Button>("continue-run");

            _typography.ApplyHudNumber(_benefit);
            _typography.ApplyHudNumber(_settlementTotal);

            _screen.Query<Button>(className: "battle-button").ForEach(button => button.clicked += PlayButtonSound);
            _endTurn.clicked += EndCurrentTurn;
            _finishChallenge.clicked += FinishCurrentChallenge;
            _restart.clicked += StartChallenge;
            _continue.clicked += ContinueRun;
            _drawPileButton.clicked += OpenDrawPile;
            _discardPileButton.clicked += OpenDiscardPile;
            _closePileButton.clicked += DismissPile;
            _inspectDrawButton.clicked += InspectDrawOrder;
            _screen.RegisterCallback<GeometryChangedEvent>(UpdateLayout);
            _queue.RegisterCallback<GeometryChangedEvent>(ResizeQueue);
            _screen.RegisterCallback<PointerMoveEvent>(MoveDrag);
            _screen.RegisterCallback<PointerUpEvent>(EndDrag);
            _screen.RegisterCallback<PointerCancelEvent>(CancelDrag);
            _screen.RegisterCallback<PointerCaptureOutEvent>(LosePointer);
        }

        private static void DrawArena(MeshGenerationContext context)
        {
            // 用一块透视网格承载五个操作位，格线根据当前面板大小计算，所以不会挡住拖拽。
            Rect bounds = context.visualElement.contentRect;
            float width = bounds.width;
            float height = bounds.height;
            if (width <= 0f || height <= 0f)
            {
                return;
            }

            var painter = context.painter2D;
            Vector2 topLeft = new Vector2(width * 0.22f, height * 0.09f);
            Vector2 topRight = new Vector2(width * 0.78f, height * 0.09f);
            Vector2 bottomLeft = new Vector2(width * -0.15f, height);
            Vector2 bottomRight = new Vector2(width * 1.15f, height);

            painter.fillColor = new Color(0.11f, 0.20f, 0.22f, 0.56f);
            painter.BeginPath();
            painter.MoveTo(topLeft);
            painter.LineTo(topRight);
            painter.LineTo(bottomRight);
            painter.LineTo(bottomLeft);
            painter.ClosePath();
            painter.Fill();

            painter.strokeColor = new Color(0.66f, 0.70f, 0.57f, 0.19f);
            painter.lineWidth = 1f;
            painter.BeginPath();
            for (int column = 0; column <= 12; column++)
            {
                float position = column / 12f;
                painter.MoveTo(Vector2.Lerp(topLeft, topRight, position));
                painter.LineTo(Vector2.Lerp(bottomLeft, bottomRight, position));
            }

            for (int row = 0; row <= 8; row++)
            {
                // 远处横线更密，近处间距扩大。
                float position = row / 8f;
                position *= position;
                painter.MoveTo(Vector2.Lerp(topLeft, bottomLeft, position));
                painter.LineTo(Vector2.Lerp(topRight, bottomRight, position));
            }
            painter.Stroke();
        }

        private void UpdateLayout(GeometryChangedEvent evt)
        {
            // UI Toolkit 没有媒体查询。用实际面板尺寸保留牌坞和卡槽的操作空间。
            _screen.EnableInClassList("is-compact", evt.newRect.width <= 1100f);
            _screen.EnableInClassList("is-short", evt.newRect.height <= 640f);
        }

        private void OnDisable()
        {
            if (_screen == null)
            {
                return;
            }

            ResetDrag();
            ClosePile();
            CancelSettlementPlayback();
#if UNITY_EDITOR || GAME52_TEST_LEVEL
            DetachDebugConsole();
#endif
            _screen.Query<Button>(className: "battle-button").ForEach(button => button.clicked -= PlayButtonSound);
            _endTurn.clicked -= EndCurrentTurn;
            _finishChallenge.clicked -= FinishCurrentChallenge;
            _restart.clicked -= StartChallenge;
            _continue.clicked -= ContinueRun;
            _drawPileButton.clicked -= OpenDrawPile;
            _discardPileButton.clicked -= OpenDiscardPile;
            _closePileButton.clicked -= DismissPile;
            _inspectDrawButton.clicked -= InspectDrawOrder;
            _screen.Q<VisualElement>("arena-grid").generateVisualContent -= DrawArena;
            _screen.UnregisterCallback<GeometryChangedEvent>(UpdateLayout);
            _queue.UnregisterCallback<GeometryChangedEvent>(ResizeQueue);
            _screen.UnregisterCallback<PointerMoveEvent>(MoveDrag);
            _screen.UnregisterCallback<PointerUpEvent>(EndDrag);
            _screen.UnregisterCallback<PointerCancelEvent>(CancelDrag);
            _screen.UnregisterCallback<PointerCaptureOutEvent>(LosePointer);
            _screen = null;
        }

        private void OnDestroy()
        {
            if (_battleBackdrop)
            {
                Destroy(_battleBackdrop);
            }
            if (_ownedPanel)
            {
                Destroy(_ownedPanel);
            }
        }

        private void StartChallenge()
        {
#if UNITY_EDITOR || GAME52_TEST_LEVEL
            if (_debugChallenge != null)
            {
                RestartDebugBattle();
                return;
            }
#endif
            ResetDrag();
            var scenario = _standaloneScenario;
            _audio?.PlayMusic(GameMusicCue.Battle, scenario.Id);
            var definition = scenario.StandaloneBattle;
            _screen.Q<Label>("battle-title").text = scenario.Terms.Text.BattleTitle;

            // 重开只创建新的局内会话，同一剧本继续使用已有的局外牌组。
            if (!_scenarioDecks.TryGetValue(scenario.Id, out var deck))
            {
                deck = new PlayerDeck(definition.StartingDeck);
                _scenarioDecks.Add(scenario.Id, deck);
            }

            _session = new BattleSession(definition, seed, deck);

            _handScroll.scrollOffset = Vector2.zero;
            Render(_session.Snapshot, animateHand: true);
        }

        private void EndCurrentTurn() => Submit(new EndTurn(), _session.Snapshot.Revision);
        private void FinishCurrentChallenge() => Submit(new FinishChallenge(), _session.Snapshot.Revision);
        private void PlayButtonSound() => _audio?.PlaySound(GameSoundCue.ButtonClick);

        private void ContinueRun()
        {
            if (!_animatingTurn && _session.Snapshot.Phase != BattlePhase.Planning)
            {
                CompleteBoundEncounter();
            }
        }

        private void CompleteBoundEncounter()
        {
            var onFinished = _onEncounterFinished;
            _onEncounterFinished = null;
            onFinished?.Invoke();
        }

        internal void PlayExit(System.Action leave)
        {
            if (_animatingTurn)
            {
                // 失败先提交给单局，场景交接等已提交的结算演出播完。
                _exitAfterSettlement = leave;
                return;
            }
            _battleShell.SetEnabled(false);
            UiCurtain.Cover(_screen, leave);
        }

        private BattleResult Submit(BattleCommand command, int revision)
        {
            if (_animatingTurn)
            {
                return null;
            }

            ResetDrag();
            var before = _session.Snapshot;
            int healthBefore = _encounterRun?.State.Funds ?? 0;
            var result = _session.Execute(command, revision);
            if (result.Accepted)
            {
                bool settledTurn = result.Snapshot.LastResolvedTurn != before.LastResolvedTurn;
                if (settledTurn)
                {
                    _audio?.PlaySound(GameSoundCue.ResolveTurn);
                }
                else if (command is PlaceCard)
                {
                    _audio?.PlaySound(GameSoundCue.QueueCard);
                }

                bool spentHealth = healthBefore > (_encounterRun?.State.Funds ?? 0);
                if (result.SettlementSteps.Count > 0 && (settledTurn || command is ChooseBattleCard
                    || result.Snapshot.PendingCardChoice != null || result.SettlementSteps.Any(step => step.Effect?.CardsPushed > 0)))
                {
                    PlaySettlement(before, result, settledTurn, spentHealth);
                }
                else
                {
                    Render(result.Snapshot, animateHand: settledTurn, placedSlot: (command as PlaceCard)?.SlotIndex ?? NoSlot);
                    if (spentHealth)
                    {
                        FlashHealthCost();
                    }
                }

                if (_encounterRun?.EncounterLossEndsRun == true)
                {
                    CompleteBoundEncounter();
                }
            }
            else
            {
                // 拒绝的命令不改布局，可保留手牌滚动位置并显示具体原因。
                SetFeedback(BattleScreenText.Error(result.Error), isError: true);
            }
            return result;
        }

        private void Render(BattleSnapshot snapshot, bool animateHand = false, long handDelay = 35,
            int placedSlot = NoSlot)
        {
            ClosePile();
            bool planning = snapshot.Phase == BattlePhase.Planning;
            RenderHud(snapshot);
            _drawPileButton.text = $"抽牌堆 {snapshot.DrawCount}";
            _discardPileButton.text = $"弃牌堆 {snapshot.DiscardCount}";
            bool gradedFinal = _encounterRun?.IsGradedFinalEncounter == true;
            bool guidedPractice = _encounterRun?.IsPractice == true
                && (_encounterRun.State.Floor == BattleTutorial.FirstBattleFloor || !planning || snapshot.CanFinishEarly);
            SetFeedback(guidedPractice ? BattleTutorial.Hint(snapshot) : snapshot.Phase switch
            {
                BattlePhase.Won when gradedFinal => _encounterRun.CurrentLevel?.Aftermath ?? "最终挑战已结算。",
                BattlePhase.Lost when gradedFinal && _encounterRun.State.Funds > 0 =>
                    _encounterRun.CurrentLevel?.Setback ?? "最终挑战已结算。",
                BattlePhase.Lost when gradedFinal => $"{snapshot.Scenario.HealthName}已归零。",
                BattlePhase.Won => "挑战成功",
                BattlePhase.Lost => _encounterRun?.CurrentLevel?.Setback ?? "挑战失败，回合已用完。",
                _ when snapshot.CanFinishEarly && snapshot.Queue.Any(card => card != null) =>
                    "馈赠已使本场达标。提前完成会结算队列中剩余的牌。",
                _ when snapshot.CanFinishEarly && _encounterRun?.TotalBenefitTarget > 0 =>
                    "本场已达标，可提前完成，也可继续结算以提高累计收益。",
                _ when snapshot.CanFinishEarly => "收益已达标，可提前完成挑战。",
                _ when snapshot.ImmediateResolutions.Count > 0 => "馈赠已即时结算，这张牌已移出局内和局外牌组。",
                _ => DragHint
            });

            _endTurn.SetEnabled(planning);
            bool canContinue = !planning && _onEncounterFinished != null;
            _continue.text = gradedFinal ? "查看结局" : "继续";
            _continue.style.display = canContinue ? DisplayStyle.Flex : DisplayStyle.None;
            _endTurn.style.display = canContinue ? DisplayStyle.None : DisplayStyle.Flex;
            _finishChallenge.style.display = snapshot.CanFinishEarly ? DisplayStyle.Flex : DisplayStyle.None;

            RenderQueue(snapshot, placedSlot);
            _handCount.text = $"{snapshot.Hand.Count} / {BattleSnapshot.HandCapacity}";
            _hand.Clear();
            long entryDelay = handDelay;
            foreach (var card in snapshot.Hand)
            {
                var element = CreateInteractiveCard(card, "hand-card", NoSlot, snapshot);
                if (animateHand)
                {
                    AnimateHandEntry(element, entryDelay);
                    entryDelay += 28;
                }
                _hand.Add(element);
            }

            RenderSettlement(snapshot);
            if (snapshot.PendingCardChoice != null)
                ShowBattleCardChoice(snapshot);
        }

        private void RenderHud(BattleSnapshot snapshot)
        {
            string themeClass = $"theme-{snapshot.Scenario.Id}";
            if (_themeClass != null && _themeClass != themeClass)
            {
                _screen.RemoveFromClassList(_themeClass);
            }

            _screen.AddToClassList(themeClass);
            _themeClass = themeClass;

            _screen.EnableInClassList("state-won", snapshot.Phase == BattlePhase.Won);
            _screen.EnableInClassList("state-lost", snapshot.Phase == BattlePhase.Lost);
            UpdateInsightValue();
            _benefitCaption.text = $"收益 · {snapshot.Scenario.BenefitName}";
            ShowBenefit(snapshot.Benefit, snapshot.BenefitTarget);
            _benefitTarget.text = $"/ {snapshot.BenefitTarget}";

            ShowRound(snapshot.Turn, snapshot.TurnLimit);
            if (_encounterRun != null)
            {
                int turnCost = _encounterRun.GetTurnHealthCost(snapshot.Turn);
                _roundHealth.style.display = turnCost > 0 ? DisplayStyle.Flex : DisplayStyle.None;
                string health = $"{snapshot.Scenario.HealthName} {_encounterRun.State.Funds}";
                _roundHealth.text = snapshot.Phase == BattlePhase.Planning ? $"{health} · 结算 -{turnCost}" : health;
            }
        }

        private void ShowRound(int currentTurn, int turnLimit)
        {
            _round.text = $"第 {currentTurn} / {turnLimit} 回合";
            _roundSteps.Clear();
            for (int index = 0; index < turnLimit; index++)
            {
                int turn = index + 1;
                var step = new VisualElement { pickingMode = PickingMode.Ignore };
                step.AddToClassList("round-step");
                step.EnableInClassList("is-past", turn < currentTurn);
                step.EnableInClassList("is-current", turn == currentTurn);
                _roundSteps.Add(step);
            }
        }

        private void ShowBenefit(long benefit, long target)
        {
            _benefit.text = benefit.ToString();
            float progress = target > 0 ? Mathf.Clamp01((float)((double)benefit / target)) : 0f;
            _benefitFill.style.width = Length.Percent(progress * 100f);
            bool reached = target > 0 && benefit >= target;
            _screen.EnableInClassList("goal-reached", reached);
            _benefitFill.EnableInClassList("goal-reached", reached);
        }

        private void UpdateInsightValue()
        {
            if (_encounterRun != null)
            {
                _insightValue.style.display = DisplayStyle.Flex;
                _insightValue.text = $"Insight {_encounterRun.State.Insight}";
            }
        }

        private void OpenDrawPile()
        {
            var snapshot = _session.Snapshot;
            OpenPile("抽牌堆", snapshot.DrawCount, snapshot.DrawPileContents);
            if (_encounterRun != null && snapshot.DrawCount > 0 && snapshot.Phase == BattlePhase.Planning)
            {
                _inspectDrawButton.style.display = DisplayStyle.Flex;
                _inspectDrawButton.SetEnabled(_encounterRun.State.Insight > 0);
            }
        }

        private void InspectDrawOrder()
        {
            if (_encounterRun == null || !_encounterRun.TryInspectDrawPile(out var orderedCards))
            {
                return;
            }

            _inspectDrawButton.style.display = DisplayStyle.None;
            _pileTitle.text = "抽牌顺序";
            _pileContents.Clear();
            for (int index = 0; index < orderedCards.Count; index++)
            {
                string position = $"{index + 1:00}";
                if (index == 0)
                    position += " · 下一张";

                _pileContents.Add(CreatePileCard(orderedCards[index], position));
            }

            UpdateInsightValue();
            _pileScroll.scrollOffset = Vector2.zero;
            _closePileButton.Focus();
        }

        private void OpenDiscardPile()
        {
            var snapshot = _session.Snapshot;
            OpenPile("弃牌堆", snapshot.DiscardCount, snapshot.DiscardPileContents);
        }

        private void OpenPile(string title, int count, IReadOnlyList<PileCardSummary> cards)
        {
            ResetDrag();
            _inspectDrawButton.style.display = DisplayStyle.None;
            _pileTitle.text = $"{title} · {count} 张";
            _pileContents.Clear();

            // 只对查看用的计数副本洗牌，界面随机结果不会改变战斗牌堆。
            var shuffled = new List<PileCardSummary>(cards);
            for (int index = shuffled.Count - 1; index > 0; index--)
            {
                int other = _pileDisplayRandom.Next(index + 1);
                (shuffled[index], shuffled[other]) = (shuffled[other], shuffled[index]);
            }

            if (shuffled.Count == 0)
            {
                var empty = new Label("牌堆为空") { name = "pile-empty" };
                empty.AddToClassList("pile-empty");
                _pileContents.Add(empty);
            }
            else
            {
                foreach (var card in shuffled)
                {
                    _pileContents.Add(CreatePileCard(card.Definition, $"× {card.Count}"));
                }
            }

            ShowPilePanel();
        }

        private VisualElement CreatePileCard(CardDefinition card, string caption = null)
        {
            var tile = CardFrame.CreateBrowseTile(card, _session.Snapshot.Scenario, caption: caption);
            tile.AddToClassList("pile-card-entry");
            return tile;
        }

        private void ShowBattleCardChoice(BattleSnapshot snapshot)
        {
            var choice = snapshot.PendingCardChoice;
            _inspectDrawButton.style.display = DisplayStyle.None;
            _pileTitle.text = "选择一张弃牌";
            _closePileButton.text = "跳过";
            _pileContents.Clear();
            _pileContents.Add(CreateViewLabel($"「{choice.Trigger.Definition.Name}」· {BattleScreenText.MoveDestination(choice.Effect.Destination)}",
                "pile-choice-context"));
            foreach (var card in choice.Candidates)
            {
                var tile = CreatePileCard(card.Definition);
                var select = new Button(() =>
                {
                    PlayButtonSound();
                    Submit(new ChooseBattleCard(card.InstanceId), snapshot.Revision);
                }) { name = $"discard-choice-{card.InstanceId}", text = "选择" };
                select.AddToClassList("battle-button");
                select.AddToClassList("close-pile-button");
                select.AddToClassList("pile-choice-select");
                tile.Add(select);
                _pileContents.Add(tile);
            }

            ShowPilePanel();
            _pileContents.Q<Button>()?.Focus();
        }

        private void ShowPilePanel()
        {
            _battleShell.SetEnabled(false);
            _pileInspector.style.display = DisplayStyle.Flex;
            var inspector = _pileInspector;
            inspector.schedule.Execute(() =>
            {
                if (inspector.style.display.value == DisplayStyle.Flex)
                {
                    inspector.AddToClassList("is-visible");
                }
            }).ExecuteLater(35);
            _pileScroll.scrollOffset = Vector2.zero;
            _closePileButton.Focus();
        }

        private void DismissPile()
        {
            var snapshot = _session.Snapshot;
            if (snapshot.PendingCardChoice != null)
                Submit(new ChooseBattleCard(0), snapshot.Revision);
            else
                ClosePile();
        }

        private void ClosePile()
        {
            _pileInspector.RemoveFromClassList("is-visible");
            _pileInspector.style.display = DisplayStyle.None;
            _pileContents.Clear();
            _closePileButton.text = "关闭";
            _battleShell.SetEnabled(true);
        }

        private void SetFeedback(string message, bool isError = false)
        {
            _feedbackMessage = message;
            _feedbackIsError = isError;
            RestoreFeedback();
        }

        private void RestoreFeedback()
        {
            _feedback.text = _feedbackMessage;
            _feedback.EnableInClassList("is-error", _feedbackIsError);
        }

        private void RenderSettlement(BattleSnapshot snapshot)
        {
            _settlement.Clear();
            var turnResults = snapshot.StartOfTurnResolutions.Count == 0
                ? snapshot.ImmediateResolutions
                : snapshot.StartOfTurnResolutions.Concat(snapshot.ImmediateResolutions).ToArray();
            var currentResults = turnResults.Count > 0
                ? turnResults
                : snapshot.LastResolutions;
            _settlementTotal.text = $"+{currentResults.Sum(result => result.BenefitGained)}";
            if (currentResults.Count > 0 &&
                (_lastAnimatedResolvedTurn != snapshot.LastResolvedTurn ||
                 _lastAnimatedImmediateCount != snapshot.ImmediateResolutions.Count))
            {
                var track = _settlement;
                track.AddToClassList("is-updating");
                track.schedule.Execute(() => track.RemoveFromClassList("is-updating")).ExecuteLater(35);
            }
            _lastAnimatedResolvedTurn = snapshot.LastResolvedTurn;
            _lastAnimatedImmediateCount = snapshot.ImmediateResolutions.Count;
            string previousHeading = snapshot.LastResolvedTurn == 0
                ? "结算记录"
                : $"第 {snapshot.LastResolvedTurn} 回合结算";

            if (turnResults.Count > 0)
            {
                // 当轮开局和馈赠的结算排在一起，上一轮的队列结算列在下方。
                string heading = snapshot.StartOfTurnResolutions.Count == 0 ? "即时结算" : "开局与即时结算";
                _settlementHeading.text = $"第 {snapshot.Turn} 回合{heading}";
                foreach (var result in turnResults)
                {
                    AddSettlementEntry(result);
                }

                if (snapshot.LastResolvedTurn == 0)
                {
                    return;
                }

                _settlement.Add(CreateViewLabel(previousHeading, "settlement-group"));
            }
            else
            {
                _settlementHeading.text = previousHeading;
            }

            if (snapshot.LastResolutions.Count == 0)
            {
                string message = snapshot.LastResolvedTurn == 0 ? "尚未结算" : "本回合没有卡牌结算";
                _settlement.Add(CreateViewLabel(message, "settlement-empty"));
                return;
            }

            foreach (var result in snapshot.LastResolutions)
            {
                AddSettlementEntry(result);
            }
        }

        private void AddSettlementEntry(CardResolution result)
        {
            var entry = new VisualElement();
            entry.AddToClassList("settlement-entry");
            entry.Add(CreateViewLabel($"{result.SlotIndex + 1:00}", "settlement-index"));

            var detail = new VisualElement();
            detail.AddToClassList("settlement-detail");
            detail.Add(CreateViewLabel(result.Card.Definition.Name, "settlement-card-name"));
            var details = new List<string>();
            string keywords = BattleScreenText.Keywords(result.Card.Definition);
            if (!string.IsNullOrEmpty(keywords))
            {
                details.Add(keywords);
            }
            if (result.CardsDrawn > 0)
            {
                details.Add($"抽 {result.CardsDrawn} 张");
            }
            int moved = result.EffectResolutions.Sum(effect => effect.CardsMoved);
            int created = result.EffectResolutions.Sum(effect => effect.CardsCreated);
            int scheduled = result.EffectResolutions.Sum(effect => effect.OperationsScheduled);
            int pushed = result.EffectResolutions.Sum(effect => effect.CardsPushed);
            int capacityDelta = result.EffectResolutions.Sum(effect => effect.QueueCapacityDelta);
            int dequeued = result.EffectResolutions.Sum(effect => effect.CardsDequeued);
            if (moved > 0)
            {
                details.Add($"移 {moved} 张");
            }
            if (created > 0)
            {
                details.Add($"生成 {created} 张");
            }
            if (scheduled > 0)
            {
                details.Add($"下回合 {scheduled} 项");
            }
            if (pushed > 0)
            {
                details.Add($"压入 {pushed} 张");
            }
            if (capacityDelta != 0)
            {
                details.Add($"容量 {capacityDelta:+0;-0}");
            }
            if (dequeued > 0)
            {
                details.Add($"即时出队 {dequeued} 张");
            }
            if (details.Count > 0)
            {
                detail.Add(CreateViewLabel(string.Join(" · ", details), "settlement-meta"));
            }

            entry.Add(detail);
            entry.Add(CreateViewLabel($"+{result.BenefitGained}", "settlement-gain"));
            _settlement.Add(entry);
        }

        private static Label CreateViewLabel(string text, string className)
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.AddToClassList(className);
            return label;
        }

        private VisualElement CreateInteractiveCard(
            CardInstance card, string className, int sourceSlot, BattleSnapshot snapshot)
        {
            var element = CreateCard(card, className, snapshot);
            if (snapshot.Phase == BattlePhase.Planning)
            {
                element.RegisterCallback<PointerDownEvent>(evt => BeginDrag(evt, card, sourceSlot));
            }

            element.RegisterCallback<PointerEnterEvent>(_ => ShowCardHelp(card.Definition, snapshot.Scenario.BenefitName));
            element.RegisterCallback<PointerLeaveEvent>(_ => RestoreFeedback());

            return element;
        }

        private void ShowCardHelp(CardDefinition definition, string benefitName)
        {
            if (_animatingTurn || _dragPointer != NoPointer)
            {
                return;
            }

            string description = LoadCardResource(definition.DescriptionAddress, _descriptionByAddress)?.text.Trim();
            string keywords = BattleScreenText.Keywords(definition, detailed: true);
            var details = new[] { $"「{definition.Name}」", keywords }
                .Concat(definition.Effects.Select(effect => BattleScreenText.Effect(effect, benefitName)))
                .Append(description);
            string cardHelp = string.Join(" · ", details.Where(detail => !string.IsNullOrEmpty(detail)));
            _feedback.text = _encounterRun?.IsPractice == true ? $"{_feedbackMessage}\n{cardHelp}" : cardHelp;
            _feedback.RemoveFromClassList("is-error");
        }

        private static T LoadCardResource<T>(string address, Dictionary<string, T> resources) where T : UnityEngine.Object
        {
            if (string.IsNullOrWhiteSpace(address))
            {
                return null;
            }

            if (!resources.TryGetValue(address, out var resource))
            {
                // 地址是 Resources 下不带扩展名的资源键，缺失结果也保留以免重复加载。
                resource = Resources.Load<T>(address);
                resources.Add(address, resource);
            }

            return resource;
        }

        private VisualElement CreateCard(CardInstance card, string className, BattleSnapshot snapshot)
        {
            var element = new VisualElement { name = $"card-{card.InstanceId}" };
            element.AddToClassList("battle-card");
            element.AddToClassList(className);
            CardFrame.AddTo(element, snapshot.Scenario.Id);

            var definition = card.Definition;
            bool emergency = definition.HasKeyword(CardKeyword.Emergency);
            element.EnableInClassList("keyword-gift", definition.HasKeyword(CardKeyword.Gift));
            element.EnableInClassList("keyword-exhaust", definition.HasKeyword(CardKeyword.Exhaust));
            element.EnableInClassList("keyword-emergency", emergency);
            element.EnableInClassList("is-locked", definition.HasKeyword(CardKeyword.Curse)
                || emergency && snapshot.Turn < snapshot.TurnLimit);

            element.Add(CardFrame.CreateIllustration(element, definition, "card-name", "card-artwork", out var title));
            var body = new VisualElement { pickingMode = PickingMode.Ignore };
            body.AddToClassList("card-copy");
            body.AddToClassList("battle-card-body");
            element.Add(body);

            string tags = BattleScreenText.Keywords(definition);
            if (definition.Rarity == CardRarity.Rare)
            {
                tags = string.IsNullOrEmpty(tags) ? "稀有" : $"稀有 · {tags}";
                element.AddToClassList("rarity-rare");
            }

            Label keywords = null;
            if (!string.IsNullOrEmpty(tags))
            {
                keywords = CreateViewLabel(tags, "card-keywords");
                keywords.name = "card-keywords";
                body.Add(keywords);
            }

            var description = CardFrame.CreateDescription(definition, snapshot.Scenario.BenefitName, "card-effect");
            body.Add(description);
            CardFrame.ScaleTypography(element, title, keywords, description, 0.102f);

            return element;
        }

        private void BeginDrag(PointerDownEvent evt, CardInstance card, int sourceSlot)
        {
            if (evt.button != 0 || _animatingTurn || _dragPointer != NoPointer || !_battleShell.enabledInHierarchy)
            {
                return;
            }

            // 保存拖拽开始时的版本，落点确认后才提交命令。
            _dragPointer = evt.pointerId;
            _dragStart = evt.position;
            _dragCard = card;
            _dragSource = evt.currentTarget as VisualElement;
            _dragSourceSlot = sourceSlot;
            _dragRevision = _session.Snapshot.Revision;
            _screen.CapturePointer(evt.pointerId);
            evt.StopPropagation();
        }

        private void MoveDrag(PointerMoveEvent evt)
        {
            if (evt.pointerId != _dragPointer)
            {
                return;
            }

            Vector2 position = evt.position;
            if (_dragGhost == null && (position - _dragStart).sqrMagnitude >= DragThreshold * DragThreshold)
            {
                _dragGhost = CreateCard(_dragCard, "drag-ghost", _session.Snapshot);
                _dragSource?.AddToClassList("is-drag-source");
                _screen.AddToClassList("is-dragging");
                _dragGhost.name = "drag-ghost";
                _dragGhost.pickingMode = PickingMode.Ignore;
                _dragLayer.Add(_dragGhost);
                _audio?.PlaySound(GameSoundCue.PickUpCard);
            }

            if (_dragGhost != null)
            {
                var local = _dragLayer.WorldToLocal(position);
                _dragGhost.style.left = local.x + 12;
                _dragGhost.style.top = local.y + 12;

                int slotIndex = SlotUnder(position);
                VisualElement target = slotIndex != NoSlot && _session.Snapshot.Queue[slotIndex] == null
                    ? _slots[slotIndex]
                    : _dragSourceSlot != NoSlot && _handScroll.worldBound.Contains(position) ? _handScroll : null;
                Highlight(target);
            }

            evt.StopPropagation();
        }

        private void EndDrag(PointerUpEvent evt)
        {
            if (evt.pointerId != _dragPointer || evt.button != 0)
            {
                return;
            }

            Vector2 position = evt.position;
            bool moved = _dragGhost != null || (position - _dragStart).sqrMagnitude >= DragThreshold * DragThreshold;
            int targetSlot = SlotUnder(position);
            BattleCommand command = null;
            if (moved && targetSlot != NoSlot && targetSlot != _dragSourceSlot)
            {
                command = new PlaceCard(_dragCard.InstanceId, targetSlot);
            }
            else if (moved && _dragSourceSlot != NoSlot && _handScroll.worldBound.Contains(position))
            {
                command = new ReturnCard(_dragCard.InstanceId);
            }

            int revision = _dragRevision;
            ResetDrag();
            if (command != null)
            {
                Submit(command, revision);
            }
            evt.StopPropagation();
        }

        private void CancelDrag(PointerCancelEvent evt)
        {
            if (evt.pointerId == _dragPointer)
            {
                ResetDrag();
            }
        }

        private void LosePointer(PointerCaptureOutEvent evt)
        {
            if (evt.pointerId == _dragPointer)
            {
                ResetDrag();
            }
        }

        private int SlotUnder(Vector2 position)
        {
            for (int index = 0; index < _slots.Count; index++)
            {
                if (_slots[index].worldBound.Contains(position))
                {
                    return index;
                }
            }

            return NoSlot;
        }

        private void Highlight(VisualElement target)
        {
            if (target == _highlight)
            {
                return;
            }

            _highlight?.RemoveFromClassList("drop-target");
            _highlight = target;
            _highlight?.AddToClassList("drop-target");
        }

        private void ResetDrag()
        {
            int pointer = _dragPointer;
            _dragPointer = NoPointer;
            _dragCard = null;
            _dragSource?.RemoveFromClassList("is-drag-source");
            _dragSource = null;
            _screen?.RemoveFromClassList("is-dragging");
            _dragGhost?.RemoveFromHierarchy();
            _dragGhost = null;
            Highlight(null);

            if (pointer != NoPointer && _screen != null && _screen.HasPointerCapture(pointer))
            {
                _screen.ReleasePointer(pointer);
            }
        }
    }
}
