using System;
using Game.Content;
using Game.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.UnityUI
{
    public sealed partial class RunScreen
    {
        private const long EndingExitDuration = 240;
        private const long EndingFocusDelay = 525;

        private void RenderUnifiedEnding()
        {
            var outcome = _run.EndingOutcome;
            if (outcome == RunEndingOutcome.None)
            {
                RenderTextEnding("失败", null, lost: true);
                return;
            }

            var ending = GradedScenarioEnding.ForRun(_run);
            RenderTextEnding(ending.Title, ending.Narrative, lost: false,
                CreateEndingArt(outcome == RunEndingOutcome.BossDefeat));
        }

        private Image CreateEndingArt(bool defeat)
        {
            var grade = GradedScenarioEnding.PresentationGrade(_run);
            var image = new Image
            {
                name = "run-ending-art",
                scaleMode = ScaleMode.ScaleAndCrop,
                pickingMode = PickingMode.Ignore
            };
            if (_run.Scenario.Id == "ecology")
            {
                string filename = defeat ? "defeat" : _run.EndingOutcome == RunEndingOutcome.Perfect ? "victory" : "partial";
                image.image = Resources.Load<Texture2D>($"EndingArt/Ecology/{filename}");
            }
            else if (_run.Scenario.Id == "technology")
            {
                string filename = defeat ? "defeat" : grade.ToString().ToLowerInvariant();
                image.image = Resources.Load<Texture2D>($"EndingArt/Technology/{filename}");
            }
            else
            {
                image.sprite = ChapterIllustration.LoadEnding(_run.Scenario.Id, grade, defeat);
            }
            return image.image || image.sprite ? image : null;
        }

        private void RenderEcologyEnding()
        {
            bool lost = _run.Phase == RunPhase.Lost;
            bool reachedGoal = _run.ReachedTotalBenefitTarget;
            string outcome = lost ? "defeat" : reachedGoal ? "victory" : "partial";
            var story = _run.Scenario.Text;
            string title = lost ? story.DefeatTitle : reachedGoal ? story.VictoryTitle : "阶段性结局";
            string narrative = lost ? story.DefeatDescription
                : reachedGoal ? story.VictoryDescription : story.PartialVictoryDescription;
            string status = lost ? $"{_run.Scenario.HealthName}耗尽" : reachedGoal ? "总收益达标" : "总收益未达标";

            _mapShell.SetEnabled(false);
            var overlay = Element($"run-ecology-ending is-{outcome} is-entering", "run-ecology-ending");
            overlay.RegisterCallback<GeometryChangedEvent>(evt =>
                overlay.EnableInClassList("is-narrow", evt.newRect.width < 820f
                    || evt.newRect.width < evt.newRect.height * 1.12f));
            _root.Add(overlay);
            var panel = Element("run-ecology-ending-panel", "run-ending-panel");
            overlay.Add(panel);

            var illustration = Element("run-ecology-ending-illustration");
            panel.Add(illustration);
            var art = new Image
            {
                name = "run-ending-art",
                image = Resources.Load<Texture2D>($"EndingArt/Ecology/{outcome}"),
                scaleMode = ScaleMode.ScaleAndCrop,
                pickingMode = PickingMode.Ignore
            };
            art.AddToClassList("run-ecology-ending-image");
            illustration.Add(art);
            UiArt.AddFrame(illustration, 6f, bright: !lost && reachedGoal);

            var copy = Element("run-ecology-ending-copy");
            panel.Add(copy);
            copy.Add(Label("青溪镇", "run-ecology-ending-town"));
            copy.Add(Label(title, "run-ecology-ending-title", "run-result"));
            var result = Element("run-ecology-ending-result");
            result.Add(Label($"累计{_run.Scenario.BenefitName} {TotalBenefitProgress()}", "run-ecology-ending-total"));
            result.Add(Label(status, "run-ecology-ending-status"));
            copy.Add(result);

            var scroll = CreateEndingScroll(narrative);
            scroll.Q<Label>("run-ending-copy").AddToClassList("run-ecology-ending-paragraph");
            copy.Add(scroll);
            if (lost)
                AddDefeatReceipt(scroll, "run-ecology-ending-paragraph");
            if (!string.IsNullOrEmpty(_saveNotice))
                copy.Add(Label(_saveNotice, "run-save-notice"));

            var actions = Element("run-ecology-ending-actions", "run-ending-actions");
            copy.Add(actions);
            var menu = Button("返回主菜单", $"run-button run-ecology-ending-action {(lost ? "is-primary" : "is-secondary")}",
                lost ? "run-defeat-close" : "run-ending-menu", () => CloseEnding(ReturnToMenu));
            var primary = menu;
            if (!lost)
            {
                primary = Button("再玩一局", "run-button run-ecology-ending-action is-primary",
                    "run-restart", () => CloseEnding(OpenNewGame));
                actions.Add(primary);
            }
            actions.Add(menu);

            UiArt.AddFrame(panel, 4f, bright: true);
            overlay.schedule.Execute(() => overlay.RemoveFromClassList("is-entering")).StartingIn(32);
            overlay.schedule.Execute(() =>
            {
                if (!overlay.ClassListContains("is-closing"))
                    primary.Focus();
            }).StartingIn(EndingFocusDelay);

            void CloseEnding(Action next)
            {
                if (overlay.ClassListContains("is-closing"))
                    return;

                overlay.AddToClassList("is-closing");
                actions.SetEnabled(false);
                overlay.schedule.Execute(next).StartingIn(EndingExitDuration);
            }
        }
    }
}
