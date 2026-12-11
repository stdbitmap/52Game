using Game.Core;

namespace Game.Content
{
    public static class GradedScenarioEnding
    {
        public static (string Title, string Narrative) ForRun(RunSession run) => run.Scenario.Id switch
        {
            "ecology" => EcologyEnding(run),
            "culture" => BambooScenario.Ending(run),
            "economy" => HardwareScenario.Ending(run),
            _ => TechnologyEnding.ForRun(run)
        };

        public static RunEndingGrade PresentationGrade(RunSession run) => run.EndingOutcome switch
        {
            RunEndingOutcome.Perfect => RunEndingGrade.S,
            RunEndingOutcome.Standard => RunEndingGrade.A,
            _ => run.EndingGrade
        };

        private static (string Title, string Narrative) EcologyEnding(RunSession run)
        {
            var story = run.Scenario.Text;
            return run.EndingOutcome switch
            {
                RunEndingOutcome.Perfect => (story.VictoryTitle, story.VictoryDescription),
                RunEndingOutcome.Standard => ("先守住这段河", story.PartialVictoryDescription),
                _ => ("规划退回重议",
                    "主持人把复核表放回桌上。两处沟口的水样缺了涨水那天的记录，扩建和治水要用多少人也没谈拢。新规划退回重议，来年能动的只有已经批下来的巡河经费。\n\n" +
                    "周师傅把原先准备公布的用工表收起来，当面告诉工友哪些班暂时排不了。许婶留下来在旧图上圈出漏采的沟口。天快黑时，她跟你约好下次涨水就在桥头见，先把会上答不出的那一栏补上。")
            };
        }
    }
}
