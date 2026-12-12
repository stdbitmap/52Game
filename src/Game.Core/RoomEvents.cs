using System;
using System.Collections.Generic;
using System.Linq;
using Game.Contracts;

namespace Game.Core
{
    /// <summary>进入房间后需要处理的事件。</summary>
    public abstract class RoomEvent
    {
        protected RoomEvent(MapRoom room)
        {
            Room = room ?? throw new ArgumentNullException(nameof(room));
        }

        public MapRoom Room { get; }
    }

    public sealed class BattleRoomEvent : RoomEvent
    {
        internal BattleRoomEvent(MapRoom room, IBattleSession battle) : base(room)
        {
            Battle = battle;
        }

        public IBattleSession Battle { get; }
    }

    public sealed class RewardRoomEvent : RoomEvent
    {
        internal RewardRoomEvent(MapRoom room, IEnumerable<RunReward> options, bool isRare, bool showCardChoices) : base(room)
        {
            Options = new List<RunReward>(options).AsReadOnly();
            IsRare = isRare;
            ShowCardChoices = showCardChoices;
        }

        public IReadOnlyList<RunReward> Options { get; }
        public bool IsRare { get; }
        public bool ShowCardChoices { get; }
    }

    public sealed class StoryRoomEvent : RoomEvent
    {
        internal StoryRoomEvent(MapRoom room, string name, string description, IEnumerable<StoryChoice> choices,
            CardDefinition fixedCard, string fixedOutcome) : base(room)
        {
            Name = name;
            Description = description;
            Choices = new List<StoryChoice>(choices).AsReadOnly();
            FixedCard = fixedCard;
            FixedOutcome = fixedOutcome;
        }

        public string Name { get; }
        public string Description { get; }
        public IReadOnlyList<StoryChoice> Choices { get; }
        public CardDefinition FixedCard { get; }
        public string FixedOutcome { get; }
    }

    /// <summary>剧情事件的文字和选项模板。指定的选项可领取当次从普通牌池抽出的牌。</summary>
    public sealed class StoryDefinition
    {
        public StoryDefinition(string name, string description, IEnumerable<StoryChoice> choices, int randomCardChoiceIndex = -1)
        {
            Name = name;
            Description = description;
            var options = new List<StoryChoice>(choices);
            if (options.Count == 0 || options.Contains(null))
            {
                throw new ArgumentException("A story needs at least one valid choice.", nameof(choices));
            }
            if (randomCardChoiceIndex < -1 || randomCardChoiceIndex >= options.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(randomCardChoiceIndex));
            }

            Choices = options.AsReadOnly();
            RandomCardChoiceIndex = randomCardChoiceIndex;
        }

        private StoryDefinition(string name, string description, CardDefinition fixedCard, string fixedOutcome)
        {
            Name = name;
            Description = description;
            Choices = Array.Empty<StoryChoice>();
            RandomCardChoiceIndex = -1;
            FixedCard = fixedCard ?? throw new ArgumentNullException(nameof(fixedCard));
            FixedOutcome = fixedOutcome;
        }

        /// <summary>进入房间时直接获得指定卡牌，只需确认剧情即可离开。</summary>
        public static StoryDefinition WithFixedCard(string name, string description, CardDefinition card, string outcome = null) =>
            new StoryDefinition(name, description, card, outcome);

        public string Name { get; }
        public string Description { get; }
        public IReadOnlyList<StoryChoice> Choices { get; }
        public int RandomCardChoiceIndex { get; }
        public CardDefinition FixedCard { get; }
        public string FixedOutcome { get; }

