using Game.Core;

namespace Game.Content
{
    public static class GradedScenarioEnding
    {
        public static (string Title, string Narrative) ForRun(RunSession run) => run.Scenario.Id switch
        {
            "ecology" => EcologyEnding(run),
            "culture" => BambooScenario.Ending(run),
            "economy" when run.ContentRevision >= EconomyNarrativeEdition.Revision => EconomyNarrativeEdition.Ending(run),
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
                    "「涨水那天呢？」主持人把两处沟口的记录翻回去。两张表，偏偏都空着同一天。扩建要多少人，治水还能留下多少人，会上也没谈拢。规划退回重议，来年只剩已经批下来的巡河经费。\n\n" +
                    "周师傅收起用工表，走到门外，挨个告诉工友哪些班排不了。许婶借了支红笔，在旧图上圈出那两处沟口。\n\n「下回水一涨，我就去桥头。」她把笔还给你，「你从办公室过来，要走几分钟？」")
            };
        }
    }
}
