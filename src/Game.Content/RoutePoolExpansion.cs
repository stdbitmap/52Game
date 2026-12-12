using System.Collections.Generic;
using System.Linq;
using Game.Contracts;
using Game.Core;

namespace Game.Content
{
    internal sealed partial class RoutePoolExpansion
    {
        private readonly RunDefinition _run;
        private readonly List<(RunLevelDefinition Room, RouteStage Stages)> _rooms = new();

        private RoutePoolExpansion(RunDefinition run) => _run = run;

        internal static ScenarioDefinition Apply(ScenarioDefinition previous)
        {
            var source = previous.Run;
            var expansion = new RoutePoolExpansion(source);
            switch (previous.Id)
            {
                case "ecology": expansion.Ecology(); break;
                case "technology": expansion.Technology(); break;
                case "culture": expansion.Culture(); break;
                case "economy": expansion.Economy(); break;
                default: return previous;
            }
            var run = source.WithRevisedRouteContent(source.Route.Rooms.Concat(expansion._rooms),
                source.StarterSets, avoidPathRepeats: true);
            return FollowupPlaytestFeedback.WithHistory(previous, run);
        }

        private CardDefinition Card(string id) => _run.CommonCards.Single(card => card.Id == id);
        private FacilityDefinition Plan(string id) => _run.CommonFacilities.Single(plan => plan.Id == id);

        private void Event(RouteStage stage, string period, string topic, string title, string briefing,
            params StoryChoice[] choices) =>
            _rooms.Add((new RunLevelDefinition(MapRoomKind.Event, topic, period,
                new StoryDefinition(title, briefing, choices)), stage));

        private void Battle(RouteStage stage, string period, string topic, string title, string briefing,
            string aftermath, string setback, string firstCard, string secondCard,
            params (string Name, string Description, string Outcome)[] actions)
        {
            var story = new StoryDefinition(title, briefing, new[] { new StoryChoice("查看安排", briefing, 0) });
            _rooms.Add((new RunLevelDefinition(MapRoomKind.Battle, topic, period, story, aftermath,
                actions.Select(action => action.Name), new[] { Card(firstCard).Id, Card(secondCard).Id },
                rewardActionDetails: actions.Select(action => (action.Description, action.Outcome)),
                setback: setback), stage));
        }
    }
}
