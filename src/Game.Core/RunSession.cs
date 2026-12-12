using System;
using System.Collections.Generic;
using System.Linq;
using Game.Contracts;

namespace Game.Core
{
    public enum RunPhase
    {
        Map,
        ChooseStarter,
        Encounter,
        ChooseReward,
        Won,
        Lost,
        ChooseEvent,
        BossDefeatEnding
    }

    public enum RunEndingGrade
    {
        None,
        S,
        A,
        B
    }

    public enum RunEndingOutcome
    {
        None,
        BossDefeat,
        Standard,
        Perfect
    }

    public sealed class StarterSet
    {
        public StarterSet(string name, IEnumerable<CardDefinition> cards, StoryChoice openingChoice = null)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("A starter set needs a name.", nameof(name));
            }

            if (cards == null)
            {
                throw new ArgumentNullException(nameof(cards));
            }

            var definitions = cards.ToArray();
            if (definitions.Length == 0 || Array.Exists(definitions, card => card == null))
            {
                throw new ArgumentException("A starter set needs at least one valid card.", nameof(cards));
            }

            Name = name;
            Cards = Array.AsReadOnly(definitions);
            OpeningChoice = openingChoice;
        }

        public string Name { get; }
        public IReadOnlyList<CardDefinition> Cards { get; }
        public StoryChoice OpeningChoice { get; }
    }

    /// <summary>奖励页上的一个行动选项，可取得卡牌、获得加成或移除一张牌。</summary>
    public sealed class RunReward
    {
        internal RunReward(CardDefinition card, string description)
        {
            Card = card ?? throw new ArgumentNullException(nameof(card));
            Description = description;
        }

        internal RunReward(FacilityDefinition facility, string description, string title = null, string outcome = null)
        {
            Facility = facility ?? throw new ArgumentNullException(nameof(facility));
            Description = description;
            Title = title;
            Outcome = outcome;
        }

        internal RunReward(string title, string description, IEnumerable<CardDefinition> cardChoices, string outcome = null)
        {
            Title = title;
            Description = description;
            CardChoices = new List<CardDefinition>(cardChoices).AsReadOnly();
            Outcome = outcome;
        }

        private RunReward(string title, string description, string outcome)
        {
            Title = title;
            Description = description;
            Outcome = outcome;
            RemovesCard = true;
        }

        public static RunReward RemoveCard(string title, string description, string outcome = null) =>
            new RunReward(title, description, outcome);

        public string Title { get; }
        public CardDefinition Card { get; }
        public FacilityDefinition Facility { get; }
        public string Description { get; }
        public string Outcome { get; }
        public IReadOnlyList<CardDefinition> CardChoices { get; } = Array.Empty<CardDefinition>();
        public bool RemovesCard { get; }
        public bool RequiresCardSelection => RemovesCard || CardChoices.Count > 0;
    }

    /// <summary>剧本套装、奖励池和关卡参数，供多次开局共用。</summary>
    public sealed class RunDefinition
    {
        // 既有存档通过事件与选项的顺序回放。演示剧本从相同顺序的模板加载文案。
        public static IReadOnlyList<StoryDefinition> DefaultStories { get; } = Array.AsReadOnly(new[]
        {
            new StoryDefinition("临时补给", "一批备用物资送到了行动站。", new[]
            {
                new StoryChoice("转售物资", "跟在站外等候的回收商谈一谈。", 12,
                    outcome: "回收商清点了物资，现场结清款项。行动小队调整了下一站的采购计划。"),
                new StoryChoice("保留补给", "把未拆封的箱子交给行动小队。", 0,
                    outcome: "队员拆箱完成清点，把一份可立即使用的行动方案装进随行档案。")
            }, randomCardChoiceIndex: 1),
            new StoryDefinition("合作邀约", "邻近的团队愿意提供报酬，也出售行动资料。", new[]
            {
                new StoryChoice("接受短期委托", "前往约定地点与联络员碰面。", 8,
                    outcome: "双方完成了约定的工作，联络员送来剩余报酬。"),
                new StoryChoice("购买行动资料", "查阅对方手中的研究记录。", -10,
                    outcome: "对方交付了原始记录，你从里面整理出一条可用于下次挑战的办法。"),
                new StoryChoice("离开", "继续原定行动。", 0,
                    outcome: "你把联络方式留给队友，按原排期前往下一站。")
            }, randomCardChoiceIndex: 1)
        });

        public RunDefinition(
            ScenarioTerms scenario,
            IEnumerable<StarterSet> starterSets,
            IEnumerable<CardDefinition> commonCards,
            IEnumerable<CardDefinition> rareCards,
            IEnumerable<FacilityDefinition> commonFacilities,
            IEnumerable<FacilityDefinition> rareFacilities,
            int battleTurnLimit = 2,
            long battleBenefitTarget = 50,
            int bossTurnLimit = 4,
            long bossBenefitTarget = 120,
            int cardsPerTurn = 5,
            int initialFunds = 100,
            int battleFailureCost = 20,
            int initialInsight = 3,
            IEnumerable<StoryDefinition> stories = null,
            IEnumerable<RunLevelDefinition> levels = null,
            int contentRevision = 0,
            long totalBenefitTarget = 0,
            bool scaleChallengeTargets = false,
            int cardRewardChoices = 2,
            bool varyBattleTurns = false,
            bool groupRewardOptions = false,
            bool upgradeRepeatedBonuses = false,
            bool chargeHealthEachTurn = false,
            int openingTargetReduction = 0,
            RunReward rareCardRemoval = null,
            bool useRewardPackages = false,
            RunRouteDefinition route = null,
            bool manualPlans = false,
            long partialBenefitTarget = 0,
            int battleRareCardChancePercent = 0,
            bool useUnifiedEndings = false,
            int rewardRoomRecovery = 0,
            bool scaleTurnHealthCost = false, int rareChancePerCandidate = 0)
        {
            Scenario = scenario ?? throw new ArgumentNullException(nameof(scenario));
            StarterSets = Copy(starterSets, nameof(starterSets));
            CommonCards = Copy(commonCards, nameof(commonCards));
            RareCards = Copy(rareCards, nameof(rareCards));
            CommonFacilities = Copy(commonFacilities, nameof(commonFacilities));
            RareFacilities = Copy(rareFacilities, nameof(rareFacilities));
            Stories = stories == null ? DefaultStories : Copy(stories, nameof(stories));
            Levels = levels == null ? Array.Empty<RunLevelDefinition>() : Copy(levels, nameof(levels));
            Route = route;
            if (levels != null && (Levels.Count != RunMap.FloorCount || Levels[0].Kind != MapRoomKind.Start
                || Levels[10].Kind != MapRoomKind.RareReward || Levels[RunMap.FloorCount - 1].Kind != MapRoomKind.Boss))
            {
                throw new ArgumentException("A fixed route needs 25 levels with its starter, rare reward and boss in their reserved positions.", nameof(levels));
            }
            if (contentRevision < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(contentRevision));
            }
            if (totalBenefitTarget < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(totalBenefitTarget));
            }
            if (partialBenefitTarget < 0 || (partialBenefitTarget != 0 && partialBenefitTarget >= totalBenefitTarget))
            {
                throw new ArgumentOutOfRangeException(nameof(partialBenefitTarget));
            }
            if (openingTargetReduction < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(openingTargetReduction));
            }
            if (rareCardRemoval != null && !rareCardRemoval.RemovesCard)
            {
                throw new ArgumentException("The removal reward must let the player remove a card.", nameof(rareCardRemoval));
            }
            if (battleRareCardChancePercent is < 0 or > 100)
            {
                throw new ArgumentOutOfRangeException(nameof(battleRareCardChancePercent));
            }
            if (rareChancePerCandidate is < 0 or > 100)
                throw new ArgumentOutOfRangeException(nameof(rareChancePerCandidate));
            if (rareChancePerCandidate > 0 && battleRareCardChancePercent > 0)
                throw new ArgumentException("Only one rare card roll rule can be enabled.");
            if (rewardRoomRecovery < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(rewardRoomRecovery));
            }

            ContentRevision = contentRevision;
            TotalBenefitTarget = totalBenefitTarget;
            PartialBenefitTarget = partialBenefitTarget;
            ScaleChallengeTargets = scaleChallengeTargets;
            CardRewardChoices = Positive(cardRewardChoices, nameof(cardRewardChoices));
            VaryBattleTurns = varyBattleTurns;
            GroupRewardOptions = groupRewardOptions;
            UpgradeRepeatedBonuses = upgradeRepeatedBonuses;
            ChargeHealthEachTurn = chargeHealthEachTurn;
            OpeningTargetReduction = openingTargetReduction;
            RareCardRemoval = rareCardRemoval;
            UseRewardPackages = useRewardPackages;
            ManualPlans = manualPlans;
            BattleRareCardChancePercent = battleRareCardChancePercent;
            RareChancePerCandidate = rareChancePerCandidate;
            UseUnifiedEndings = useUnifiedEndings;
            RewardRoomRecovery = rewardRoomRecovery;
            ScaleTurnHealthCost = scaleTurnHealthCost;

            if (StarterSets.Count == 0)
            {
                throw new ArgumentException("A run needs at least one starter set.", nameof(starterSets));
            }
            if (Stories.Count == 0)
            {
                throw new ArgumentException("A run needs at least one story for event rooms.", nameof(stories));
            }

            if (CommonCards.Count == 0 && CommonFacilities.Count == 0)
            {
                throw new ArgumentException("The common reward pool is empty.", nameof(commonCards));
            }

            if (RareCards.Count == 0 && RareFacilities.Count == 0)
            {
                throw new ArgumentException("The rare reward pool is empty.", nameof(rareCards));
            }

            BattleTurnLimit = Positive(battleTurnLimit, nameof(battleTurnLimit));
            BattleBenefitTarget = Positive(battleBenefitTarget, nameof(battleBenefitTarget));
            BossTurnLimit = Positive(bossTurnLimit, nameof(bossTurnLimit));
            BossBenefitTarget = Positive(bossBenefitTarget, nameof(bossBenefitTarget));
            CardsPerTurn = Positive(cardsPerTurn, nameof(cardsPerTurn));
            InitialFunds = Positive(initialFunds, nameof(initialFunds));
            BattleFailureCost = Positive(battleFailureCost, nameof(battleFailureCost));
            if (initialInsight < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(initialInsight));
            }

            InitialInsight = initialInsight;
        }

        public ScenarioTerms Scenario { get; }
        public IReadOnlyList<StarterSet> StarterSets { get; }
        public IReadOnlyList<CardDefinition> CommonCards { get; }
        public IReadOnlyList<CardDefinition> RareCards { get; }
        public IReadOnlyList<FacilityDefinition> CommonFacilities { get; }
        public IReadOnlyList<FacilityDefinition> RareFacilities { get; }
        public IReadOnlyList<StoryDefinition> Stories { get; }
        public IReadOnlyList<RunLevelDefinition> Levels { get; }
        public RunRouteDefinition Route { get; }
        public int ContentRevision { get; }
        public int BattleTurnLimit { get; }
        public long BattleBenefitTarget { get; }
        public int BossTurnLimit { get; }
        public long BossBenefitTarget { get; }
        public int CardsPerTurn { get; }
        public int InitialFunds { get; }
        public int BattleFailureCost { get; }
        public int InitialInsight { get; }
        public long TotalBenefitTarget { get; }
        public long PartialBenefitTarget { get; }
        internal bool ScaleChallengeTargets { get; }
        internal int CardRewardChoices { get; }
        internal bool VaryBattleTurns { get; }
        internal bool GroupRewardOptions { get; }
        internal bool UpgradeRepeatedBonuses { get; }
        internal bool ChargeHealthEachTurn { get; }
        private int OpeningTargetReduction { get; }
        internal RunReward RareCardRemoval { get; }
        internal bool UseRewardPackages { get; }
        internal bool ManualPlans { get; }
        internal int BattleRareCardChancePercent { get; }
        internal int RareChancePerCandidate { get; }
        internal bool UseUnifiedEndings { get; }
        internal int RewardRoomRecovery { get; }
        internal bool ScaleTurnHealthCost { get; }

        public RunDefinition WithRevisedLevels(IEnumerable<RunLevelDefinition> levels) =>
            NextRevision(levels, UseRewardPackages);

        public RunDefinition WithRewardPackages() => NextRevision(Levels.Count == 0 ? null : Levels, useRewardPackages: true);

        public RunDefinition WithPhasedRoute(RunRouteDefinition route) =>
            NextRevision(null, UseRewardPackages, goal: 1800, route: route ?? throw new ArgumentNullException(nameof(route)));

        public RunDefinition WithRevisedRouteContent(IEnumerable<(RunLevelDefinition Room, RouteStage Stages)> rooms,
            IEnumerable<StarterSet> starters, Func<RouteStage, string> stageIntro = null, ScenarioTerms scenario = null,
            RunReward rareCardRemoval = null, bool avoidPathRepeats = false)
        {
            var route = new RunRouteDefinition(rooms, Route.OrdinaryTarget, stageIntro ?? Route.StageIntro,
                Route.AvoidAdjacentRepeats, avoidPathRepeats || Route.AvoidPathRepeats);
            var stories = route.Rooms.Where(entry => entry.Room.Kind == MapRoomKind.Event).Select(entry => entry.Room.Story);
            return NextRevision(null, UseRewardPackages, route: route, starterSets: starters, stories: stories,
                scenario: scenario, rareCardRemoval: rareCardRemoval);
        }

        public RunDefinition WithManualPlans(IEnumerable<FacilityDefinition> commonPlans, IEnumerable<FacilityDefinition> rarePlans,
            RunRouteDefinition route) => NextRevision(null, useRewardPackages: true, route: route ?? throw new ArgumentNullException(nameof(route)),
                commonFacilities: commonPlans, rareFacilities: rarePlans, manualPlans: true);

        public RunDefinition WithRevisedCards(Func<CardDefinition, CardDefinition> revise) => WithRevisedContent(revise);

        public RunDefinition WithRewardCardPool(IEnumerable<CardDefinition> common, IEnumerable<CardDefinition> rare,
            Func<CardDefinition, CardDefinition> revise, int rareChancePerCandidate,
            Func<RunLevelDefinition, RunLevelDefinition> reviseRoom = null) =>
            WithRevisedContent(revise, reviseRoom, battleRareCardChancePercent: 0, commonCards: common,
                rareCards: rare, rareChancePerCandidate: rareChancePerCandidate);

        public RunDefinition WithPlaytestFeedback(Func<CardDefinition, CardDefinition> reviseCard,
            Func<RunLevelDefinition, RunLevelDefinition> reviseRoom, ScenarioTerms scenario) =>
            WithRevisedContent(reviseCard, reviseRoom, scenario, battleRareCardChancePercent: 5);

        public RunDefinition WithPlaytestBalance(IEnumerable<(RunLevelDefinition Room, RouteStage Stages)> rooms,
            Func<int, int, long?> ordinaryTarget, long bossTarget, Func<FacilityDefinition, FacilityDefinition> reviseFacility,
            int rewardRoomRecovery, Func<CardDefinition, CardDefinition> reviseCard = null)
        {
            StoryChoice ReviseChoice(StoryChoice choice) => ReviseStoryChoice(choice, reviseCard, reviseFacility);

            var route = new RunRouteDefinition(rooms.Select(entry =>
            {
                var room = entry.Room.WithStory(ReviseStoryRewards(entry.Room.Story, reviseCard, reviseFacility));
                if (room.Kind == MapRoomKind.Boss)
                    room = room.WithBenefitTarget(bossTarget);
                return (room, entry.Stages);
            }), ordinaryTarget, Route.StageIntro, avoidAdjacentRepeats: true);
            var starters = StarterSets.Select(set => new StarterSet(set.Name,
                reviseCard == null ? set.Cards : set.Cards.Select(reviseCard), ReviseChoice(set.OpeningChoice)));
            var stories = route.Rooms.Where(entry => entry.Room.Kind == MapRoomKind.Event).Select(entry => entry.Room.Story);
            return NextRevision(null, UseRewardPackages, route: route, starterSets: starters, stories: stories,
                commonCards: reviseCard == null ? null : CommonCards.Select(reviseCard),
                rareCards: reviseCard == null ? null : RareCards.Select(reviseCard),
                commonFacilities: CommonFacilities.Select(reviseFacility), rareFacilities: RareFacilities.Select(reviseFacility),
                bossTarget: bossTarget, useUnifiedEndings: true, rewardRoomRecovery: rewardRoomRecovery);
        }

        public RunDefinition WithHealthAndRewardTuning(Func<int, int> reviseEventRecovery, int rewardRoomRecovery,
            int battleRareCardChancePercent)
        {
            RunLevelDefinition ReviseEvent(RunLevelDefinition room)
            {
                var story = room.Story;
                if (room.Kind != MapRoomKind.Event || !story.Choices.Any(choice => choice.FundsDelta > 0))
                    return room;

                var choices = story.Choices.Select(choice => choice.FundsDelta > 0
                    ? choice.WithFundsDelta(reviseEventRecovery(choice.FundsDelta)) : choice);
                return room.WithStory(new StoryDefinition(story.Name, story.Description, choices, story.RandomCardChoiceIndex));
            }

            var route = new RunRouteDefinition(Route.Rooms.Select(entry => (ReviseEvent(entry.Room), entry.Stages)),
                Route.OrdinaryTarget, Route.StageIntro, Route.AvoidAdjacentRepeats, Route.AvoidPathRepeats);
            var stories = route.Rooms.Where(entry => entry.Room.Kind == MapRoomKind.Event).Select(entry => entry.Room.Story);
            return NextRevision(null, UseRewardPackages, route: route, stories: stories, scaleTurnHealthCost: true,
                rewardRoomRecovery: rewardRoomRecovery, battleRareCardChancePercent: battleRareCardChancePercent);
        }

        private RunDefinition WithRevisedContent(Func<CardDefinition, CardDefinition> reviseCard,
            Func<RunLevelDefinition, RunLevelDefinition> reviseRoom = null, ScenarioTerms scenario = null,
            int? battleRareCardChancePercent = null, IEnumerable<CardDefinition> commonCards = null,
            IEnumerable<CardDefinition> rareCards = null, int? rareChancePerCandidate = null)
        {
            StoryChoice ReviseChoice(StoryChoice choice) => ReviseStoryChoice(choice, reviseCard);
            StoryDefinition ReviseStory(StoryDefinition story) => ReviseStoryRewards(story, reviseCard);
            RunLevelDefinition ReviseLevel(RunLevelDefinition room)
            {
                var revised = reviseRoom == null ? room : reviseRoom(room);
                return revised.WithStory(ReviseStory(revised.Story));
            }

            var route = Route == null ? null
                : new RunRouteDefinition(Route.Rooms.Select(entry => (ReviseLevel(entry.Room), entry.Stages)),
                    Route.OrdinaryTarget, Route.StageIntro, Route.AvoidAdjacentRepeats, Route.AvoidPathRepeats);
            return NextRevision(Levels.Count == 0 ? null : Levels.Select(ReviseLevel), UseRewardPackages, route: route,
                starterSets: StarterSets.Select(set => new StarterSet(set.Name, set.Cards.Select(reviseCard), ReviseChoice(set.OpeningChoice))),
                commonCards: commonCards ?? CommonCards.Select(reviseCard), rareCards: rareCards ?? RareCards.Select(reviseCard),
                stories: Stories.Select(ReviseStory), scenario: scenario, battleRareCardChancePercent: battleRareCardChancePercent,
                rareChancePerCandidate: rareChancePerCandidate);
        }

        private static StoryChoice ReviseStoryChoice(StoryChoice choice, Func<CardDefinition, CardDefinition> reviseCard,
            Func<FacilityDefinition, FacilityDefinition> reviseFacility = null)
        {
            if (reviseCard != null && choice?.Card != null)
                choice = choice.WithCard(reviseCard(choice.Card));
            if (reviseFacility != null && choice?.Facility != null)
                choice = choice.WithFacility(reviseFacility(choice.Facility));
            return choice;
        }

        private static StoryDefinition ReviseStoryRewards(StoryDefinition story, Func<CardDefinition, CardDefinition> reviseCard,
            Func<FacilityDefinition, FacilityDefinition> reviseFacility = null)
        {
            if (story.FixedCard != null)
                return reviseCard == null ? story
                    : StoryDefinition.WithFixedCard(story.Name, story.Description, reviseCard(story.FixedCard), story.FixedOutcome);
            return new StoryDefinition(story.Name, story.Description,
                story.Choices.Select(choice => ReviseStoryChoice(choice, reviseCard, reviseFacility)), story.RandomCardChoiceIndex);
        }

        private RunDefinition NextRevision(IEnumerable<RunLevelDefinition> levels, bool useRewardPackages,
            long? goal = null, RunRouteDefinition route = null, IEnumerable<FacilityDefinition> commonFacilities = null,
            IEnumerable<FacilityDefinition> rareFacilities = null, bool? manualPlans = null, IEnumerable<StarterSet> starterSets = null,
            IEnumerable<CardDefinition> commonCards = null, IEnumerable<CardDefinition> rareCards = null,
            IEnumerable<StoryDefinition> stories = null, ScenarioTerms scenario = null, int? battleRareCardChancePercent = null,
            long? bossTarget = null, bool? useUnifiedEndings = null, int? rewardRoomRecovery = null,
            bool? scaleTurnHealthCost = null, RunReward rareCardRemoval = null, int? rareChancePerCandidate = null) =>
            new RunDefinition(
            scenario ?? Scenario, starterSets ?? StarterSets, commonCards ?? CommonCards, rareCards ?? RareCards,
            commonFacilities ?? CommonFacilities, rareFacilities ?? RareFacilities,
            battleTurnLimit: BattleTurnLimit, battleBenefitTarget: BattleBenefitTarget,
            bossTurnLimit: BossTurnLimit, bossBenefitTarget: bossTarget ?? BossBenefitTarget, cardsPerTurn: CardsPerTurn,
            initialFunds: InitialFunds, battleFailureCost: BattleFailureCost, initialInsight: InitialInsight,
            stories: stories ?? Stories, levels: levels, contentRevision: ContentRevision + 1,
            totalBenefitTarget: goal ?? TotalBenefitTarget, scaleChallengeTargets: ScaleChallengeTargets,
            cardRewardChoices: CardRewardChoices, varyBattleTurns: VaryBattleTurns, groupRewardOptions: GroupRewardOptions,
            upgradeRepeatedBonuses: UpgradeRepeatedBonuses, chargeHealthEachTurn: ChargeHealthEachTurn,
            openingTargetReduction: OpeningTargetReduction, rareCardRemoval: rareCardRemoval ?? RareCardRemoval,
            useRewardPackages: useRewardPackages, route: route ?? Route, manualPlans: manualPlans ?? ManualPlans,
            partialBenefitTarget: PartialBenefitTarget, battleRareCardChancePercent: battleRareCardChancePercent ?? BattleRareCardChancePercent,
            rareChancePerCandidate: rareChancePerCandidate ?? RareChancePerCandidate,
            useUnifiedEndings: useUnifiedEndings ?? UseUnifiedEndings,
            rewardRoomRecovery: rewardRoomRecovery ?? RewardRoomRecovery, scaleTurnHealthCost: scaleTurnHealthCost ?? ScaleTurnHealthCost);

        internal ChallengeDefinition CreateEncounter(StarterSet starter, MapRoom room, long seed)
        {
            bool boss = room.Kind == MapRoomKind.Boss;
            int turnLimit = boss ? BossTurnLimit : BattleTurnLimit;
            long target = boss ? BossBenefitTarget : BattleBenefitTarget;
            int variation = 0;
            if (ScaleChallengeTargets)
            {
                // 每个房间的波动由种子和房间编号决定，不消耗奖励和洗牌共用的随机序列。
                variation = new RunRandom(unchecked(seed + 1_000_003L * room.Id)).Next(7) - 3;
                target += 4 * (room.Floor - 2);
            }
            if (!boss && VaryBattleTurns)
            {
                // 短挑战按实际回合数折算目标，保留每回合难度随楼层上升的趋势。
                target -= Math.Max(0, OpeningTargetReduction - 4 * (room.Floor - 2));
                turnLimit = 1 + (room.Floor - 2) % Math.Min(4, BattleTurnLimit);
                target = (target * turnLimit + BattleTurnLimit - 1) / BattleTurnLimit;
            }
            if (Levels.Count > 0)
            {
                target = Levels[room.Floor - 1].BenefitTarget ?? target;
            }
            target = room.Content?.BenefitTarget ?? (boss ? null : Route?.OrdinaryTarget?.Invoke(room.Floor, turnLimit)) ?? target;
            return new ChallengeDefinition(
                Scenario,
                turnLimit,
                Math.Max(1, target + variation),
                CardsPerTurn,
                starter.Cards);
        }

        private static IReadOnlyList<T> Copy<T>(IEnumerable<T> items, string parameter) where T : class
        {
            if (items == null)
            {
                throw new ArgumentNullException(parameter);
            }

            var values = items.ToArray();
            if (Array.Exists(values, value => value == null))
            {
                throw new ArgumentException("The pool contains an invalid entry.", parameter);
            }

            return Array.AsReadOnly(values);
        }

        private static int Positive(int value, string parameter)
        {
            return (int)Positive((long)value, parameter);
        }

        private static long Positive(long value, string parameter)
        {
            if (value <= 0)
            {
                throw new ArgumentOutOfRangeException(parameter);
            }

            return value;
        }
    }

    /// <summary>一局内共用地图、随机数和运营状态的顺序流程。</summary>
    public sealed partial class RunSession
    {
        private static readonly (string Title, string Description)[] CardRewardApproaches =
        {
            ("听取经验", "与参与者聊聊他们在现场用过的办法。"),
            ("查阅记录", "翻查本次行动留下的资料与批注。"),
            ("复盘做法", "和队员一起梳理哪些步骤值得沿用。")
        };

        private readonly RunDefinition _definition;
        private readonly RunRandom _random;
        private readonly bool _compactRoutes;
        private readonly List<FacilityDefinition> _facilities = new List<FacilityDefinition>();
        private readonly HashSet<int> _revealedOptions = new HashSet<int>();
        private readonly HashSet<string> _storyFlags = new HashSet<string>(StringComparer.Ordinal);
        private StarterSet _chosenStarter;
        private BattleSession _rawBattle;

        public RunSession(RunDefinition definition, RunRandom random)
            : this(definition, random, compactRoutes: true)
        {
        }

        /// <summary>用真实的单局规则启动短练习，练习不会生成存档检查点。</summary>
        public static RunSession CreatePractice(RunDefinition definition, RunRandom random, params RunLevelDefinition[] rooms) =>
            new RunSession(definition, random, compactRoutes: true, practiceMap: RunMap.CreatePracticeMap(rooms));

        private RunSession(RunDefinition definition, RunRandom random, bool compactRoutes, RunMap practiceMap = null)
        {
            _definition = definition ?? throw new ArgumentNullException(nameof(definition));
            _random = random ?? throw new ArgumentNullException(nameof(random));
            _compactRoutes = compactRoutes;
            IsPractice = practiceMap != null;
            var map = practiceMap ?? (definition.Route == null
                ? RunMap.Generate(_random, definition.Levels, _compactRoutes)
                : RunMap.GeneratePhased(_random, definition.Route));
            State = new OperationState(map, definition.InitialFunds, definition.InitialInsight);
            Facilities = _facilities.AsReadOnly();
        }

        public long Seed => _random.Seed;
        public OperationState State { get; }
        public RunMap Map => State.Map;
        public bool IsPractice { get; }
        public RunPhase Phase { get; private set; } = RunPhase.Map;
        public MapRoom CurrentRoom => State.CurrentRoom;
        public RoomEvent ActiveEvent { get; private set; }
        public IReadOnlyList<StarterSet> StarterSets => _definition.StarterSets;
        public IReadOnlyList<RunReward> Rewards => (ActiveEvent as RewardRoomEvent)?.Options ?? Array.Empty<RunReward>();
        public RunReward SelectedCardReward { get; private set; }
        public IReadOnlyList<FacilityDefinition> Facilities { get; }
        public bool UpgradesRepeatedBonuses => _definition.UpgradeRepeatedBonuses;
        public int GetFacilityLevel(string id) => _facilities.Count(bonus => bonus.Id == id);
        public PlayerDeck Deck => State.Deck;
        public IBattleSession Battle => PendingEncounterDecision == null ? (ActiveEvent as BattleRoomEvent)?.Battle : null;
        public BattleSnapshot EncounterPreview => (ActiveEvent as BattleRoomEvent)?.Battle.Snapshot;
        public StoryDefinition PendingEncounterDecision => Phase == RunPhase.Encounter && EncounterDecision == null
            ? CurrentLevel?.EncounterDecision : null;
        public StoryChoice EncounterDecision { get; private set; }
        public bool EncounterLossEndsRun => Phase == RunPhase.Encounter && Battle?.Snapshot.Phase == BattlePhase.Lost
            && State.Funds <= (IsGradedFinalEncounter || IsUnifiedFinalEncounter ? 0 : EncounterFailureCost);
        public ScenarioTerms Scenario => _definition.Scenario;
        public int ContentRevision => _definition.ContentRevision;
        public long TotalBenefitTarget => _definition.TotalBenefitTarget;
        public bool ReachedTotalBenefitTarget => State.TotalBenefit >= TotalBenefitTarget;
        public bool HasGradedEnding => _definition.PartialBenefitTarget > 0;
        public bool UsesUnifiedEndings => _definition.UseUnifiedEndings;
        private bool IsFinalEncounter => Phase == RunPhase.Encounter && CurrentRoom.Kind == MapRoomKind.Boss;
        public bool IsGradedFinalEncounter => !UsesUnifiedEndings && HasGradedEnding && IsFinalEncounter;
        public bool IsUnifiedFinalEncounter => UsesUnifiedEndings && IsFinalEncounter;
        public (long Benefit, long Target)? FinalEncounterScore { get; private set; }
        public RunEndingOutcome EndingOutcome => !UsesUnifiedEndings ? RunEndingOutcome.None : Phase switch
        {
            RunPhase.BossDefeatEnding => RunEndingOutcome.BossDefeat,
            RunPhase.Won => ReachedTotalBenefitTarget ? RunEndingOutcome.Perfect : RunEndingOutcome.Standard,
            _ => RunEndingOutcome.None
        };
        public int AvailableRewardRoomRecovery => Math.Min(_definition.RewardRoomRecovery,
            Math.Max(0, _definition.InitialFunds - State.Funds));
        public int RewardRoomRecovery => _definition.RewardRoomRecovery;
        public RunEndingGrade EndingGrade => UsesUnifiedEndings || Phase != RunPhase.Won || !HasGradedEnding ? RunEndingGrade.None
            : ReachedTotalBenefitTarget ? RunEndingGrade.S
            : State.TotalBenefit >= _definition.PartialBenefitTarget ? RunEndingGrade.A : RunEndingGrade.B;
        public RunLevelDefinition CurrentLevel => GetLevel(CurrentRoom);
        public string CurrentBriefing => CurrentLevel is RunLevelDefinition level
            ? ResolveStoryText(level.Story.Description, level.ConditionalBriefing) : null;
        public string CurrentStageIntro => CurrentRoom?.Floor is 11 or 21
            ? _definition.Route?.StageIntro?.Invoke(RunMap.StageForFloor(CurrentRoom.Floor)) : null;

        public bool HasStoryFlag(string flag) => _storyFlags.Contains(flag);

        private string ResolveStoryText(string text, (string RequiredFlag, string Text)? conditionalText)
        {
            if (conditionalText is not { } detail || !HasStoryFlag(detail.RequiredFlag))
                return text;

            return string.IsNullOrEmpty(text) ? detail.Text : $"{text}\n\n{detail.Text}";
        }

        private void ApplyStoryFlags(StoryChoice choice)
        {
            if (choice?.RemovedStoryFlag != null)
            {
                _storyFlags.Remove(choice.RemovedStoryFlag);
            }
            if (choice?.StoryFlag != null)
            {
                _storyFlags.Add(choice.StoryFlag);
            }
        }

        public RunLevelDefinition GetLevel(MapRoom room) => room == null ? null : room.Content ?? GetLevel(room.Floor);

        public RunLevelDefinition GetLevel(int floor) => floor >= 1 && floor <= _definition.Levels.Count
            ? _definition.Levels[floor - 1] : null;

        public int GetTurnHealthCost(int turn)
        {
            if (!_definition.ChargeHealthEachTurn || turn < 1)
                return 0;

            long cost = turn;
            // The surcharge leaves the first two rounds cheap and builds pressure in longer encounters.
            if (_definition.ScaleTurnHealthCost)
                cost += (long)(turn * Math.Log(turn, 2) / 3);
            if (turn == 1)
                cost += BonusTotal(FacilityEffect.FirstTurnHealthCost);
            return (int)Math.Min(int.MaxValue, cost);
        }

        private bool PayTurnHealth(int turn)
        {
            State.ChangeFunds(-GetTurnHealthCost(turn));
            return State.Funds > 0;
        }

        partial void Record(RunActionKind kind, int value, int slotIndex);

        public bool CanEnter(int roomId)
        {
            return Phase == RunPhase.Map
                && (CurrentRoom == null
                    ? roomId == Map.Layers[0][0].Id
                    : CurrentRoom.NextRoomIds.Contains(roomId));
        }

        public bool EnterRoom(int roomId) => EnterRoom(roomId, useHandLimit: true);

        private bool EnterRoom(int roomId, bool useHandLimit)
        {
            if (!CanEnter(roomId))
            {
                return false;
            }

            var room = Map.GetRoom(roomId);
            switch (room.Kind)
            {
                case MapRoomKind.Start:
                    Phase = RunPhase.ChooseStarter;
                    break;
                case MapRoomKind.Reward:
                case MapRoomKind.RareReward:
                    OfferRewards(room, room.Kind == MapRoomKind.RareReward);
                    break;
                case MapRoomKind.Event:
                    var story = CreateStory(room);
                    if (story.FixedCard != null && !UsesRewardPackages)
                    {
                        Deck.Add(story.FixedCard);
                    }
                    ActiveEvent = story;
                    Phase = RunPhase.ChooseEvent;
                    break;
                case MapRoomKind.Battle:
                case MapRoomKind.Boss:
                    EncounterDecision = null;
                    var challenge = _definition.CreateEncounter(_chosenStarter, room, Seed);
                    _rawBattle = new BattleSession(challenge, _random, Deck, useHandLimit,
                        openingBenefit: BonusTotal(FacilityEffect.OpeningBenefit),
                        openingDraw: BonusTotal(FacilityEffect.OpeningDraw),
                        extraQueueSlots: BonusTotal(FacilityEffect.QueueCapacity),
                        turnBenefit: BonusTotal(FacilityEffect.TurnBenefit),
                        payTurnHealth: _definition.ChargeHealthEachTurn ? PayTurnHealth : null,
                        laterDraw: BonusTotal(FacilityEffect.LaterTurnDraw));
                    ActiveEvent = new BattleRoomEvent(room, TrackBattle(_rawBattle));
                    Phase = RunPhase.Encounter;
                    break;
                default:
                    throw new InvalidOperationException("The room type is invalid.");
            }

            State.Visit(room);
            if (UsesRewardPackages && Phase != RunPhase.Encounter)
            {
                PrepareRewardPackages(room.Kind == MapRoomKind.Reward ? AvailableRewardRoomRecovery : 0);
            }
            int roomRule = Phase == RunPhase.Encounter && useHandLimit ? HandLimitRoomRule : 0;
            if (room.Kind == MapRoomKind.Start && _compactRoutes)
            {
                roomRule = CompactRouteRoomRule;
            }
            Record(RunActionKind.EnterRoom, roomId, roomRule);
            MarkCheckpoint();
            return true;
        }

        public bool ChooseStarter(int index) => ChooseStarter(index, out _);

        public bool ChooseStarter(int index, out RoomChoiceResult result)
        {
            result = null;
            if (UsesRewardPackages || Phase != RunPhase.ChooseStarter || index < 0 || index >= StarterSets.Count)
            {
                return false;
            }

            _chosenStarter = StarterSets[index];
            State.Deck = new PlayerDeck(_chosenStarter.Cards);
            if (_chosenStarter.OpeningChoice is StoryChoice opening)
            {
                result = new RoomChoiceResult(_chosenStarter.Name, 0, null, null,
                    outcome: ResolveStoryText(opening.Outcome, opening.ConditionalOutcome), starter: _chosenStarter);
                ApplyStoryFlags(opening);
            }
            CloseRoom(RunActionKind.ChooseStarter, index);
            return true;
        }

        public bool CompleteEncounter() => CompleteEncounter(offerBossReward: true);

        public bool ChooseEncounterDecision(int index)
        {
            var decision = PendingEncounterDecision;
            if (decision == null || index < 0 || index >= decision.Choices.Count)
                return false;

            EncounterDecision = decision.Choices[index];
            ApplyStoryFlags(EncounterDecision);
            Record(RunActionKind.ChooseEncounterDecision, index, 0);
            MarkCheckpoint();
            return true;
        }

        private int EncounterFailureCost => CurrentRoom.Kind == MapRoomKind.Boss
            ? State.Funds : Math.Max(0, _definition.BattleFailureCost - BonusTotal(FacilityEffect.LossProtection));

        private int BonusTotal(FacilityEffect effect) =>
            (int)Math.Clamp(_facilities.Sum(bonus => bonus.AmountFor(effect)), int.MinValue, int.MaxValue);

        private bool CanClaim(FacilityDefinition bonus) => UpgradesRepeatedBonuses || bonus.Effect == FacilityEffect.None
            || !_facilities.Exists(owned => owned.Id == bonus.Id);

        private bool CompleteEncounter(bool offerBossReward)
        {
            if (Battle == null || Battle.Snapshot.Phase == BattlePhase.Planning)
            {
                return false;
            }

            var snapshot = Battle.Snapshot;
            var result = snapshot.Phase;
            State.TotalBenefit += snapshot.Benefit;
            bool finishedEarly = _rawBattle.FinishedEarly;
            _rawBattle = null;
            bool isBoss = CurrentRoom.Kind == MapRoomKind.Boss;
            if (IsUnifiedFinalEncounter)
            {
                FinalEncounterScore = (snapshot.Benefit, snapshot.BenefitTarget);
                CloseRoom(RunActionKind.CompleteEncounter, 0,
                    result == BattlePhase.Won ? RunPhase.Won : RunPhase.BossDefeatEnding);
            }
            else if (IsGradedFinalEncounter)
            {
                CloseRoom(RunActionKind.CompleteEncounter, 0, RunPhase.Won);
            }
            else if (result == BattlePhase.Lost)
            {
                State.ChangeFunds(-EncounterFailureCost);
                CloseRoom(RunActionKind.CompleteEncounter, 0);
            }
            else if (isBoss && !offerBossReward)
            {
                // 旧存档的 Boss 胜利会立即退出房间，回放时不消耗额外随机数。
                CloseRoom(RunActionKind.CompleteEncounter, 0, RunPhase.Won);
            }
            else
            {
                int recovery = Math.Min(BonusTotal(FacilityEffect.VictoryRecovery),
                    Math.Max(0, _definition.InitialFunds - State.Funds));
                if (!UsesRewardPackages)
                {
                    State.ChangeFunds(recovery);
                }
                // 胜利后仍在同一节点领奖。领取或跳过时生成离房存档，Boss 奖励须领取后才算通关。
                OfferRewards(CurrentRoom, rare: isBoss, includeBonus: !_definition.GroupRewardOptions || isBoss || finishedEarly);
                Record(isBoss ? RunActionKind.OfferBossReward : RunActionKind.CompleteEncounter, 0, 0);
                if (UsesRewardPackages)
                {
                    PrepareRewardPackages(recovery);
                    if (CurrentRoom.Kind == MapRoomKind.Battle && !IsPractice)
                        OfferBattleRareCard();
                    MarkCheckpoint();
                }
            }

            return true;
        }

        public bool ChooseReward(int index) => ChooseReward(index, out _);

        /// <summary>领取一项奖励并完成房间，同时返回实际领取内容。</summary>
        public bool ChooseReward(int index, out RoomChoiceResult result)
        {
            result = null;
            if (!CanChooseReward(index) || Rewards[index].RequiresCardSelection)
            {
                return false;
            }

            var reward = Rewards[index];
            result = GrantReward(reward.Card, reward.Facility, reward.Title);
            CloseRewardRoom(RunActionKind.ChooseReward, index);
            return true;
        }

        public bool BeginCardReward(int index)
        {
            if (!CanChooseReward(index) || !Rewards[index].RequiresCardSelection)
            {
                return false;
            }

            SelectedCardReward = Rewards[index];
            Record(RunActionKind.BeginCardReward, index, 0);
            MarkCheckpoint();
            return true;
        }

        public bool ChooseCardReward(int index, out RoomChoiceResult result)
        {
            result = null;
            if (SelectedCardReward == null || index < 0 || index >= SelectedCardReward.CardChoices.Count)
            {
                return false;
            }

            result = GrantReward(SelectedCardReward.CardChoices[index], null, SelectedCardReward.Title);
            CloseRewardRoom(RunActionKind.ChooseCardReward, index);
            return true;
        }

        public bool RemoveRewardCard(int instanceId, out RoomChoiceResult result)
        {
            result = null;
            var reward = SelectedCardReward;
            if (reward?.RemovesCard != true || Deck.Cards.Count <= 1)
            {
                return false;
            }

            var card = Deck.Cards.FirstOrDefault(candidate => candidate.InstanceId == instanceId);
            if (card == null)
            {
                return false;
            }

            Deck.Remove(card);
            string decision = $"你选择了「{reward.Title}」。「{card.Definition.Name}」从后续行动清单上划去。";
            result = new RoomChoiceResult(reward.Title, 0, null, null, outcome: RewardOutcome(decision),
                removedCard: card.Definition);
            CloseRewardRoom(RunActionKind.RemoveRewardCard, instanceId);
            return true;
        }

        private bool CanChooseReward(int index) => !UsesRewardPackages && Phase == RunPhase.ChooseReward && SelectedCardReward == null
            && index >= 0 && index < Rewards.Count;

        private RoomChoiceResult GrantReward(CardDefinition card, FacilityDefinition facility, string activity)
        {
            if (card != null)
            {
                Deck.Add(card);
            }
            else
            {
                _facilities.Add(facility);
            }

            string rewardName = card?.Name ?? facility.Name;
            string decision = card != null
                ? $"你把「{rewardName}」写入下一阶段的行动方案。"
                : $"你与参与者约定继续推进「{rewardName}」，将它列入后续行动的常规安排。";
            if (activity != null)
            {
                decision = $"你选择了「{activity}」。{decision}";
            }
            return new RoomChoiceResult(rewardName, 0, card, facility, outcome: RewardOutcome(decision),
                facilityLevel: facility == null ? 0 : GetFacilityLevel(facility.Id));
        }

        private void CloseRewardRoom(RunActionKind action, int index) =>
            CloseRoom(action, index, CurrentRoom.Kind == MapRoomKind.Boss ? RunPhase.Won : RunPhase.Map);

        public bool SkipReward() => SkipReward(out _);

        public bool SkipReward(out RoomChoiceResult result)
        {
            result = null;
            if (UsesRewardPackages || SelectedCardReward != null || !(ActiveEvent is RewardRoomEvent reward)
                || (reward.IsRare && reward.Options.Count > 0))
            {
                return false;
            }

            result = new RoomChoiceResult("整理完毕", 0, null, null,
                outcome: RewardOutcome("你整理好本次记录，带着现有的计划继续前进。"));
            CloseRewardRoom(RunActionKind.SkipReward, 0);
            return true;
        }

        private string RewardOutcome(string decision)
        {
            string aftermath = CurrentLevel?.Aftermath;
            if (string.IsNullOrWhiteSpace(aftermath))
            {
                aftermath = CurrentRoom.Kind is MapRoomKind.Battle or MapRoomKind.Boss
                    ? "挑战结项后，参与人员把经验和后续建议整理成一份记录。"
                    : "你核对了这一站交来的材料，并与现场联络人确认下一步安排。";
            }
            return string.IsNullOrWhiteSpace(decision) ? aftermath : $"{aftermath}\n\n{decision}";
        }

        public bool ChooseEvent(int index) => ChooseEvent(index, out _);

        /// <summary>应用一项事件选择并完成房间，同时返回实际发放内容和资金增减。</summary>
        public bool ChooseEvent(int index, out RoomChoiceResult result)
        {
            result = null;
            if (UsesRewardPackages || !(ActiveEvent is StoryRoomEvent story))
            {
                return false;
            }

            if (story.FixedCard != null)
            {
                if (index != 0)
                {
                    return false;
                }
                // 固定牌已经在进入时加入牌组，确认只关闭房间。
                result = new RoomChoiceResult(story.Name, 0, story.FixedCard, null, outcome: story.FixedOutcome);
                CloseRoom(RunActionKind.ChooseEvent, index);
                return true;
            }
            if (index < 0 || index >= story.Choices.Count)
            {
                return false;
            }

            var choice = story.Choices[index];
            int fundsBefore = State.Funds;
            State.ChangeFunds(choice.FundsDelta);
            if (choice.Card != null)
            {
                Deck.Add(choice.Card);
            }
            var facility = choice.Facility;
            if (facility != null && CanClaim(facility))
            {
                _facilities.Add(facility);
            }
            else
            {
                facility = null;
            }

            int insightGain = State.GainInsight(choice.InsightGain);
            result = new RoomChoiceResult(choice.Name, State.Funds - fundsBefore, choice.Card, facility, insightGain,
                ResolveStoryText(choice.Outcome, choice.ConditionalOutcome), facilityLevel: facility == null ? 0 : GetFacilityLevel(facility.Id));
            ApplyStoryFlags(choice);
            CloseRoom(RunActionKind.ChooseEvent, index);
            return true;
        }

        public bool IsOptionRevealed(int index) => _revealedOptions.Contains(index);

        public bool RevealOption(int index)
        {
            int optionCount = UsesRewardPackages ? RewardPackages.Count : ActiveEvent switch
            {
                RewardRoomEvent reward => reward.Options.Count,
                StoryRoomEvent story => story.Choices.Count,
                _ => 0
            };
            if (ActiveRewardReceipt != null || SelectedCardReward != null || index < 0 || index >= optionCount
                || _revealedOptions.Contains(index) || !State.TrySpendInsight())
            {
                return false;
            }

            _revealedOptions.Add(index);
            Record(RunActionKind.RevealOption, index, 0);
            if (UsesRewardPackages)
            {
                MarkCheckpoint();
            }
            return true;
        }

        public bool TryInspectDrawPile(out IReadOnlyList<CardDefinition> drawOrder)
        {
            drawOrder = Array.Empty<CardDefinition>();
            if (Phase != RunPhase.Encounter || Battle.Snapshot.Phase != BattlePhase.Planning
                || Battle.Snapshot.PendingCardChoice != null || Battle.Snapshot.DrawCount == 0 || !State.TrySpendInsight())
            {
                return false;
            }

            drawOrder = _rawBattle.GetDrawOrder();
            Record(RunActionKind.InspectDrawPile, 0, 0);
            return true;
        }

        private void OfferRewards(MapRoom room, bool rare, bool includeBonus = true)
        {
            var cards = new List<CardDefinition>(rare ? _definition.RareCards : _definition.CommonCards);
            var level = GetLevel(room);
            var facilities = (rare ? _definition.RareFacilities : _definition.CommonFacilities)
                .Where(facility => CanClaim(facility) && (facility.RewardTopic == null || facility.RewardTopic == level?.Topic))
                .ToList();
            int cardChoices = _definition.CardRewardChoices;
            var offered = new List<RunReward>();
            var actionNames = level?.RewardActionNames;

            if (_definition.GroupRewardOptions)
            {
                AddCardRewardOptions(cards, cardChoices, offered, level);
            }
            else
            {
                // 旧存档保留逐张抽取的随机顺序及奖励索引。
                for (int i = 0; i < cardChoices && cards.Count > 0; i++)
                {
                    int chosen = _random.Next(cards.Count);
                    string hint = cardChoices > 2 ? cards[chosen].Name : i == 0
                        ? "一份夹在档案中的行动草案。" : "一张折起来的行动便笺。";
                    offered.Add(new RunReward(cards[chosen], hint));
                    cards.RemoveAt(chosen);
                }
            }

            var removal = room.Kind == MapRoomKind.RareReward && Deck.Cards.Count > 1 ? _definition.RareCardRemoval : null;
            int bonusCount = facilities.Count + (removal == null ? 0 : 1);
            if (includeBonus && bonusCount > 0)
            {
                int bonusIndex = _random.Next(bonusCount);
                if (bonusIndex == facilities.Count)
                {
                    offered.Add(removal);
                }
                else
                {
                    var facility = facilities[bonusIndex];
                    bool hasWrittenAction = actionNames?.Count > CardRewardApproaches.Length;
                    var details = RewardActionDetailsAt(level, CardRewardApproaches.Length);
                    offered.Add(_definition.GroupRewardOptions
                        ? new RunReward(facility, details.Description ?? (hasWrittenAction ? null : "与联络人讨论下一阶段的协作。"),
                            hasWrittenAction ? actionNames[CardRewardApproaches.Length] : "商议后续安排", details.Outcome)
                        : new RunReward(facility, "一份装在信封里的建设申请。"));
                }
            }

            ActiveEvent = new RewardRoomEvent(room, offered, rare, showCardChoices: cardChoices > 2 && !_definition.GroupRewardOptions);
            Phase = RunPhase.ChooseReward;
        }

        private void OfferBattleRareCard()
        {
            int chance = _definition.BattleRareCardChancePercent;
            if (chance == 0 || _definition.RareCards.Count == 0 || _random.Next(100) >= chance)
                return;

            var drafts = RewardPackages.SelectMany((package, packageIndex) => package.Items
                .Select((item, itemIndex) => (Item: item, PackageIndex: packageIndex, ItemIndex: itemIndex)))
                .Where(entry => entry.Item.Kind == RewardItemKind.ChooseCard).ToArray();
            if (drafts.Length == 0)
                return;

            var offeredIds = new HashSet<string>(RewardPackages.SelectMany(package => package.Items)
                .SelectMany(item => item.Card == null ? item.Candidates : new[] { item.Card })
                .Select(card => card.Id), StringComparer.Ordinal);
            var rareCards = _definition.RareCards.Where(card => !offeredIds.Contains(card.Id)).ToArray();
            if (rareCards.Length == 0)
                return;

            // 方案包可以复用一组普通卡，只替换选中的一个奖励包里的候选牌。
            var (draft, packageIndex, itemIndex) = drafts[_random.Next(drafts.Length)];
            var candidates = draft.Candidates.ToArray();
            candidates[candidates.Length - 1] = rareCards[_random.Next(rareCards.Length)];
            var packages = RewardPackages.ToArray();
            var package = packages[packageIndex];
            var items = package.Items.ToArray();
            items[itemIndex] = new RewardItem(draft.Kind, candidates: Array.AsReadOnly(candidates));
            packages[packageIndex] = new RewardPackage(package.Title, package.Description, package.Outcome,
                items, package.CommitmentHint, package.StoryChoice);
            RewardPackages = Array.AsReadOnly(packages);
        }

        private void AddCardRewardOptions(List<CardDefinition> cards, int choicesPerOption, List<RunReward> offered,
            RunLevelDefinition level)
        {
            var candidates = cards.GroupBy(card => card.Id, StringComparer.Ordinal).Select(group => group.First()).ToList();
            _random.Shuffle(candidates);
            if (level?.RewardCardGroups.Count > 0)
            {
                AddThemedRewardOptions(candidates, choicesPerOption, offered, level);
                return;
            }
            if (level?.PreferredRewardCards.Count > 0)
            {
                var preferred = new HashSet<string>(level.PreferredRewardCards, StringComparer.Ordinal);
                candidates = candidates.OrderByDescending(card => preferred.Contains(card.Id)).ToList();
            }
            var actionNames = level?.RewardActionNames;
            int size = Math.Min(choicesPerOption, candidates.Count);
            for (int option = 0; option < CardRewardApproaches.Length && option * size < candidates.Count; option++)
            {
                // 先为每组选不同的牌，最后一组不足时从已抽过的牌中补足。
                int offset = option * size;
                var choices = Enumerable.Range(0, size).Select(index => candidates[(offset + index) % candidates.Count]);
                var approach = CardRewardApproaches[option];
                bool hasWrittenAction = actionNames?.Count > option;
                var details = RewardActionDetailsAt(level, option);
                offered.Add(new RunReward(hasWrittenAction ? actionNames[option] : approach.Title,
                    details.Description ?? (hasWrittenAction ? null : approach.Description), choices, details.Outcome));
            }
        }

        private static void AddThemedRewardOptions(List<CardDefinition> candidates, int size,
            List<RunReward> offered, RunLevelDefinition level)
        {
            // 先给每个行动保留对应的牌，再用已洗好的奖励池补足。
            var groups = level.RewardCardGroups.Select(group => candidates.Where(card => group.Contains(card.Id))
                .Take(size).ToList()).ToArray();
            var unassigned = candidates.Where(card => !groups.Any(group => group.Contains(card))).ToList();
            for (int index = 0; index < groups.Length; index++)
            {
                var group = groups[index];
                int fill = Math.Max(0, size - group.Count);
                var extra = unassigned.Take(fill).ToArray();
                group.AddRange(extra);
                unassigned.RemoveRange(0, extra.Length);
                group.AddRange(candidates.Where(card => !group.Contains(card)).Take(size - group.Count).ToArray());
                if (group.Count == 0)
                    continue;

                var details = RewardActionDetailsAt(level, index);
                offered.Add(new RunReward(level.RewardActionNames[index], details.Description, group, details.Outcome));
            }
        }

        private static (string Description, string Outcome) RewardActionDetailsAt(RunLevelDefinition level, int index) =>
            level != null && index < level.RewardActionDetails.Count ? level.RewardActionDetails[index] : default;

        private StoryRoomEvent CreateStory(MapRoom room)
        {
            var cards = _definition.CommonCards;
            // 固定关卡使用自己的事件模板。随机事件仍先抽事件，再按选项配置抽牌。
            var story = GetLevel(room)?.Story ?? _definition.Stories[_random.Next(_definition.Stories.Count)];
            var card = story.RandomCardChoiceIndex < 0 || cards.Count == 0 ? null : cards[_random.Next(cards.Count)];
            return story.CreateRoom(room, card);
        }

        private void CloseRoom(RunActionKind action, int value, RunPhase nextPhase = RunPhase.Map)
        {
            ActiveEvent = null;
            SelectedCardReward = null;
            ActiveRewardReceipt = null;
            RewardPackages = Array.Empty<RewardPackage>();
            _revealedOptions.Clear();
            bool finishedPractice = IsPractice && nextPhase == RunPhase.Map && CurrentRoom.NextRoomIds.Count == 0;
            Phase = State.Funds == 0 ? RunPhase.Lost : finishedPractice ? RunPhase.Won : nextPhase;
            Record(action, value, 0);
            MarkCheckpoint();
        }
    }
}
