using Game.Content;
using Game.Core;
using UnityEngine.UIElements;

namespace Game.UnityUI
{
    public sealed partial class RunScreen
    {
        private void StartTutorial()
        {
            SetRun(BattleTutorial.CreateRun());
            _roomNotice = null;
            Render(animate: true);
        }

        private string TutorialMapHint() => _run.State.Floor switch
        {
            0 => "地图从下往上走。点击亮起的「初始组」，领取练习牌组。\n" + BattleTutorial.RoutePlanningLesson,
            1 => "沿连线进入挑战。开打前看清收益目标、回合数和生命消耗。",
            2 => "沿连线进入抉择。这里可以补充生命，或复盘赚取 Insight。",
            3 => "进入奖励房。花 1 点 Insight 预览一个包，再练习领卡和获取方案。",
            _ => "进入最后一场挑战。试试新卡，并在开场收益里查看方案有没有生效。"
        };

        private void RenderTutorialResult(VisualElement shell)
        {
            var result = Element("run-panel run-tutorial-summary", "run-tutorial-result");
            shell.Add(result);
            UiArt.AddFrame(result, 6f, bright: true);
            result.Add(Label(_run.Phase == RunPhase.Won ? "教程完成" : "练习结束", "run-heading"));
            result.Add(Label($"累计收益 {_run.State.TotalBenefit}　生命 {_run.State.Funds}　Insight {_run.State.Insight}",
                "run-route-context", "run-tutorial-result-metrics"));
            string plans = _run.Facilities.Count > 0
                ? $"已获取「{_run.Facilities[0].Name}」。可以在右上角的「方案」查看效果。"
                : "方案要在奖励清单里点「获取」。重新练习时可以试试带方案的奖励包。";
            result.Add(Label(plans, "run-tutorial-hint"));
            result.Add(Label(BattleTutorial.EarlyFinishLesson, "run-tutorial-hint", "run-tutorial-early-finish"));
            result.Add(Label(BattleTutorial.RoutePlanningLesson, "run-tutorial-hint", "run-tutorial-route-planning"));
            var actions = Element("run-tutorial-actions");
            result.Add(actions);
            actions.Add(Button("返回主菜单", "run-button run-primary", "run-tutorial-menu", ReturnToMenu));
            actions.Add(Button("重新练习", "run-button run-secondary", "run-tutorial-retry", StartTutorial));
        }

        private void ExitTutorialBattle()
        {
            CloseBattleView();
            _root.style.display = DisplayStyle.Flex;
            ReturnToMenu();
            UiCurtain.Reveal(_root);
        }
    }
}
