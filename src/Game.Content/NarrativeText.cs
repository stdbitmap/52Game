using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace Game.Content
{
    internal static class NarrativeText
    {
        internal static (string Name, Func<RunLevelDefinition, RunLevelDefinition> Rewrite) Room(
            string name, string briefing, string aftermath = null, string setback = null,
            (string Description, string Outcome)[] choices = null, (string Description, string Outcome)[] rewards = null,
            string fixedOutcome = null, string decisionBriefing = null, (string Description, string Outcome)[] decisions = null,
            string conditionalBriefing = null, IReadOnlyDictionary<int, string> conditionalOutcomes = null,
            string[] commitmentHints = null) =>
            (name, room =>
            {
                if (rewards != null && rewards.Length != room.RewardActionNames.Count)
                    throw new InvalidOperationException($"Reward text count differs from the room actions: {name}.");

                var story = room.Story;
                var rewritten = story.FixedCard != null
                    ? StoryDefinition.WithFixedCard(name, briefing, story.FixedCard, fixedOutcome ?? story.FixedOutcome)
                    : RewriteStory(story, briefing, choices, commitmentHints, conditionalOutcomes);
                var decision = room.EncounterDecision;
                if (decision != null)
                    decision = RewriteStory(decision, decisionBriefing ?? decision.Description, decisions);
                return room.WithNarrativePresentation(rewritten, aftermath, setback, rewards, decision, conditionalBriefing);
            });

        private static StoryDefinition RewriteStory(StoryDefinition story, string briefing,
            (string Description, string Outcome)[] choices, string[] commitmentHints = null,
            IReadOnlyDictionary<int, string> conditionalOutcomes = null)
        {
            if (choices != null && choices.Length != story.Choices.Count
                || commitmentHints != null && commitmentHints.Length != story.Choices.Count
                || conditionalOutcomes != null && conditionalOutcomes.Keys.Any(index => index < 0 || index >= story.Choices.Count))
                throw new InvalidOperationException($"Choice text count differs from the story options: {story.Name}.");

            return new StoryDefinition(story.Name, briefing, story.Choices.Select((choice, index) =>
            {
                var text = choices == null ? (choice.Description, choice.Outcome) : choices[index];
                string conditional = null;
                conditionalOutcomes?.TryGetValue(index, out conditional);
                return choice.WithNarrative(choice.Name, text.Description, text.Outcome, commitmentHints?[index], conditional);
            }), story.RandomCardChoiceIndex);
        }
    }
}
