using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Game.Content;
using Game.Contracts;
using Game.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Game.UnityUI
{
    /// <summary>显示路线和牌组，在同一局的地图、战斗和独立房间界面之间切换。</summary>
    [DisallowMultipleComponent]
    public sealed partial class RunScreen : MonoBehaviour
    {
        private const string GameTitle = "站在十字路口的人";
        private const string RoomScenePath = "Assets/Scenes/RoomEvent.unity";
        private const string FullscreenPreference = "52Game.Fullscreen";
        private const long EnterAnimationDelay = 20;
        private const long DeckCloseDuration = 130;
        private const float FloorSpacing = 96f;
        private const float BoardInset = 38f;
        private const float FirstLanePercent = 18f;
        private const float LaneSpacingPercent = 16.5f;
        private const double MusicStyleCooldownSeconds = 3d;

        private enum MenuPage
        {
            Main,
            Scenario,
            Settings,
            DiscardSave
        }

        [SerializeField] private Texture2D battleBackground = null;

        private VisualElement _root;
        private PanelSettings _ownedPanel;
        private UiTypography _typography;
        private GameAudio _audio;
        private Texture2D _menuArtwork;
        private RunSession _run;
        private RoomChoiceResult _defeatReceipt;
        private VisualElement _mapShell;
        private VisualElement _deckOverlay;
        private VisualElement _battleIntro;
        private Scene _roomScene;
        private AsyncOperation _roomOperation;
        private GameObject _battleObject;
        private ScenarioDefinition _selectedScenario = ScenarioCatalog.All[0];
        private MenuPage _menuPage;
        private bool _unreadableSave;
        private string _saveNotice;
        private string _roomNotice;
        private double _musicStyleAvailableAt;

        private void OnEnable()
        {
            _audio = GetComponent<GameAudio>();
            _menuArtwork = Resources.Load<Texture2D>("MenuArt/Crossroads");
            if (PlayerPrefs.HasKey(FullscreenPreference))
            {
                Screen.fullScreen = PlayerPrefs.GetInt(FullscreenPreference) != 0;
            }
            var document = GetComponent<UIDocument>() ?? gameObject.AddComponent<UIDocument>();
            if (document.panelSettings == null)
            {
                _ownedPanel = ScriptableObject.CreateInstance<PanelSettings>();
                _ownedPanel.themeStyleSheet = Resources.Load<ThemeStyleSheet>("BattleTheme");
                _ownedPanel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
                _ownedPanel.referenceResolution = new Vector2Int(1280, 720);
                _ownedPanel.screenMatchMode = PanelScreenMatchMode.Expand;
                document.panelSettings = _ownedPanel;
            }

            var documentRoot = document.rootVisualElement;
            if (documentRoot == null)
            {
                Debug.LogError("The map UI requires a runtime UI Toolkit panel.", this);
                return;
            }

            documentRoot.style.flexGrow = 1;
            documentRoot.pickingMode = PickingMode.Ignore;
            _root = Element("run-screen", "run-screen");
            documentRoot.Add(_root);

            var style = Resources.Load<StyleSheet>("RunMap");
            if (style != null)
            {
                _root.styleSheets.Add(style);
            }

            _typography ??= new UiTypography();
            _typography.ApplyBody(_root);

            SetRun(_run);
            Render(animate: true);
            OpenCurrentRoom();
        }

        private void OnDisable()
        {
            if (_battleObject != null)
            {
                _battleObject.SetActive(false);
                Destroy(_battleObject);
                _battleObject = null;
            }

            if (_run != null)
            {
                _run.CheckpointCreated -= SaveCheckpoint;
            }

            _root?.RemoveFromHierarchy();
            _root = null;
            _mapShell = null;
            _deckOverlay = null;
            _battleIntro = null;
            // 加载中的场景无法取消。完成回调发现地图已经销毁时会负责卸载。
            if (_roomOperation == null && _roomScene.IsValid())
            {
                CloseRoomScene();
            }
        }

        private void OnDestroy()
        {
            if (_ownedPanel != null)
            {
                Destroy(_ownedPanel);
            }
        }

        private static string SavePath
        {
            get
            {
                string directory = Application.persistentDataPath;
                // 正式 Windows 版更名后继续使用此前版本的存档目录。
                if (Application.productName == GameTitle && Application.companyName == "DefaultCompany"
                    && (Application.platform is RuntimePlatform.WindowsPlayer or RuntimePlatform.WindowsEditor))
                {
                    directory = Path.Combine(Path.GetDirectoryName(directory), "52Game_unityGUI");
                }
                return Path.Combine(directory, "52GameRun.save");
            }
        }

        private void StartGame()
        {
            _menuPage = MenuPage.Main;
            SetRun(new RunSession(_selectedScenario.Run, RunRandom.FromSystemTime()));
            _saveNotice = null;
            _roomNotice = null;
            Render(animate: true);
        }

        private void ContinueGame()
        {
            try
            {
                RunSaveData save;
                using (var stream = File.OpenRead(SavePath))
                {
                    save = RunSaveFile.Read(stream);
                }

                if (!ScenarioCatalog.TryGet(save.ScenarioId, out var scenario))
                {
                    _unreadableSave = true;
                    _saveNotice = "无法读取存档，剧本不存在。";
                    Render();
                    return;
                }

                var definition = scenario.FindRun(save.ContentRevision);
                if (definition == null)
                {
                    _unreadableSave = true;
                    _saveNotice = "无法读取存档，剧本版本不存在。";
                    Render();
                    return;
                }

                var run = RunSession.Restore(definition, save);
                _menuPage = MenuPage.Main;
                _selectedScenario = scenario;
                SetRun(run);
                _saveNotice = null;
                _roomNotice = null;
                if (run.Phase == RunPhase.Lost && run.PhaseRetryCheckpoint == null)
                {
                    DeleteFailedSave();
                }
                Render(animate: true);
                OpenCurrentRoom();
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException
                || exception is InvalidDataException || exception is ArgumentException
                || exception is InvalidOperationException)
            {
                _unreadableSave = exception is InvalidDataException or ArgumentException or InvalidOperationException;
                _saveNotice = "无法读取存档，请检查文件权限或存档版本。";
                Debug.LogWarning(exception.Message, this);
                Render();
            }
        }

        private void SetRun(RunSession run)
        {
            if (!ReferenceEquals(_run, run))
            {
                _defeatReceipt = null;
            }
            if (_run != null)
            {
                _run.CheckpointCreated -= SaveCheckpoint;
            }

            _run = run;
            if (_run != null && !_run.IsPractice)
            {
                _run.CheckpointCreated += SaveCheckpoint;
            }
        }

        private void SaveCheckpoint(RunSaveData save)
        {
            // 失败时在展示结局前写入区域起点，或清除无法重试的存档。
            if (_run?.Phase == RunPhase.Lost)
            {
                save = _run.PhaseRetryCheckpoint;
                if (save == null)
                {
                    DeleteFailedSave();
                    return;
                }
            }

            try
            {
                string path = SavePath;
                string temporary = path + ".tmp";
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                using (var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    RunSaveFile.Write(stream, save);
                    stream.Flush(true);
                }

                if (File.Exists(path))
                {
                    File.Replace(temporary, path, null);
                }
                else
                {
                    File.Move(temporary, path);
                }

                _saveNotice = null;
                _unreadableSave = false;
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException
                || exception is NotSupportedException || exception is ArgumentException)
            {
                _saveNotice = "自动存档失败，未能更新本次房间进度。";
                Debug.LogWarning(exception.Message, this);
            }
        }

        private void DeleteFailedSave()
        {
            if (!TryDeleteSave())
            {
                _unreadableSave = true;
                _saveNotice = "无法删除失败存档，请检查文件权限。";
            }
        }

        private bool TryDeleteSave()
        {
            try
            {
                File.Delete(SavePath);
                File.Delete(SavePath + ".tmp");
                _saveNotice = null;
                _unreadableSave = false;
                return true;
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                Debug.LogWarning(exception.Message, this);
                return false;
            }
        }

        private void Render(bool animate = false)
        {
            var cue = _run?.Phase switch
            {
                null => GameMusicCue.Menu,
                RunPhase.Lost when _run.UsesUnifiedEndings => GameMusicCue.Map,
                RunPhase.Won or RunPhase.Lost or RunPhase.BossDefeatEnding => GameMusicCue.Ending,
                _ => GameMusicCue.Map
            };
            _audio?.PlayMusic(cue, _run?.Scenario.Id);
            _root.Clear();
            _root.EnableInClassList("run-title-screen", _run == null);
            _root.EnableInClassList("has-menu-art", _run == null && _menuArtwork != null);
            if (_run == null)
            {
                if (_menuArtwork)
                {
                    var backdrop = new Image
                    {
                        name = "run-menu-backdrop",
                        image = _menuArtwork,
                        scaleMode = ScaleMode.ScaleAndCrop,
                        pickingMode = PickingMode.Ignore
                    };
                    backdrop.AddToClassList("run-menu-backdrop");
                    _root.Add(backdrop);
                }
                else
                {
                    _root.Add(UiArt.MenuEmblem());
                }
                UiArt.AddFrame(_root, 18f, bright: !_menuArtwork);
            }
            _deckOverlay = null;
            _mapShell = Element("run-shell");
            _root.Add(_mapShell);

            if (_run != null)
            {
                var total = Element("run-goal-strip");
                total.Add(Label($"累计{_run.Scenario.BenefitName}", "run-goal-caption"));
                var value = Label(TotalBenefitProgress(), "run-goal-value", "run-total-benefit");
                _typography.ApplyHudNumber(value);
                total.Add(value);
                total.EnableInClassList("run-goal-reached", _run.TotalBenefitTarget > 0 && _run.ReachedTotalBenefitTarget);
                _mapShell.Add(total);
            }

            if (_run == null)
            {
                RenderMenu(_mapShell);
            }
            else
            {
                var header = Element("run-header");
                _mapShell.Add(header);
                RenderMapHeader(header);
                bool practiceEnded = _run.IsPractice && (_run.Phase is RunPhase.Won or RunPhase.Lost);
                if (!practiceEnded)
                    RenderMap(_mapShell);
                if (practiceEnded)
                {
                    RenderTutorialResult(_mapShell);
                }
                else if (_run.UsesUnifiedEndings && (_run.Phase is RunPhase.Won or RunPhase.Lost or RunPhase.BossDefeatEnding))
                {
                    RenderUnifiedEnding();
                }
                else if (_run.Scenario.Id == "ecology" && (_run.Phase is RunPhase.Won or RunPhase.Lost))
                {
                    RenderEcologyEnding();
                }
                else if (_run.HasGradedEnding && (_run.Phase is RunPhase.Won or RunPhase.Lost))
                {
                    var ending = GradedScenarioEnding.ForRun(_run);
                    bool lost = _run.Phase == RunPhase.Lost;
                    RenderTextEnding(ending.Title, ending.Narrative, lost, CreateEndingArt(lost));
                }
                else if (_run.Phase == RunPhase.Lost)
                {
                    var scenario = _run.Scenario;
                    RenderTextEnding(scenario.Text.DefeatTitle,
                        scenario.Text.DefeatDescription ?? $"{scenario.HealthName}已归零，本次行动到此结束。", lost: true);
                }
                else
                {
                    RenderMapStatus(_mapShell);
                }
            }

            if (animate)
            {
                AnimateIn(_mapShell);
            }
        }

        private void RenderMapHeader(VisualElement header)
        {
            var identity = Element("run-header-side");
            header.Add(identity);
            identity.Add(Button(_run.IsPractice ? "退出教程" : "退出", "run-button run-back", "run-exit", ReturnToMenu));

            var title = Element("run-header-title");
            title.Add(Label(_run.Scenario.Text.RouteTitle, "run-title"));
            var current = _run.State.CurrentRoom;
            string floor = current == null ? "入口" : $"第 {current.Floor:00} 层";
            title.Add(Label(floor, "run-route-context", "run-current-room"));
            identity.Add(title);

            var actions = Element("run-header-side run-header-actions");
            header.Add(actions);
            var hud = Element("run-hud");
            actions.Add(hud);
            hud.Add(CreateHudReadout(_run.Scenario.HealthName, _run.State.Funds, "run-funds"));
            hud.Add(CreateHudReadout("Insight", _run.State.Insight, "run-insight"));
            int cardCount = _run.State.Deck?.Cards.Count ?? 0;
            var deck = Button($"牌组 {cardCount}", "run-button run-deck-button", "run-open-deck", OpenDeck);
            actions.Add(deck);
            int bonusCount = _run.Facilities.Select(bonus => bonus.Id).Distinct(StringComparer.Ordinal).Count();
            actions.Add(Button($"{_run.Scenario.BonusName} {bonusCount}", "run-button run-deck-button",
                "run-open-bonuses", OpenBonuses));
        }

        private void RenderMapStatus(VisualElement shell)
        {
            if (_saveNotice != null)
            {
                shell.Add(Label(_saveNotice, "run-save-notice", "run-save-notice"));
            }

            if (_roomNotice != null)
            {
                var actions = Element("run-status");
                actions.Add(Label(_roomNotice, "run-save-notice", "run-room-notice"));
                actions.Add(Button("重试进入", "run-button", "run-retry-room", OpenCurrentRoom));
                shell.Add(actions);
            }
            else if (_run.Phase == RunPhase.Won)
            {
                var end = Element("run-status");
                var summary = Element("run-ending-summary");
                var story = _run.Scenario.Text;
                bool reachedGoal = _run.ReachedTotalBenefitTarget;
                string title = reachedGoal ? story.VictoryTitle : "阶段性结局";
                summary.Add(Label(title, "run-heading", "run-result"));
                string outcome = reachedGoal ? "总收益达标" : "总收益未达标";
                string score = $"最终累计{_run.Scenario.BenefitName} {TotalBenefitProgress()}";
                summary.Add(Label(_run.TotalBenefitTarget > 0 ? $"{score} · {outcome}" : score, "run-route-context"));
                string narrative = reachedGoal ? story.VictoryDescription : story.PartialVictoryDescription;
                if (!string.IsNullOrEmpty(narrative))
                {
                    summary.Add(CreateEndingScroll(narrative));
                }
                end.Add(summary);
                end.Add(Button("再玩一局", "run-button run-primary", "run-restart", OpenNewGame));
                shell.Add(end);
            }
        }

        private string TotalBenefitProgress() => _run.TotalBenefitTarget > 0
            ? $"{_run.State.TotalBenefit} / {_run.TotalBenefitTarget}"
            : _run.State.TotalBenefit.ToString(CultureInfo.InvariantCulture);

        private ScrollView CreateEndingScroll(string narrative)
        {
            var scroll = new ScrollView(ScrollViewMode.Vertical)
            {
                name = "run-ending-scroll",
                horizontalScrollerVisibility = ScrollerVisibility.Hidden,
                verticalScrollerVisibility = ScrollerVisibility.Auto
            };
            scroll.AddToClassList("run-ending-scroll");
            scroll.Add(Label(narrative, "run-battle-intro-copy", "run-ending-copy"));
            return scroll;
        }

        private void RenderTextEnding(string title, string narrative, bool lost, Image art = null)
        {
            _mapShell.SetEnabled(false);
            var overlay = lost
                ? Element("run-battle-intro run-defeat-overlay", "run-defeat-overlay")
                : Element("run-battle-intro", "run-ending-overlay");
            _root.Add(overlay);
            var panel = Element(lost ? "run-battle-intro-content run-text-ending-panel run-defeat-panel"
                : "run-battle-intro-content run-text-ending-panel", "run-ending-panel");
            overlay.Add(panel);
            var content = panel;
            if (art != null)
            {
                overlay.AddToClassList("run-technology-ending");
                overlay.RegisterCallback<GeometryChangedEvent>(evt =>
                    overlay.EnableInClassList("is-narrow", evt.newRect.width < 820f
                        || evt.newRect.width < evt.newRect.height * 1.12f));
                var illustration = Element("run-technology-ending-illustration");
                panel.Add(illustration);
                art.AddToClassList("run-technology-ending-image");
                illustration.Add(art);
                UiArt.AddFrame(illustration, 6f, bright: GradedScenarioEnding.PresentationGrade(_run) == RunEndingGrade.S);
                content = Element("run-technology-ending-copy");
                panel.Add(content);
            }

            string label = _run.UsesUnifiedEndings ? _run.EndingOutcome switch
            {
                RunEndingOutcome.BossDefeat => "失败结局",
                RunEndingOutcome.Standard => "普通结局",
                RunEndingOutcome.Perfect => "完美结局",
                _ => null
            } : lost ? "失败结局" : $"{_run.EndingGrade} 级结局";
            if (label != null)
                content.Add(Label(label, "run-battle-intro-subtitle", "run-ending-grade"));
            content.Add(Label(title, "run-battle-intro-title", "run-result"));
            if (!lost || !_run.UsesUnifiedEndings)
            {
                content.Add(Label($"最终累计{_run.Scenario.BenefitName} {TotalBenefitProgress()}", "run-battle-intro-copy"));
                if (_run.FinalEncounterScore is { } score)
                {
                    string result = score.Benefit >= score.Target ? "已通过" : "未通过";
                    content.Add(Label($"最终挑战 {score.Benefit} / {score.Target} · {result}", "run-battle-intro-copy",
                        "run-ending-boss-score"));
                }
            }
            else
            {
                content.Add(Label($"{_run.Scenario.HealthName}已归零。", "run-battle-intro-copy"));
            }
            if (!string.IsNullOrEmpty(narrative))
            {
                var copy = CreateEndingScroll(narrative);
                content.Add(copy);
                if (lost)
                    AddDefeatReceipt(copy, "run-battle-intro-copy");
            }
            if (_saveNotice != null)
            {
                content.Add(Label(_saveNotice, "run-save-notice"));
            }

            bool canRetry = _run.PhaseRetryCheckpoint != null;
            var menu = Button("返回主菜单", canRetry || !lost ? "run-button run-battle-intro-enter"
                : "run-button run-primary run-battle-intro-enter", lost ? "run-defeat-close" : "run-ending-menu", ReturnToMenu);
            var primary = menu;
            if (canRetry || !lost)
            {
                var actions = Element("run-text-ending-actions", "run-ending-actions");
                primary = canRetry
                    ? Button("重试本区域", "run-button run-primary run-battle-intro-enter", "run-retry-phase", RetryCurrentPhase)
                    : Button("再玩一局", "run-button run-primary run-battle-intro-enter", "run-restart", OpenNewGame);
                actions.Add(primary);
                actions.Add(menu);
                content.Add(actions);
            }
            else
            {
                content.Add(menu);
            }
            AnimateIn(panel);
            overlay.schedule.Execute(() => primary.Focus()).StartingIn(EnterAnimationDelay);
        }

        private void RetryCurrentPhase()
        {
            if (_run.RetryCurrentPhase() is not RunSession retry)
            {
                return;
            }

            SetRun(retry);
            _roomNotice = null;
            SaveCheckpoint(retry.Checkpoint);
            Render(animate: true);
            OpenCurrentRoom();
        }

        private void AddDefeatReceipt(ScrollView copy, string textClass)
        {
            var receipt = _defeatReceipt;
            if (receipt != null)
            {
                copy.Add(Label(receipt.Title, textClass));
                if (!string.IsNullOrEmpty(receipt.Outcome))
                {
                    copy.Add(Label(receipt.Outcome, textClass));
                }
                if (receipt.FundsDelta != 0)
                {
                    copy.Add(Label($"{_run.Scenario.HealthName} {receipt.FundsDelta:+#;-#} · 现有 0", textClass));
                }
                if (receipt.Card != null)
                {
                    copy.Add(Label($"获得卡牌 · {receipt.Card.Name}", textClass));
                }
                if (receipt.Facility != null)
                {
                    copy.Add(Label($"获得{_run.Scenario.BonusName} · {receipt.Facility.Name}", textClass));
                }
                if (receipt.InsightGain > 0)
                {
                    copy.Add(Label($"Insight +{receipt.InsightGain}", textClass));
                }
            }
        }

        private void OpenDeck()
        {
            int total = _run.State.Deck?.Cards.Count ?? 0;
            var scroll = OpenDetails($"当前牌组 · {total} 张", "run-open-deck");
            if (scroll == null)
            {
                return;
            }

            if (total == 0)
            {
                scroll.Add(Label("当前牌组为空。", "run-deck-info"));
                return;
            }

            // 只读局外牌组，不使用任何抽牌堆实例或洗牌顺序。
            scroll.parent.AddToClassList("run-card-drawer");
            var grid = Element("card-browse-grid");
            scroll.Add(grid);
            var groups = _run.State.Deck.Cards.GroupBy(card => card.Definition.Id, StringComparer.Ordinal)
                .OrderBy(group => group.First().Definition.Name, StringComparer.CurrentCulture);
            foreach (var group in groups)
            {
                grid.Add(CardFrame.CreateBrowseTile(group.First().Definition, _run.Scenario,
                    caption: $"× {group.Count()}"));
            }
        }

        private void OpenBonuses()
        {
            var bonuses = _run.Facilities.GroupBy(bonus => bonus.Id, StringComparer.Ordinal).ToArray();
            var scroll = OpenDetails($"本局{_run.Scenario.BonusName} · {bonuses.Length} 项", "run-open-bonuses");
            if (scroll == null)
            {
                return;
            }

            if (bonuses.Length == 0)
            {
                scroll.Add(Label($"当前还没有{_run.Scenario.BonusName}。", "run-deck-info"));
                return;
            }

            foreach (var group in bonuses)
            {
                var bonus = group.First();
                int level = group.Count();
                var entry = Element("run-deck-card", $"run-bonus-{bonus.Id}");
                string name = _run.UpgradesRepeatedBonuses ? $"{bonus.Name} · {level} 级" : bonus.Name;
                entry.Add(Label(name, "run-deck-name"));
                entry.Add(Label(BattleScreenText.Bonus(bonus, _run.Scenario, level), "run-deck-effect"));
                scroll.Add(entry);
            }
        }

        private ScrollView OpenDetails(string title, string openerName)
        {
            if (_deckOverlay != null || _root == null)
            {
                return null;
            }

            var overlay = Element("run-deck-overlay", "run-deck-overlay");
            _deckOverlay = overlay;
            _root.Add(overlay);
            _mapShell.SetEnabled(false);

            var drawer = Element("run-deck-drawer", "run-deck-drawer");
            overlay.Add(drawer);
            var header = Element("run-deck-header");
            drawer.Add(header);
            header.Add(Label(title, "run-deck-title"));

            var dismiss = Button("关闭", "run-button run-deck-close", "run-close-deck",
                () => CloseDeck(overlay, drawer, openerName));
            header.Add(dismiss);
            overlay.RegisterCallback<ClickEvent>(evt =>
            {
                if (ReferenceEquals(evt.target, overlay))
                {
                    CloseDeck(overlay, drawer, openerName);
                }
            });
            overlay.RegisterCallback<KeyDownEvent>(evt =>
            {
                if (evt.keyCode == KeyCode.Escape)
                {
                    evt.StopPropagation();
                    CloseDeck(overlay, drawer, openerName);
                }
            });

            var scroll = new ScrollView(ScrollViewMode.Vertical) { name = "run-deck-scroll" };
            scroll.AddToClassList("run-deck-scroll");
            scroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            drawer.Add(scroll);
            AnimateIn(drawer);
            dismiss.Focus();
            return scroll;
        }

        private void CloseDeck(VisualElement overlay, VisualElement drawer, string openerName)
        {
            if (_deckOverlay != overlay || drawer.ClassListContains("run-leaving"))
            {
                return;
            }

            drawer.AddToClassList("run-leaving");
            drawer.SetEnabled(false);
            overlay.schedule.Execute(() =>
            {
                overlay.RemoveFromHierarchy();
                _deckOverlay = null;
                _mapShell.SetEnabled(true);
                _mapShell.Q<Button>(openerName)?.Focus();
            }).StartingIn(DeckCloseDuration);
        }

        private static void AnimateIn(VisualElement element)
        {
            element.AddToClassList("run-entering");
            element.schedule.Execute(() => element.RemoveFromClassList("run-entering"))
                .StartingIn(EnterAnimationDelay);
        }

        private VisualElement CreateHudReadout(string caption, int value, string name)
        {
            var readout = Element($"run-readout {name}");
            readout.Add(Label(caption, "run-hud-caption"));
            var number = Label(value.ToString(CultureInfo.InvariantCulture), "run-hud-number", name);
            _typography.ApplyHudNumber(number);
            readout.Add(number);
            return readout;
        }

        private void RenderMenu(VisualElement shell)
        {
            var menuArea = Element("run-menu-area");
            shell.Add(menuArea);
            var title = Label(GameTitle, "run-front-title", "run-front-title");
            title.EnableInClassList("is-compact-title", _menuPage != MenuPage.Main);
            menuArea.Add(title);
            var menu = Element("run-panel run-menu");
            menuArea.Add(menu);
            switch (_menuPage)
            {
                case MenuPage.Scenario:
                    RenderScenarioMenu(menu);
                    break;
                case MenuPage.Settings:
                    RenderSettings(menu);
                    break;
                case MenuPage.DiscardSave:
                    RenderDiscardSave(menu);
                    break;
                default:
                    menuArea.AddToClassList("run-main-menu-area");
                    menu.AddToClassList("run-main-menu");
                    RenderMainMenu(menu);
                    break;
            }
            UiArt.AddFrame(menu, 4f, bright: _menuPage == MenuPage.Main);
        }

        private void RenderMainMenu(VisualElement menu)
        {
            bool hasSave = File.Exists(SavePath);
            if (hasSave && !_unreadableSave)
            {
                menu.Add(Button("继续游戏", "run-button run-primary run-menu-action", "continue-game", ContinueGame));
            }
            else
            {
                menu.Add(Button("新游戏", "run-button run-primary run-menu-action", "new-game", OpenNewGame));
            }
            if (hasSave)
            {
                menu.Add(Button("放弃存档", "run-button run-menu-action", "discard-save",
                    () => ShowMenuPage(MenuPage.DiscardSave)));
            }
            menu.Add(Button("新手教程", "run-button run-menu-action", "new-player-tutorial", StartTutorial));
            menu.Add(Button("卡牌图鉴", "run-button run-menu-action", "open-card-catalog", OpenCardCatalog));
#if UNITY_EDITOR || GAME52_TEST_LEVEL
            if (BattleScreen.CanOpenTestLevel())
                menu.Add(Button("测试关卡", "run-button run-menu-action", "open-test-level", BattleScreen.OpenTestLevel));
#endif
            menu.Add(Button("设置", "run-button run-menu-action", "game-settings", () => ShowMenuPage(MenuPage.Settings)));
            menu.Add(Button("退出", "run-button run-menu-action", "quit-game", QuitGame));
            AddMusicStyleSlider(menu);
            if (_saveNotice != null)
            {
                menu.Add(Label(_saveNotice, "run-save-notice", "run-save-notice"));
            }
        }

        private void AddMusicStyleSlider(VisualElement menu)
        {
            var style = Element("run-music-style");
            style.Add(Label("音乐风格", "run-music-style-title"));
            var row = Element("run-music-style-row");
            var rail = Element("run-music-style-rail");
            rail.pickingMode = PickingMode.Ignore;
            var thumb = Element("run-music-style-thumb");
            thumb.pickingMode = PickingMode.Ignore;
            rail.Add(thumb);
            row.Add(rail);
            var hard = Label("Hard Style", "run-music-style-option");
            var soft = Label("Soft Style", "run-music-style-option run-music-style-option-soft");
            hard.pickingMode = soft.pickingMode = PickingMode.Ignore;
            var slider = new SliderInt((int)GameMusicStyle.Hard, (int)GameMusicStyle.Soft)
            {
                name = "music-style-slider",
                tooltip = "拖动金色滑块切换配乐风格"
            };
            slider.AddToClassList("run-music-style-slider");
            slider.SetValueWithoutNotify((int)GameAudio.MusicStyle);
            UpdateLabels(GameAudio.MusicStyle);
            slider.RegisterCallback<FocusInEvent>(_ => row.AddToClassList("is-focused"));
            slider.RegisterCallback<FocusOutEvent>(_ => row.RemoveFromClassList("is-focused"));
            slider.RegisterValueChangedCallback(change =>
            {
                double now = Time.realtimeSinceStartupAsDouble;
                if (now < _musicStyleAvailableAt)
                {
                    slider.SetValueWithoutNotify((int)GameAudio.MusicStyle);
                    return;
                }

                _musicStyleAvailableAt = now + MusicStyleCooldownSeconds;
                var selected = (GameMusicStyle)change.newValue;
                GameAudio.MusicStyle = selected;
                UpdateLabels(selected);
                _audio?.PlayMusic(GameMusicCue.Menu);
                UpdateCooldown();
            });
            row.Add(hard);
            row.Add(soft);
            row.Add(slider);
            style.Add(row);
            menu.Add(style);
            UpdateCooldown();

            void UpdateLabels(GameMusicStyle selected)
            {
                bool softSelected = selected == GameMusicStyle.Soft;
                row.EnableInClassList("is-soft", softSelected);
                hard.EnableInClassList("is-selected", !softSelected);
                soft.EnableInClassList("is-selected", softSelected);
            }

            void UpdateCooldown()
            {
                double remaining = _musicStyleAvailableAt - Time.realtimeSinceStartupAsDouble;
                slider.SetEnabled(remaining <= 0d);
                row.EnableInClassList("is-cooling-down", remaining > 0d);
                if (remaining > 0d)
                    slider.schedule.Execute(UpdateCooldown).StartingIn((long)Math.Ceiling(remaining * 1000d));
            }
        }

        private void RenderDiscardSave(VisualElement menu)
        {
            menu.Add(Label("放弃存档", "run-heading"));
            menu.Add(Label("确认后会永久删除当前进度。", "run-save-confirm-copy"));
            var cancel = Button("取消", "run-button run-menu-action", "cancel-discard-save",
                () => ShowMenuPage(MenuPage.Main));
            menu.Add(cancel);
            menu.Add(Button("确认放弃", "run-button run-menu-action run-danger", "confirm-discard-save", DiscardSave));
            cancel.Focus();
        }

        private void DiscardSave()
        {
            if (!TryDeleteSave())
            {
                _saveNotice = "无法放弃存档，请检查文件权限。";
            }
            ShowMenuPage(MenuPage.Main);
        }

        private void RenderScenarioMenu(VisualElement menu)
        {
            menu.Add(Label("选择剧本", "run-heading"));

            var scenarios = Element("run-scenarios");
            menu.Add(scenarios);
            foreach (var scenario in ScenarioCatalog.All)
            {
                var button = Button(scenario.Terms.Name, "run-button run-scenario", $"scenario-{scenario.Id}", () =>
                {
                    _selectedScenario = scenario;
                    Render();
                });
                button.EnableInClassList("selected", scenario == _selectedScenario);
                scenarios.Add(button);
            }

            menu.Add(Label(_selectedScenario.Terms.Text.Briefing, "run-scenario-briefing", "run-scenario-briefing"));

            menu.Add(Button("开始游戏", "run-button run-primary", "start-game", StartGame));
            menu.Add(Button("返回", "run-button run-secondary", "scenario-menu-back", () => ShowMenuPage(MenuPage.Main)));
        }

        private void RenderSettings(VisualElement menu)
        {
            menu.Add(Label("设置", "run-heading"));
            AddVolumeControl(menu, "BGM 音量", "settings-music", GameAudio.MusicVolumePreference,
                _audio?.MusicVolume ?? 0.7f, value =>
                {
                    if (_audio != null)
                    {
                        _audio.MusicVolume = value;
                    }
                });
            AddVolumeControl(menu, "音效音量", "settings-sound", GameAudio.SoundVolumePreference,
                _audio?.SoundVolume ?? 1f, value =>
                {
                    if (_audio != null)
                    {
                        _audio.SoundVolume = value;
                    }
                });

            var storySpeed = new SliderInt("剧情速度（字/秒）", 0, StoryPlayback.MaximumSpeed)
            {
                name = "settings-story-speed",
                showInputField = true,
                tooltip = "设为 0 可立即显示全文。",
                value = Mathf.Clamp(PlayerPrefs.GetInt(StoryPlayback.SpeedPreference, StoryPlayback.DefaultSpeed),
                    0, StoryPlayback.MaximumSpeed)
            };
            storySpeed.AddToClassList("run-settings-control");
            storySpeed.RegisterValueChangedCallback(change => PlayerPrefs.SetInt(StoryPlayback.SpeedPreference, change.newValue));
            menu.Add(storySpeed);

            var fullscreen = new Toggle("全屏")
            {
                name = "settings-fullscreen",
                value = PlayerPrefs.GetInt(FullscreenPreference, Screen.fullScreen ? 1 : 0) != 0
            };
            fullscreen.AddToClassList("run-settings-control");
            fullscreen.RegisterValueChangedCallback(change =>
            {
                Screen.fullScreen = change.newValue;
                PlayerPrefs.SetInt(FullscreenPreference, change.newValue ? 1 : 0);
            });
            menu.Add(fullscreen);
            menu.Add(Button("返回", "run-button run-secondary", "settings-menu-back", () => ShowMenuPage(MenuPage.Main)));
        }

        private static void AddVolumeControl(VisualElement menu, string title, string name, string preference,
            float defaultValue, Action<float> apply)
        {
            var slider = new SliderInt(title, 0, 100)
            {
                name = name,
                value = Mathf.RoundToInt(PlayerPrefs.GetFloat(preference, defaultValue) * 100f),
                showInputField = true
            };
            slider.AddToClassList("run-settings-control");
            slider.RegisterValueChangedCallback(change =>
            {
                float volume = change.newValue / 100f;
                PlayerPrefs.SetFloat(preference, volume);
                apply(volume);
            });
            menu.Add(slider);
        }

        private void OpenNewGame()
        {
            SetRun(null);
            ShowMenuPage(MenuPage.Scenario);
        }

        private void ShowMenuPage(MenuPage page)
        {
            if (_menuPage == MenuPage.Settings)
            {
                PlayerPrefs.Save();
            }

            _menuPage = page;
            Render(animate: true);
        }

        private static void QuitGame()
        {
            PlayerPrefs.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void RenderMap(VisualElement content)
        {
            var mapPanel = Element("run-panel run-map-panel");
            content.Add(mapPanel);

            var heading = Element("run-map-heading");
            mapPanel.Add(heading);
            int floorCount = _run.Map.Layers.Count;
            heading.Add(Label($"{floorCount} 层路线图", "run-heading"));
            var legend = Element("run-legend");
            heading.Add(legend);
            legend.Add(Label("可进入", "run-legend-available"));
            legend.Add(Label("已到达", "run-legend-visited"));
            if (_run.IsPractice)
            {
                mapPanel.Add(Label(TutorialMapHint(), "run-tutorial-hint", "run-tutorial-hint"));
            }
            else
            {
                var seed = Label($"种子 {_run.Seed.ToString(CultureInfo.InvariantCulture)}", "run-seed", "run-seed");
                seed.tooltip = "用于重现本局地图和随机结果";
                legend.Add(seed);
            }

            var scroll = new ScrollView(ScrollViewMode.Vertical) { name = "run-map-scroll" };
            scroll.AddToClassList("run-map-scroll");
            scroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            scroll.verticalScrollerVisibility = ScrollerVisibility.Auto;
            mapPanel.Add(scroll);
            UiArt.AddFrame(mapPanel, 5f, bright: true);

            var graph = Element("run-map-graph", "run-map-graph");
            graph.style.height = BoardInset * 2 + (floorCount - 1) * FloorSpacing;
            graph.generateVisualContent += DrawRoutes;
            scroll.Add(graph);

            var visited = new HashSet<int>(_run.State.Path.Select(room => room.Id));
            foreach (var floor in _run.Map.Layers)
            {
                if (floor.Count == 0)
                {
                    continue;
                }

                int level = floor[0].Floor;
                var floorNumber = Label(level.ToString("D2", CultureInfo.InvariantCulture), "run-floor-number");
                floorNumber.style.top = FloorY(level);
                floorNumber.pickingMode = PickingMode.Ignore;
                bool isAnchorFloor = floor.Count == 1 && floor[0].Kind is MapRoomKind.Start or MapRoomKind.RareReward or MapRoomKind.Boss;
                floorNumber.EnableInClassList("anchor-floor", isAnchorFloor);
                if (isAnchorFloor)
                {
                    _typography.ApplyHudNumber(floorNumber);
                }

                graph.Add(floorNumber);
                if (_run.Map.HasStages && (level - 1) % 10 == 0)
                {
                    var routeStage = RunMap.StageForFloor(level);
                    string stage = routeStage switch
                    {
                        RouteStage.Middle => "中期",
                        RouteStage.Late => "后期",
                        _ => "前期"
                    };
                    int anchor = routeStage switch
                    {
                        RouteStage.Middle => RunMap.PhasedRareFloor - 1,
                        RouteStage.Late => RunMap.PhasedFloorCount - 1,
                        _ => 0
                    };
                    string period = _run.HasGradedEnding ? _run.Map.Layers[anchor][0].Content?.Period : null;
                    bool namedStage = !string.IsNullOrWhiteSpace(period);
                    var stageLabel = Label(namedStage ? period : stage, "run-map-stage", $"run-map-stage-{level}");
                    stageLabel.EnableInClassList("run-map-stage-named", namedStage);
                    stageLabel.style.top = FloorY(level) + (namedStage ? 21f : 15f);
                    stageLabel.pickingMode = PickingMode.Ignore;
                    graph.Add(stageLabel);
                }

                foreach (var room in floor)
                {
                    var roomButton = Button(string.Empty, "run-button run-room", $"run-room-{room.Id}",
                        () => EnterRoom(room));
                    var marker = Element("run-room-marker");
                    marker.pickingMode = PickingMode.Ignore;
                    marker.generateVisualContent += context => DrawRoomMarker(context, room.Kind);
                    roomButton.Add(marker);
                    var roomLabel = Label(RoomName(room.Kind), "run-room-label");
                    roomLabel.pickingMode = PickingMode.Ignore;
                    roomButton.Add(roomLabel);
                    var chapter = _run.GetLevel(room);
                    roomButton.tooltip = chapter == null ? $"第 {room.Floor} 层 · {RoomName(room.Kind)}"
                        : $"第 {room.Floor} 层 · {chapter.Name}\n{LevelText.Subtitle(room.Kind, chapter)}";
                    if (room.Kind == MapRoomKind.Reward && _run.RewardRoomRecovery > 0)
                        roomButton.tooltip += $"\n选择奖励包可恢复最多 {_run.RewardRoomRecovery} 点{_run.Scenario.HealthName}。";
                    roomButton.style.left = Length.Percent(RoomPercent(room));
                    roomButton.style.top = FloorY(room.Floor);
                    string kindClass = room.Kind.ToString().ToLowerInvariant();
                    roomButton.AddToClassList($"run-room-{kindClass}");
                    bool available = _run.CanEnter(room.Id);
                    bool current = _run.State.CurrentRoom?.Id == room.Id;
                    roomButton.EnableInClassList("available", available);
                    roomButton.EnableInClassList("visited", visited.Contains(room.Id));
                    roomButton.EnableInClassList("current", current);
                    roomButton.SetEnabled(available);
                    graph.Add(roomButton);
                }
            }

            int focusFloor = _run.Phase == RunPhase.Map
                ? Math.Min(floorCount, _run.State.Floor + 1)
                : Math.Max(1, _run.State.Floor);
            scroll.schedule.Execute(() =>
            {
                float viewport = scroll.contentViewport.layout.height;
                if (viewport > 0)
                {
                    scroll.scrollOffset = new Vector2(0f, Mathf.Max(0f, FloorY(focusFloor) - viewport * 0.68f));
                }
            }).StartingIn(40);
        }

        private void DrawRoutes(MeshGenerationContext context)
        {
            var bounds = context.visualElement.contentRect;
            if (bounds.width <= 0f || _run == null)
            {
                return;
            }

            var painter = context.painter2D;
            DrawCartography(painter, bounds);
            var visited = new HashSet<int>(_run.State.Path.Select(room => room.Id));

            // 次要路径先画，让正要进入的路线保持最清晰。
            for (int pass = 0; pass < 2; pass++)
            {
                foreach (var floor in _run.Map.Layers)
                {
                    foreach (var room in floor)
                    {
                        foreach (int nextId in room.NextRoomIds)
                        {
                            var next = _run.Map.GetRoom(nextId);
                            bool traveled = visited.Contains(room.Id) && visited.Contains(nextId);
                            bool nextStep = _run.State.CurrentRoom?.Id == room.Id && _run.CanEnter(nextId);
                            bool highlighted = traveled || nextStep;
                            if (highlighted != (pass == 1))
                            {
                                continue;
                            }

                            var from = GraphPoint(room, bounds.width);
                            var to = GraphPoint(next, bounds.width);
                            painter.lineWidth = highlighted ? 2.2f : 1.1f;
                            painter.strokeColor = nextStep ? new Color32(218, 230, 93, 255)
                                : traveled ? new Color32(184, 181, 159, 255)
                                : new Color32(106, 121, 114, 170);
                            if (highlighted)
                            {
                                DrawLine(painter, from, to);
                            }
                            else
                            {
                                var direction = (to - from).normalized;
                                float distance = Vector2.Distance(from, to);
                                painter.BeginPath();
                                for (float step = 0f; step < distance; step += 12f)
                                {
                                    painter.MoveTo(from + step * direction);
                                    painter.LineTo(from + Mathf.Min(step + 6f, distance) * direction);
                                }

                                painter.Stroke();
                            }
                        }
                    }
                }
            }
        }

        private void DrawCartography(Painter2D painter, Rect bounds)
        {
            painter.lineWidth = 1f;
            painter.strokeColor = new Color32(141, 155, 148, 20);
            for (int floor = 1; floor <= _run.Map.Layers.Count; floor++)
            {
                float y = FloorY(floor);
                DrawLine(painter, new Vector2(45f, y), new Vector2(bounds.width - 12f, y));
            }

            painter.strokeColor = new Color32(149, 160, 145, 36);
            DrawContours(painter, new Vector2(bounds.width * 0.28f, bounds.height * 0.22f), 0.24f);
            DrawContours(painter, new Vector2(bounds.width * 0.72f, bounds.height * 0.54f), 1.17f);
            DrawContours(painter, new Vector2(bounds.width * 0.37f, bounds.height * 0.80f), 2.45f);
        }

        private static void DrawContours(Painter2D painter, Vector2 center, float phase)
        {
            const int segments = 36;
            for (int ring = 1; ring <= 7; ring++)
            {
                float radius = 23f + ring * 17f;
                painter.BeginPath();
                for (int index = 0; index < segments; index++)
                {
                    float angle = index * Mathf.PI * 2f / segments;
                    float drift = 1f + 0.11f * Mathf.Cos(angle * 3f + phase)
                        + 0.07f * Mathf.Sin(angle * 5f - phase);
                    var point = center + new Vector2(Mathf.Cos(angle + phase) * 1.25f, Mathf.Sin(angle)) * radius * drift;
                    if (index == 0)
                    {
                        painter.MoveTo(point);
                    }
                    else
                    {
                        painter.LineTo(point);
                    }
                }

                painter.ClosePath();
                painter.Stroke();
            }
        }

        private static void DrawRoomMarker(MeshGenerationContext context, MapRoomKind kind)
        {
            var painter = context.painter2D;
            var center = context.visualElement.contentRect.center;
            Color32 tint = kind switch
            {
                MapRoomKind.Start => new Color32(201, 222, 179, 255),
                MapRoomKind.Event => new Color32(215, 211, 175, 255),
                MapRoomKind.Reward => new Color32(224, 190, 128, 255),
                MapRoomKind.RareReward => new Color32(239, 206, 147, 255),
                MapRoomKind.Boss => new Color32(221, 157, 135, 255),
                _ => new Color32(180, 200, 178, 255)
            };

            painter.lineWidth = 1.25f;
            painter.strokeColor = tint;
            switch (kind)
            {
                case MapRoomKind.Start:
                    DrawPolygon(painter, center, 3, 7f);
                    break;
                case MapRoomKind.Event:
                    DrawPolygon(painter, center, 8, 6f);
                    DrawLine(painter, center - new Vector2(0f, 3f), center + new Vector2(0f, 3f));
                    break;
                case MapRoomKind.Reward:
                    DrawBox(painter, center, 5.5f);
                    DrawLine(painter, center - new Vector2(5.5f, 0f), center + new Vector2(5.5f, 0f));
                    break;
                case MapRoomKind.RareReward:
                    DrawPolygon(painter, center, 4, 7f);
                    DrawPolygon(painter, center, 4, 3.8f);
                    break;
                case MapRoomKind.Boss:
                    DrawPolygon(painter, center, 6, 7f);
                    DrawLine(painter, center - new Vector2(2.5f, 0f), center + new Vector2(2.5f, 0f));
                    break;
                default:
                    DrawPolygon(painter, center, 4, 6f);
                    break;
            }
        }

        private static void DrawPolygon(Painter2D painter, Vector2 center, int sides, float radius)
        {
            painter.BeginPath();
            painter.MoveTo(center - new Vector2(0f, radius));
            for (int side = 1; side < sides; side++)
            {
                float angle = side * Mathf.PI * 2f / sides;
                painter.LineTo(center + new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle)) * radius);
            }

            painter.ClosePath();
            painter.Stroke();
        }

        private static void DrawBox(Painter2D painter, Vector2 center, float halfSize)
        {
            painter.BeginPath();
            painter.MoveTo(center + new Vector2(-halfSize, -halfSize));
            painter.LineTo(center + new Vector2(halfSize, -halfSize));
            painter.LineTo(center + new Vector2(halfSize, halfSize));
            painter.LineTo(center + new Vector2(-halfSize, halfSize));
            painter.ClosePath();
            painter.Stroke();
        }

        private static void DrawLine(Painter2D painter, Vector2 from, Vector2 to)
        {
            painter.BeginPath();
            painter.MoveTo(from);
            painter.LineTo(to);
            painter.Stroke();
        }

        private Vector2 GraphPoint(MapRoom room, float width)
        {
            return new Vector2(width * RoomPercent(room) / 100f, FloorY(room.Floor));
        }

        private void EnterRoom(MapRoom room)
        {
            if (_roomOperation != null || _run == null || !_run.EnterRoom(room.Id))
            {
                return;
            }

            OpenCurrentRoom();
        }

        private void OpenCurrentRoom()
        {
            if (_root == null || _run == null || _battleObject != null || _battleIntro != null ||
                _roomOperation != null || _roomScene.IsValid())
            {
                return;
            }

            _roomNotice = null;
            if (_run.Phase == RunPhase.Encounter)
            {
                ShowEncounterIntro();
            }
            else if (RoomEventScreen.Supports(_run.Phase))
            {
                OpenRoomScene();
            }
        }

        private void OpenRoomScene(bool alreadyCovered = false)
        {
            int sceneIndex = SceneUtility.GetBuildIndexByScenePath(RoomScenePath);
            if (sceneIndex < 0)
            {
                ShowRoomFailure();
                return;
            }

            // 地图保留 RunSession 和存档订阅，房间场景只借用本局状态显示内容。
            // 加载期间禁止对地图的重复操作，待房间能显示时再隐藏地图根元素。
            var requestedRun = _run;
            _mapShell.SetEnabled(false);
            _mapShell.AddToClassList("run-loading");
            UiCurtain.Cover(_root, () => LoadRoomScene(sceneIndex, requestedRun), alreadyCovered);
        }

        private void LoadRoomScene(int sceneIndex, RunSession requestedRun)
        {
            try
            {
                _roomOperation = SceneManager.LoadSceneAsync(sceneIndex, LoadSceneMode.Additive);
            }
            catch (ArgumentException exception)
            {
                Debug.LogWarning(exception.Message, this);
            }

            if (_roomOperation == null)
            {
                ShowRoomFailure();
                return;
            }

            _roomOperation.completed += _ =>
            {
                _roomOperation = null;
                _roomScene = SceneManager.GetSceneByPath(RoomScenePath);
                if (!_roomScene.IsValid())
                {
                    if (_root != null)
                    {
                        ShowRoomFailure();
                    }
                    return;
                }

                if (_root == null || !ReferenceEquals(_run, requestedRun))
                {
                    CloseRoomScene();
                    return;
                }

                var screen = _roomScene.GetRootGameObjects()
                    .Select(root => root.GetComponentInChildren<RoomEventScreen>(true))
                    .FirstOrDefault(component => component != null);
                if (screen == null)
                {
                    _roomNotice = "房间界面加载失败。";
                    CloseRoomScene();
                    return;
                }

                _root.style.display = DisplayStyle.None;
                screen.Bind(requestedRun, CloseRoomScene, FinishRoomDefeat, _audio);
                _audio?.PlayMusic(GameMusicCue.Room, requestedRun.Scenario.Id);
            };
        }

        private void FinishRoomDefeat(RoomChoiceResult receipt)
        {
            _defeatReceipt = receipt;
            CloseRoomScene();
        }

        private void CloseRoomScene()
        {
            if (_roomOperation != null)
            {
                return;
            }

            if (!_roomScene.IsValid() || !_roomScene.isLoaded)
            {
                _roomScene = default;
                RestoreMap();
                return;
            }

            _roomOperation = SceneManager.UnloadSceneAsync(_roomScene);
            if (_roomOperation == null)
            {
                _roomScene = default;
                RestoreMap();
                return;
            }

            _roomOperation.completed += _ =>
            {
                _roomOperation = null;
                _roomScene = default;
                RestoreMap();
            };
        }

        private void RestoreMap()
        {
            if (_root == null)
            {
                return;
            }

            _root.style.display = DisplayStyle.Flex;
            Render(animate: true);
            UiCurtain.Reveal(_root);
        }

        private void ShowRoomFailure()
        {
            _roomNotice = "无法打开房间界面，请重试。";
            RestoreMap();
        }

        private string EncounterTitle()
        {
            var room = _run.State.CurrentRoom;
            var text = _run.Scenario.Text;
            return _run.CurrentLevel?.Name ?? (room.Kind == MapRoomKind.Boss ? text.BossTitle : text.BattleTitle);
        }

        private void ShowEncounterIntro()
        {
            _audio?.PlaySound(GameSoundCue.BattleIntro);
            var chapter = StoryChapter.ForRoom(_run);
            var intro = Element("run-battle-intro run-battle-intro-entering", "run-battle-intro");
            intro.styleSheets.Add(Resources.Load<StyleSheet>("StoryPlayback"));
            _battleIntro = intro;
            _mapShell.SetEnabled(false);
            _root.Add(intro);

            var content = Element("run-battle-intro-content");
            intro.Add(content);
            content.Add(Label(chapter.Subtitle, "run-battle-intro-subtitle"));
            content.Add(Label(chapter.Title, "run-battle-intro-title"));
            var challenge = _run.EncounterPreview;
            content.Add(Label($"{challenge.TurnLimit} 回合 · 目标 {challenge.BenefitTarget} {challenge.Scenario.BenefitName}",
                "run-battle-intro-subtitle", "run-encounter-target"));
            if (_run.IsUnifiedFinalEncounter)
            {
                content.Add(Label($"战后仍存活时，未通过本场进入失败结局。通过后，累计{challenge.Scenario.BenefitName}达到 {_run.TotalBenefitTarget} 点进入完美结局，其余进入普通结局。",
                    "run-battle-intro-copy", "run-encounter-ending-rule"));
            }
            else if (_run.IsGradedFinalEncounter)
            {
                string rule = $"战后{challenge.Scenario.HealthName}大于 0 即可通关，结局等级按累计{challenge.Scenario.BenefitName}评定。";
                content.Add(Label(rule, "run-battle-intro-copy", "run-encounter-ending-rule"));
            }
            if (_run.GetTurnHealthCost(1) > 0)
            {
                var costs = Enumerable.Range(1, challenge.TurnLimit).Select(_run.GetTurnHealthCost);
                content.Add(Label($"各回合结算时依次扣除 {string.Join(" / ", costs)} 点{challenge.Scenario.HealthName}。",
                    "run-battle-intro-copy", "run-encounter-health-cost"));
            }
            var briefing = new ScrollView(ScrollViewMode.Vertical);
            briefing.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            briefing.AddToClassList("run-battle-intro-briefing");
            content.Add(briefing);
            StoryPlayback.AddText(briefing, chapter, "run-battle-intro-copy");

            var enter = Button("进入战斗", "run-button run-primary run-battle-intro-enter", "run-battle-intro-enter", () =>
            {
                if (_battleIntro != intro || _run.Battle == null)
                {
                    return;
                }

                content.SetEnabled(false);
                UiCurtain.Cover(intro, () =>
                {
                    _battleIntro = null;
                    OpenEncounter();
                    intro.RemoveFromHierarchy();
                });
            });
            var actions = Element("story-playback-actions");
            var showAll = StoryPlayback.ShowAllButton();
            enter.SetEnabled(false);
            actions.Add(enter);
            actions.Add(showAll);
            content.Add(actions);
            StoryPlayback.Play(intro, briefing, showAll, _audio, () =>
            {
                _run.MarkCurrentBriefingSeen();
                if (_run.PendingEncounterDecision is StoryDefinition decision)
                    ShowEncounterDecision(briefing, decision, enter);
                else
                {
                    if (_run.EncounterDecision is StoryChoice selected)
                        AddEncounterDecisionReceipt(briefing, selected);
                    enter.SetEnabled(true);
                    enter.Focus();
                }
            }, startDelay: 150, linger: 0, showImmediately: _run.HasSeenCurrentBriefing);
            intro.schedule.Execute(() =>
            {
                intro.RemoveFromClassList("run-battle-intro-entering");
                if (!enter.enabledSelf)
                    showAll.Focus();
            }).StartingIn(EnterAnimationDelay);
        }

        private void ShowEncounterDecision(ScrollView briefing, StoryDefinition decision, Button enter)
        {
            var choices = Element("run-encounter-choices", "run-encounter-choices");
            briefing.Add(choices);
            choices.Add(Label(decision.Name, "run-battle-intro-subtitle"));
            choices.Add(Label(decision.Description, "run-battle-intro-copy"));
            for (int index = 0; index < decision.Choices.Count; index++)
            {
                int option = index;
                var choice = decision.Choices[option];
                var button = Button(choice.Name, "run-button run-encounter-choice", $"run-encounter-choice-{option}", () =>
                {
                    if (!_run.ChooseEncounterDecision(option))
                        return;

                    choices.RemoveFromHierarchy();
                    AddEncounterDecisionReceipt(briefing, choice);
                    enter.SetEnabled(true);
                    enter.Focus();
                });
                choices.Add(button);
                choices.Add(Label(choice.Description, "run-battle-intro-copy"));
                if (index == 0)
                {
                    button.schedule.Execute(() =>
                    {
                        briefing.ScrollTo(button);
                        button.Focus();
                    }).StartingIn(1);
                }
            }
        }

        private void AddEncounterDecisionReceipt(ScrollView briefing, StoryChoice choice)
        {
            briefing.Add(Label(choice.Name, "run-battle-intro-subtitle", "run-encounter-intent"));
            var outcome = Label(choice.Outcome, "run-battle-intro-copy");
            briefing.Add(outcome);
            outcome.schedule.Execute(() => briefing.ScrollTo(outcome)).StartingIn(1);
        }

        private void OpenEncounter()
        {
            _root.style.display = DisplayStyle.None;
            _battleObject = new GameObject("Run Battle");
            // 激活对象会触发 BattleScreen.OnEnable，先绑定本局的战斗再激活界面。
            _battleObject.SetActive(false);
            var battle = _battleObject.AddComponent<BattleScreen>();
            battle.BindEncounter(_run.Battle, EncounterTitle(), FinishEncounter, battleBackground, _run, _audio,
                _run.IsPractice ? ExitTutorialBattle : null);
            _battleObject.SetActive(true);
            _audio?.PlayMusic(GameMusicCue.Battle, _run.Scenario.Id);
        }

        private void FinishEncounter()
        {
            if (!_run.CompleteEncounter())
            {
                return;
            }

            // 先提交结果和对应存档，再播放场景交接。
            _battleObject.GetComponent<BattleScreen>().PlayExit(() =>
            {
                CloseBattleView();
                if (RoomEventScreen.Supports(_run.Phase))
                {
                    _root.style.display = DisplayStyle.Flex;
                    Render();
                    OpenRoomScene(alreadyCovered: true);
                }
                else
                {
                    RestoreMap();
                }
            });
        }

        private void CloseBattleView()
        {
            _battleObject.SetActive(false);
            Destroy(_battleObject);
            _battleObject = null;
        }

        private void ReturnToMenu()
        {
            if (_roomOperation != null)
            {
                return;
            }

            // 退出不会创建新的保存节点。继续游戏重新读取最近的进出房间检查点。
            SetRun(null);
            _menuPage = MenuPage.Main;
            _roomNotice = null;
            Render(animate: true);
        }

        private static string RoomName(MapRoomKind kind)
        {
            return kind switch
            {
                MapRoomKind.Start => "初始组",
                MapRoomKind.Reward => "奖励",
                MapRoomKind.Event => "抉择",
                MapRoomKind.RareReward => "稀有奖励",
                MapRoomKind.Boss => "首领关卡",
                _ => "挑战"
            };
        }

        private float FloorY(int floor) => BoardInset + (_run.Map.Layers.Count - floor) * FloorSpacing;

        private static float RoomPercent(MapRoom room) => room.HorizontalPosition.HasValue
            ? room.HorizontalPosition.Value * 100f : FirstLanePercent + room.Column * LaneSpacingPercent;

        private static VisualElement Element(string classes, string name = null)
        {
            var element = new VisualElement { name = name };
            SetClasses(element, classes);
            return element;
        }

        private static Label Label(string text, string classes, string name = null)
        {
            var element = new Label(text) { name = name };
            SetClasses(element, classes);
            return element;
        }

        private Button Button(string text, string classes, string name, Action action)
        {
            var button = new Button(() =>
            {
                _audio?.PlaySound(GameSoundCue.ButtonClick);
                action();
            }) { text = text, name = name };
            SetClasses(button, classes);
            return button;
        }

        private static void SetClasses(VisualElement element, string classes)
        {
            foreach (string className in classes.Split(' '))
            {
                element.AddToClassList(className);
            }
        }
    }
}
