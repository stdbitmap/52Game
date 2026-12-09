using Game.Core;

namespace Game.Content
{
    public static class GradedScenarioEnding
    {
        public static (string Title, string Narrative) ForRun(RunSession run) => run.Scenario.Id switch
        {
            "culture" => BambooScenario.Ending(run),
            "economy" => HardwareScenario.Ending(run),
            _ => TechnologyEnding.ForRun(run)
        };
    }
}
