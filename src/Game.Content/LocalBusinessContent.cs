using System;
using System.Collections.Generic;
using System.Linq;
using Game.Contracts;
using Game.Core;
using static Game.Contracts.CardEffectCondition;
using static Game.Contracts.CardEffectKind;

namespace Game.Content
{
    internal static class LocalBusinessContent
    {
        internal static ScenarioDefinition Create(ScenarioDefinition previous, ScenarioTerms terms,
            CardDefinition basic, CardDefinition[] featured, CardDefinition[] common, CardDefinition[] rare,
            FacilityDefinition[] plans, (RunLevelDefinition Room, RouteStage Stage)[] rooms,
            Func<RouteStage, string> chapterIntro, RunReward removal)
        {
            var route = new RunRouteDefinition(rooms, Target, chapterIntro);
            var opening = rooms.Single(entry => entry.Room.Kind == MapRoomKind.Start).Room.Story;
            var starters = opening.Choices.Select((choice, index) =>
                new StarterSet(choice.Name, Enumerable.Repeat(basic, 5).Append(featured[index]), choice)).ToArray();
            var run = new RunDefinition(terms, starters, common, rare, plans, Array.Empty<FacilityDefinition>(),
                battleTurnLimit: 4, battleBenefitTarget: 88, bossTurnLimit: 6, bossBenefitTarget: 300,
                initialFunds: 130, battleFailureCost: 14, stories: rooms
                    .Where(entry => entry.Room.Kind == MapRoomKind.Event).Select(entry => entry.Room.Story),
                contentRevision: previous.Run.ContentRevision + 1, totalBenefitTarget: 1800, scaleChallengeTargets: true,
                cardRewardChoices: 3, varyBattleTurns: true, groupRewardOptions: true, chargeHealthEachTurn: true,
                rareCardRemoval: removal, useRewardPackages: true, route: route, partialBenefitTarget: 1400,
                manualPlans: true);
            var battle = new ChallengeDefinition(terms, 3, 75, 5, starters[0].Cards);
            var history = Enumerable.Range(0, previous.Run.ContentRevision + 1).Select(previous.FindRun).ToArray();
            return new ScenarioDefinition(run, battle, history);
        }

        private static long? Target(int floor, int turns)
        {
            int perTurn = RunMap.StageForFloor(floor) switch
            {
                RouteStage.Early => 22 + floor - 2,
                RouteStage.Middle => 31 + (floor - 11) * 6 / 5,
                _ => 42 + (floor - 21) * 3 / 2
            };
            return perTurn * turns;
        }

        internal static StoryChoice Option(string name, string action, string outcome, int funds = 0,
            CardDefinition card = null, int insight = 0, FacilityDefinition plan = null, string flag = null,
            string commitment = null) => new StoryChoice(name, action, funds, card, insight, plan, outcome,
                commitmentHint: commitment, storyFlag: flag);

        internal static (RunLevelDefinition, RouteStage) Story(MapRoomKind kind, RouteStage stage, string period,
            string topic, string name, string briefing, params StoryChoice[] choices) =>
            (new RunLevelDefinition(kind, topic, period, new StoryDefinition(name, briefing, choices)), stage);

        internal static (RunLevelDefinition, RouteStage) Challenge(MapRoomKind kind, RouteStage stage, string period,
            string topic, string name, string briefing, string outcome, string setback,
            CardDefinition[] cards, StoryDefinition decision = null, long? target = null) =>
            (new RunLevelDefinition(kind, topic, period, Briefing(name, briefing), outcome,
                preferredRewardCards: cards.Select(card => card.Id), benefitTarget: target,
                setback: setback, encounterDecision: decision), stage);

        internal static (RunLevelDefinition, RouteStage) RewardRoom(MapRoomKind kind, RouteStage stage, string period,
            string topic, string name, string briefing,
            params (string Name, string Description, string Outcome, CardDefinition[] Cards)[] actions) =>
            (new RunLevelDefinition(kind, topic, period, Briefing(name, briefing),
                rewardActionNames: actions.Select(action => action.Name),
                rewardActionDetails: actions.Select(action => (action.Description, action.Outcome)),
                rewardCardGroups: actions.Select(action =>
                    (IReadOnlyList<string>)Array.AsReadOnly(action.Cards.Select(card => card.Id).ToArray())).ToArray()), stage);

        private static StoryDefinition Briefing(string name, string briefing) =>
            new StoryDefinition(name, briefing, new[] { Option("继续", "确认现场材料。", null) });

        internal static CardEffect Gain(int amount, CardEffectCondition condition = Always) =>
            new CardEffect(GainBenefit, amount, condition);
        internal static CardEffect DrawCards(int amount, CardEffectCondition condition = Always) =>
            new CardEffect(Draw, amount, condition);
        internal static CardEffect Earlier(int amount) => new CardEffect(GainBenefitPerEarlierCard, amount);
        internal static CardEffect Later(int amount) => new CardEffect(GainBenefitPerLaterCard, amount);
        internal static CardEffect PerDraw(int amount) => new CardEffect(GainBenefitPerDrawnCard, amount);
    }
}
