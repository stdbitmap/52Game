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
            1 => "沿连线进入挑战。你有两回合，试试第一回合就拿到 10 点收益。",
            2 => $"进入抉择。歇一歇能恢复{_run.Scenario.HealthName}，复盘能赚取 Insight，用来预览奖励包。",
            3 => "进入奖励房。你可以直接选包，也可以花 1 点 Insight 预览。别忘了在清单里领卡、拿方案。",
            _ => "最后一次交接需要 14 点收益。带了「交接清单」的话，先看看开场有几点。"
        };

        private void RenderTutorialResult(VisualElement shell)
        {
            var result = Element("run-panel run-tutorial-summary", "run-tutorial-result");
            shell.Add(result);
            UiArt.AddFrame(result, 6f, bright: true);
            result.Add(Label(_run.Phase == RunPhase.Won ? "教程完成" : "练习结束", "run-heading"));
            result.Add(Label($"累计收益 {_run.State.TotalBenefit}　{_run.Scenario.HealthName} {_run.State.Funds}　Insight {_run.State.Insight}",
                "run-route-context", "run-tutorial-result-metrics"));
            string plans = _run.Facilities.Count > 0
                ? $"你已获取「{_run.Facilities[0].Name}」。正式游戏里，点右上角的「方案」可以查看效果。"
                : "这次没拿到方案。下次选含「交接清单」的奖励包，再点「获取」，就能带着 2 点收益开场。";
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
