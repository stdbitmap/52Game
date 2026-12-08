using System;
using System.Linq;
using Game.Core;

namespace Game.Content
{
    internal static partial class TechnologyNarrative
    {
        internal const int Revision = 13;

        internal static RunDefinition Revise(RunDefinition previous)
        {
            var rewrites = Early().Concat(Middle()).Concat(Late())
                .ToDictionary(entry => entry.Name, entry => entry.Rewrite, StringComparer.Ordinal);
            if (rewrites.Count != previous.Route.Rooms.Count)
            {
                throw new InvalidOperationException("The technology narrative must cover every room on the route.");
            }

            var rooms = previous.Route.Rooms.Select(entry =>
                (Room: rewrites[entry.Room.Name](entry.Room), Stages: entry.Stages)).ToArray();
            var opening = rooms.Single(entry => entry.Room.Kind == MapRoomKind.Start).Room.Story;
            var starters = previous.StarterSets.Select((starter, index) =>
                new StarterSet(opening.Choices[index].Name, starter.Cards, opening.Choices[index]));
            return previous.WithRevisedRouteContent(rooms, starters);
        }

        private static (string Name, Func<RunLevelDefinition, RunLevelDefinition> Rewrite) Event(
            string name, string briefing, params (string Name, string Description, string Outcome)[] choices) =>
            (name, room =>
            {
                if (room.Story.Choices.Count != choices.Length)
                {
                    throw new InvalidOperationException($"Wrong number of narrative choices for {name}.");
                }

                var revised = room.Story.Choices.Select((choice, index) =>
                {
                    var text = choices[index];
                    return choice.WithNarrative(text.Name, text.Description, text.Outcome);
                });
                return room.WithNarrative(new StoryDefinition(name, briefing, revised, room.Story.RandomCardChoiceIndex),
                    room.Aftermath);
            });

        private static (string Name, Func<RunLevelDefinition, RunLevelDefinition> Rewrite) Fixed(
            string name, string briefing, string outcome) =>
            (name, room => room.WithNarrative(
                StoryDefinition.WithFixedCard(name, briefing, room.Story.FixedCard, outcome), room.Aftermath));

        private static (string Name, Func<RunLevelDefinition, RunLevelDefinition> Rewrite) Reward(
            string name, string briefing, params (string Name, string Description, string Outcome)[] actions) =>
            Battle(name, briefing, null, actions);

        private static (string Name, Func<RunLevelDefinition, RunLevelDefinition> Rewrite) Battle(
            string name, string briefing, string aftermath,
            params (string Name, string Description, string Outcome)[] actions) =>
            (name, room =>
            {
                var story = new StoryDefinition(name, briefing, room.Story.Choices, room.Story.RandomCardChoiceIndex);
                return actions.Length == 0
                    ? room.WithNarrative(story, aftermath)
                    : room.WithNarrative(story, aftermath,
                        actions.Select(action => action.Name),
                        actions.Select(action => (action.Description, action.Outcome)));
            });
    }
}
