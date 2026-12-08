using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Contracts
{
    /// <summary>当前挑战的阶段，只有规划阶段接受玩家命令。</summary>
    public enum BattlePhase
    {
        Planning,
        Won,
        Lost
    }

    /// <summary>单条卡牌效果的实际执行结果。</summary>
    public sealed class CardEffectResolution
    {
        public CardEffectResolution(CardEffect effect, long benefitPerGrant, int cardsDrawn)
            : this(true, effect, benefitPerGrant, cardsDrawn, 0, 0, 0, 0, 0, 0)
        {
        }

        public CardEffectResolution(CardEffect effect, long benefitPerGrant = 0, int cardsDrawn = 0,
            int cardsMoved = 0, int cardsCreated = 0, int operationsScheduled = 0, int cardsPushed = 0,
            int queueCapacityDelta = 0, int cardsDequeued = 0)
            : this(true, effect, benefitPerGrant, cardsDrawn, cardsMoved, cardsCreated, operationsScheduled, cardsPushed,
                queueCapacityDelta, cardsDequeued)
        {
        }

        private CardEffectResolution(bool applied, CardEffect effect, long benefitPerGrant, int cardsDrawn,
            int cardsMoved, int cardsCreated, int operationsScheduled, int cardsPushed,
            int queueCapacityDelta, int cardsDequeued)
        {
            Effect = effect ?? throw new ArgumentNullException(nameof(effect));
            BenefitPerGrant = benefitPerGrant;
            Applied = applied;
            CardsDrawn = cardsDrawn;
            CardsMoved = cardsMoved;
            CardsCreated = cardsCreated;
            OperationsScheduled = operationsScheduled;
            CardsPushed = cardsPushed;
            QueueCapacityDelta = queueCapacityDelta;
            CardsDequeued = cardsDequeued;
        }

        /// <summary>记录条件未满足的效果，保留它在卡牌效果列表中的位置。</summary>
        public static CardEffectResolution Skipped(CardEffect effect)
        {
            return new CardEffectResolution(false, effect, 0, 0, 0, 0, 0, 0, 0, 0);
        }

        public CardEffect Effect { get; }

        /// <summary>是否执行了效果。实际收益和操作数量可以为 0。</summary>
        public bool Applied { get; }

        /// <summary>套用队列和抽牌计数后，每段实际获得的收益。</summary>
        public long BenefitPerGrant { get; }

        /// <summary>本条效果的收益段数。未触发或无收益效果时为 0。</summary>
        public int BenefitGrantCount => Applied && Effect.GrantsBenefitDirectly ? Effect.RepeatCount : 0;

        public long BenefitGained => BenefitPerGrant * BenefitGrantCount;
        public int CardsDrawn { get; }
        public int CardsMoved { get; }
        public int CardsCreated { get; }
        public int OperationsScheduled { get; }
        public int CardsPushed { get; }
        public int QueueCapacityDelta { get; }
        public int CardsDequeued { get; }
    }

    /// <summary>一张卡牌的结算记录，包含所在槽位、收益与抽牌总数，以及按顺序执行的效果。</summary>
    public sealed class CardResolution
    {
        public CardResolution(CardInstance card, int slotIndex, long benefitGained, int cardsDrawn)
            : this(card, slotIndex, Array.Empty<CardEffectResolution>())
        {
            BenefitGained = benefitGained;
            CardsDrawn = cardsDrawn;
        }

        public CardResolution(CardInstance card, int slotIndex, IEnumerable<CardEffectResolution> effectResolutions)
        {
            Card = card ?? throw new ArgumentNullException(nameof(card));
            SlotIndex = slotIndex;

            var effects = new List<CardEffectResolution>(effectResolutions);
            EffectResolutions = effects.AsReadOnly();
            BenefitGained = effects.Sum(effect => effect.BenefitGained);
            CardsDrawn = effects.Sum(effect => effect.CardsDrawn);
        }

        public CardInstance Card { get; }
        public int SlotIndex { get; }
        public long BenefitGained { get; }
        public int CardsDrawn { get; }

        /// <summary>单卡内按声明顺序排列的只读明细，包含未触发的效果。仅提供汇总时，此列表为空。</summary>
        public IReadOnlyList<CardEffectResolution> EffectResolutions { get; }
    }

    /// <summary>牌堆里一类牌的当前张数。汇总中只有牌定义与数量。</summary>
    public sealed class PileCardSummary
    {
        public PileCardSummary(CardDefinition definition, int count)
        {
            Definition = definition ?? throw new ArgumentNullException(nameof(definition));
            Count = count;
        }

        public CardDefinition Definition { get; }
        public int Count { get; }
    }

    /// <summary>当前暂停结算的移牌效果，以及可选择的卡牌实例。</summary>
    public sealed class BattleCardChoice
    {
        public BattleCardChoice(CardInstance trigger, CardEffect effect, IEnumerable<CardInstance> candidates)
        {
            Trigger = trigger;
            Effect = effect;
            Candidates = new List<CardInstance>(candidates).AsReadOnly();
        }

        public CardInstance Trigger { get; }
        public CardEffect Effect { get; }
        public IReadOnlyList<CardInstance> Candidates { get; }
    }

    /// <summary>
    /// 一次读取所得的完整战斗状态。手牌、队列和结算记录均为只读副本，
    /// 界面可保留旧快照，用于比较变化和播放反馈。
    /// </summary>
    public sealed class BattleSnapshot
    {
        /// <summary>无容量调整时的默认槽位数。当前槽位数取 Queue.Count。</summary>
        public const int QueueCapacity = 5;
        public const int MinQueueCapacity = 1;
        public const int MaxQueueCapacity = 8;
        public const int HandCapacity = 8;

        public BattleSnapshot(
            int revision,
            ScenarioTerms scenario,
            BattlePhase phase,
            int turn,
            int turnLimit,
            long benefit,
            long benefitTarget,
            IEnumerable<CardInstance> hand,
            IEnumerable<CardInstance> queue,
            int drawCount,
            int discardCount,
            int lastResolvedTurn,
            IEnumerable<CardResolution> lastResolutions,
            IEnumerable<CardResolution> immediateResolutions = null,
            IEnumerable<PileCardSummary> drawPileContents = null,
            IEnumerable<PileCardSummary> discardPileContents = null,
            IEnumerable<CardResolution> startOfTurnResolutions = null,
            bool canFinishWithQueuedCards = false, BattleCardChoice pendingCardChoice = null)
        {
            var queueSlots = new List<CardInstance>(queue);
            if (queueSlots.Count < MinQueueCapacity || queueSlots.Count > MaxQueueCapacity)
            {
                throw new ArgumentException($"The queue must contain {MinQueueCapacity} to {MaxQueueCapacity} slots.", nameof(queue));
            }

            Revision = revision;
            Scenario = scenario ?? throw new ArgumentNullException(nameof(scenario));
            Phase = phase;
            Turn = turn;
            TurnLimit = turnLimit;
            Benefit = benefit;
            BenefitTarget = benefitTarget;
            Hand = new List<CardInstance>(hand).AsReadOnly();
            Queue = queueSlots.AsReadOnly();
            DrawCount = drawCount;
            DiscardCount = discardCount;
            DrawPileContents = new List<PileCardSummary>(drawPileContents ?? Array.Empty<PileCardSummary>()).AsReadOnly();
            DiscardPileContents = new List<PileCardSummary>(discardPileContents ?? Array.Empty<PileCardSummary>()).AsReadOnly();
            LastResolvedTurn = lastResolvedTurn;
            LastResolutions = new List<CardResolution>(lastResolutions).AsReadOnly();
            ImmediateResolutions = new List<CardResolution>(
                immediateResolutions ?? Array.Empty<CardResolution>()).AsReadOnly();
            StartOfTurnResolutions = new List<CardResolution>(
                startOfTurnResolutions ?? Array.Empty<CardResolution>()).AsReadOnly();
            PendingCardChoice = pendingCardChoice;
            CanFinishEarly = phase == BattlePhase.Planning && pendingCardChoice == null
                && benefit >= benefitTarget
                && (canFinishWithQueuedCards || queueSlots.All(card => card == null));
        }

        /// <summary>当前挑战的快照版本。提交命令时传回读取操作所依据的版本。</summary>
        public int Revision { get; }
        public ScenarioTerms Scenario { get; }
        public BattlePhase Phase { get; }
        public BattleCardChoice PendingCardChoice { get; }

        /// <summary>当前回合编号，从 1 开始。挑战结束时保留结束所在的回合编号。</summary>
        public int Turn { get; }
        public int TurnLimit { get; }
        public long Benefit { get; }
        public long BenefitTarget { get; }
        public IReadOnlyList<CardInstance> Hand { get; }

        /// <summary>当前槽位从左至右排列，索引从 0 开始，值为 null 表示空槽。</summary>
        public IReadOnlyList<CardInstance> Queue { get; }
        public int DrawCount { get; }
        public int DiscardCount { get; }

        /// <summary>抽牌堆的牌名与数量，结果与实际抽牌顺序无关。</summary>
        public IReadOnlyList<PileCardSummary> DrawPileContents { get; }

        /// <summary>弃牌堆的牌名与数量，结果与弃牌先后无关。</summary>
        public IReadOnlyList<PileCardSummary> DiscardPileContents { get; }

        /// <summary>最近一次结束回合命令结算的回合编号。尚未结算过任何回合时为 0。</summary>
        public int LastResolvedTurn { get; }

        /// <summary>
        /// 最近一次结束回合的逐卡记录，先记录本轮馈赠，再记录按槽位结算的卡牌。
        /// 拖拽后的界面刷新可继续展示旧记录。
        /// </summary>
        public IReadOnlyList<CardResolution> LastResolutions { get; }

        /// <summary>当前回合规划阶段已实际触发的结算。结束回合后并入 LastResolutions。</summary>
        public IReadOnlyList<CardResolution> ImmediateResolutions { get; }

        /// <summary>本回合开局时执行的延期操作，槽位来自原卡牌的触发记录。</summary>
        public IReadOnlyList<CardResolution> StartOfTurnResolutions { get; }

        /// <summary>已达标且可以提前完成。馈赠使本回合达标时，提前完成会先结算剩余队列。</summary>
        public bool CanFinishEarly { get; }
    }
}