        internal StoryRoomEvent CreateRoom(MapRoom room, CardDefinition randomCard)
        {
            var choices = new List<StoryChoice>(Choices);
            if (RandomCardChoiceIndex >= 0)
            {
                var choice = choices[RandomCardChoiceIndex];
                choices[RandomCardChoiceIndex] = randomCard == null
                    ? new StoryChoice("继续行动", "沿原定路线前进。", 0)
                    : choice.WithCard(randomCard);
            }

            return new StoryRoomEvent(room, Name, Description, choices, FixedCard, FixedOutcome);
        }
    }

    /// <summary>一层的关卡名称、叙事主题和方案文案。房间类型决定实际玩法。</summary>
    public sealed class RunLevelDefinition
    {
        public RunLevelDefinition(MapRoomKind kind, string topic, string period, StoryDefinition story,
            string aftermath = null, IEnumerable<string> rewardActionNames = null, IEnumerable<string> preferredRewardCards = null,
            long? benefitTarget = null, IEnumerable<(string Description, string Outcome)> rewardActionDetails = null,
            string setback = null, IReadOnlyList<IReadOnlyList<string>> rewardCardGroups = null,
            StoryDefinition encounterDecision = null,
            (string RequiredFlag, string Text)? conditionalBriefing = null)
        {
            if (benefitTarget <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(benefitTarget));
            }
            Kind = kind;
            Topic = topic;
            Period = period;
            Story = story ?? throw new ArgumentNullException(nameof(story));
            Aftermath = aftermath;
            Setback = setback;
            EncounterDecision = encounterDecision;
            RewardActionNames = new List<string>(rewardActionNames ?? Array.Empty<string>()).AsReadOnly();
            RewardActionDetails = new List<(string Description, string Outcome)>(
                rewardActionDetails ?? Array.Empty<(string, string)>()).AsReadOnly();
            PreferredRewardCards = new List<string>(preferredRewardCards ?? Array.Empty<string>()).AsReadOnly();
            RewardCardGroups = rewardCardGroups == null ? Array.Empty<IReadOnlyList<string>>()
                : Array.AsReadOnly(rewardCardGroups.Select(group =>
                    (IReadOnlyList<string>)Array.AsReadOnly(group.ToArray())).ToArray());
            if (RewardCardGroups.Count > RewardActionNames.Count)
                throw new ArgumentException("Every themed card group needs a named reward action.", nameof(rewardCardGroups));
            if (encounterDecision != null && (kind != MapRoomKind.Boss || encounterDecision.FixedCard != null
                || encounterDecision.RandomCardChoiceIndex >= 0 || encounterDecision.Choices.Any(choice =>
                    choice.Card != null || choice.FundsDelta != 0 || choice.InsightGain != 0 || choice.Facility != null)))
                throw new ArgumentException("An encounter decision can only record story choices before a boss.", nameof(encounterDecision));
            BenefitTarget = benefitTarget;
            ConditionalBriefing = conditionalBriefing;
        }

        public MapRoomKind Kind { get; }
        public string Topic { get; }
        public string Period { get; }
        public StoryDefinition Story { get; }
        public string Name => Story.Name;
        public string Aftermath { get; }
        public string Setback { get; }
        /// <summary>战前纯叙事选择。只记录剧情标记，不发放牌、资金或方案。</summary>
        public StoryDefinition EncounterDecision { get; }
        public IReadOnlyList<string> RewardActionNames { get; }
        /// <summary>可选的行动说明和回执，按奖励行动的原始顺序对应。</summary>
        public IReadOnlyList<(string Description, string Outcome)> RewardActionDetails { get; }
        public IReadOnlyList<string> PreferredRewardCards { get; }
        public IReadOnlyList<IReadOnlyList<string>> RewardCardGroups { get; }
        /// <summary>关卡指定的实际目标。采用本关回合数，随后再叠加种子波动。</summary>
        public long? BenefitTarget { get; }
        internal (string RequiredFlag, string Text)? ConditionalBriefing { get; }

        public RunLevelDefinition WithConditionalBriefing(string requiredFlag, string text) =>
            Copy(Story, Aftermath, RewardActionNames, RewardActionDetails, (requiredFlag, text));

        public RunLevelDefinition WithNarrative(StoryDefinition story, string aftermath,
            IEnumerable<string> rewardActionNames = null,
            IEnumerable<(string Description, string Outcome)> rewardActionDetails = null) =>
            Copy(story, aftermath, rewardActionNames ?? RewardActionNames,
                rewardActionDetails ?? RewardActionDetails, ConditionalBriefing);

        public RunLevelDefinition WithNarrativePresentation(StoryDefinition story, string aftermath, string setback,
            IEnumerable<(string Description, string Outcome)> rewardActionDetails, StoryDefinition encounterDecision,
            string conditionalBriefing)
        {
            var conditional = ConditionalBriefing;
            if (conditionalBriefing != null && conditional is { } current)
                conditional = (current.RequiredFlag, conditionalBriefing);
            return new RunLevelDefinition(Kind, Topic, Period, story, aftermath ?? Aftermath, RewardActionNames,
                PreferredRewardCards, BenefitTarget, rewardActionDetails ?? RewardActionDetails, setback ?? Setback,
                RewardCardGroups, encounterDecision ?? EncounterDecision, conditional);
        }

        internal RunLevelDefinition WithStory(StoryDefinition story) => WithNarrative(story, Aftermath);

        public RunLevelDefinition WithRewardCardIds(Func<string, string> revise) =>
            new RunLevelDefinition(Kind, Topic, Period, Story, Aftermath, RewardActionNames,
                PreferredRewardCards.Select(revise).Distinct(), BenefitTarget, RewardActionDetails, Setback,
                RewardCardGroups.Select(group => (IReadOnlyList<string>)group.Select(revise).Distinct().ToArray()).ToArray(),
                EncounterDecision, ConditionalBriefing);

        internal RunLevelDefinition WithBenefitTarget(long benefitTarget) =>
            new RunLevelDefinition(Kind, Topic, Period, Story, Aftermath, RewardActionNames, PreferredRewardCards,
                benefitTarget, RewardActionDetails, Setback, RewardCardGroups, EncounterDecision, ConditionalBriefing);

        private RunLevelDefinition Copy(StoryDefinition story, string aftermath, IEnumerable<string> rewardActionNames,
            IEnumerable<(string Description, string Outcome)> rewardActionDetails,
            (string RequiredFlag, string Text)? conditionalBriefing) =>
            new RunLevelDefinition(Kind, Topic, Period, story, aftermath, rewardActionNames, PreferredRewardCards,
                BenefitTarget, rewardActionDetails, Setback, RewardCardGroups, EncounterDecision, conditionalBriefing);
    }

    /// <summary>记录一次房间选择真正生效的结果。未选择的选项不会产生结算结果。</summary>
    public sealed class RoomChoiceResult
    {
        internal RoomChoiceResult(string title, int fundsDelta, CardDefinition card, FacilityDefinition facility,
            int insightGain = 0, string outcome = null, StarterSet starter = null, int facilityLevel = 0,
            CardDefinition removedCard = null)
        {
            Title = title;
            FundsDelta = fundsDelta;
            InsightGain = insightGain;
            Card = card;
            Facility = facility;
            Outcome = outcome;
            Starter = starter;
            FacilityLevel = facilityLevel;
            RemovedCard = removedCard;
        }

        public string Title { get; }

        /// <summary>应用资金上下限后实际增减的金额。</summary>
        public int FundsDelta { get; }
        public int InsightGain { get; }
        public CardDefinition Card { get; }
        public FacilityDefinition Facility { get; }
        public string Outcome { get; }
        public StarterSet Starter { get; }
        public int FacilityLevel { get; }
        public CardDefinition RemovedCard { get; }
    }

    /// <summary>剧情选项可调整生命资源、增加 Insight 并授予牌或本局加成。</summary>
    public sealed class StoryChoice
    {
        public StoryChoice(string name, string description, int fundsDelta, CardDefinition card = null,
            int insightGain = 0, FacilityDefinition facility = null, string outcome = null, string commitmentHint = null,
            string storyFlag = null, string removedStoryFlag = null,
            (string RequiredFlag, string Text)? conditionalOutcome = null)
        {
            if (insightGain < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(insightGain));
            }

            Name = name;
            Description = description;
            FundsDelta = fundsDelta;
            Card = card;
            InsightGain = insightGain;
            Facility = facility;
            Outcome = outcome;
            CommitmentHint = commitmentHint;
            StoryFlag = storyFlag;
            RemovedStoryFlag = removedStoryFlag;
            ConditionalOutcome = conditionalOutcome;
        }

        public string Name { get; }
        public string Description { get; }
        public int FundsDelta { get; }
        public CardDefinition Card { get; }
        public int InsightGain { get; }
        public FacilityDefinition Facility { get; }
        public string Outcome { get; }
        /// <summary>这项抉择会落实方案时，选项旁显示的剧情文字。</summary>
        public string CommitmentHint { get; }
        public string StoryFlag { get; }
        public string RemovedStoryFlag { get; }
        internal (string RequiredFlag, string Text)? ConditionalOutcome { get; }

        public StoryChoice WithConditionalOutcome(string requiredFlag, string text) => Copy(Card, (requiredFlag, text));

        public StoryChoice WithNarrative(string name, string description, string outcome,
            string commitmentHint = null, string conditionalOutcome = null)
        {
            var conditional = ConditionalOutcome;
            if (conditionalOutcome != null && conditional is { } current)
                conditional = (current.RequiredFlag, conditionalOutcome);
            return new StoryChoice(name, description, FundsDelta, Card, InsightGain, Facility, outcome,
                commitmentHint ?? CommitmentHint, StoryFlag, RemovedStoryFlag, conditional);
        }

        internal StoryChoice WithCard(CardDefinition card) => Copy(card, ConditionalOutcome);

        internal StoryChoice WithFacility(FacilityDefinition facility) =>
            new StoryChoice(Name, Description, FundsDelta, Card, InsightGain, facility, Outcome, CommitmentHint,
                StoryFlag, RemovedStoryFlag, ConditionalOutcome);

        internal StoryChoice WithFundsDelta(int fundsDelta) =>
            new StoryChoice(Name, Description, fundsDelta, Card, InsightGain, Facility, Outcome, CommitmentHint,
                StoryFlag, RemovedStoryFlag, ConditionalOutcome);

        private StoryChoice Copy(CardDefinition card, (string RequiredFlag, string Text)? conditionalOutcome) =>
            new StoryChoice(Name, Description, FundsDelta, card, InsightGain, Facility, Outcome, CommitmentHint,
                StoryFlag, RemovedStoryFlag, conditionalOutcome);
    }
}
