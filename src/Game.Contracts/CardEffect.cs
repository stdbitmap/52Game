using System;

namespace Game.Contracts
{
    /// <summary>卡牌结算时可执行的效果类型。</summary>
    public enum CardEffectKind
    {
        /// <summary>每段增加指定数量的本场挑战收益。默认只结算一段。</summary>
        GainBenefit,

        /// <summary>按本回合先前已打出的卡牌张数增加收益。</summary>
        GainBenefitPerEarlierCard,

        /// <summary>从牌堆抽取指定张数的牌。牌不足时，结算记录保存实际抽到的张数。</summary>
        Draw,

        /// <summary>队列中每有一张排在本卡之后的牌，就增加指定数量的收益。</summary>
        GainBenefitPerLaterCard,

        /// <summary>按本回合结算时实际抽到的牌数增加收益，基础抽牌不计入。</summary>
        GainBenefitPerDrawnCard,
        MoveCards,
        CreateCards,
        NextTurn,
        PushToQueue,
        ChangeQueueCapacity,
        ResolveQueuedCard
    }

    /// <summary>可供卡牌效果查找或放入卡牌的位置。</summary>
    public enum CardEffectZone
    {
        Hand,
        DrawPileTop,
        DrawPileBottom,
        DiscardPile,
        /// <summary>移出本场挑战，只可作为移牌的目标位置。</summary>
        Removed,
        /// <summary>检索整副抽牌堆，只可作为来源。</summary>
        DrawPile
    }

    /// <summary>在即将执行一条效果时判断的条件。</summary>
    public enum CardEffectCondition
    {
        /// <summary>无条件执行。</summary>
        Always,

        /// <summary>本卡是本轮第一张实际打出的牌。队列左侧的空槽不计入。</summary>
        FirstCard,

        /// <summary>轮到本卡时没有其他待结算的牌。馈赠按它触发时的队列判断。</summary>
        LastCard,

        /// <summary>结算开始时，当前容量的槽位都已占用。</summary>
        FullQueue,

        /// <summary>同一张牌上紧邻的上一条效果实际抽到至少一张牌。</summary>
        PreviousEffectDrewCards,
        PreviousEffectMovedCards,
        PreviousEffectPushedCard
    }

    /// <summary>一条不可变的效果配置，由战斗核心在结算时读取。</summary>
    public sealed class CardEffect
    {
        public CardEffect(CardEffectKind kind, int amount)
            : this(kind, amount, CardEffectCondition.Always)
        {
        }

        public CardEffect(CardEffectKind kind, int amount, int repeatCount)
            : this(kind, amount, CardEffectCondition.Always, repeatCount)
        {
        }

        /// <param name="kind">效果类型。</param>
        /// <param name="amount">单段收益、每张牌对应的收益，或请求抽牌的张数。</param>
        /// <param name="condition">执行此效果前检查的条件。同一卡上的其他效果依次独立判断。</param>
        /// <param name="repeatCount">固定收益的段数，其余效果为 1。</param>
        public CardEffect(
            CardEffectKind kind, int amount, CardEffectCondition condition, int repeatCount = 1)
            : this(condition, kind, amount, repeatCount)
        {
            if (kind != CardEffectKind.Draw && !GrantsBenefitDirectly)
            {
                throw new ArgumentOutOfRangeException(nameof(kind), "Use the factory method for effects that require an operation or card zone.");
            }
        }

        private CardEffect(CardEffectCondition condition, CardEffectKind kind, int amount, int repeatCount = 1)
        {
            if (amount < 0 && kind != CardEffectKind.ChangeQueueCapacity)
            {
                throw new ArgumentOutOfRangeException(nameof(amount));
            }

            if (!Enum.IsDefined(typeof(CardEffectCondition), condition))
            {
                throw new ArgumentOutOfRangeException(nameof(condition));
            }

            if (repeatCount < 1 || (kind != CardEffectKind.GainBenefit && repeatCount != 1))
            {
                throw new ArgumentOutOfRangeException(nameof(repeatCount), "Only fixed benefit can have multiple grants.");
            }

            Kind = kind;
            Amount = amount;
            Condition = condition;
            RepeatCount = repeatCount;
        }

        /// <summary>按区域顺序查找符合条件的牌，移动最多 count 张。</summary>
        public static CardEffect MoveCards(
            CardEffectZone source, CardEffectZone destination, int count,
            CardDefinition matchingCard = null, CardKeyword requiredKeywords = CardKeyword.None,
            CardEffectCondition condition = CardEffectCondition.Always)
        {
            ValidateDestination(destination, allowRemoved: true);
            if (source == destination)
            {
                throw new ArgumentException("Source and destination must differ.", nameof(destination));
            }

            return FromZone(CardEffectKind.MoveCards, source, count, matchingCard, requiredKeywords, condition, destination);
        }

        /// <summary>结算时由玩家选择弃牌堆中的一张牌，也可以跳过。</summary>
        public static CardEffect ChooseDiscardCard(CardEffectZone destination,
            CardEffectCondition condition = CardEffectCondition.Always)
        {
            if (destination is not (CardEffectZone.Hand or CardEffectZone.DrawPileTop or CardEffectZone.DrawPileBottom))
                throw new ArgumentOutOfRangeException(nameof(destination));

            return new CardEffect(condition, CardEffectKind.MoveCards, 1)
            {
                Source = CardEffectZone.DiscardPile,
                Destination = destination,
                RequiresCardChoice = true
            };
        }

        /// <summary>将来源中的一张实际卡牌压入最左空槽。队列已满时保留原牌位置。</summary>
        public static CardEffect PushToQueue(CardEffectZone source, CardDefinition matchingCard = null,
            CardKeyword requiredKeywords = CardKeyword.None, CardEffectCondition condition = CardEffectCondition.Always)
        {
            return FromZone(CardEffectKind.PushToQueue, source, 1, matchingCard, requiredKeywords, condition);
        }

        /// <summary>调整本回合队列容量。delta 为正时扩大，为负时缩小。</summary>
        public static CardEffect ChangeQueueCapacity(int delta, CardEffectCondition condition = CardEffectCondition.Always)
        {
            return new CardEffect(condition, CardEffectKind.ChangeQueueCapacity, delta);
        }

        /// <summary>立即处理最左一个待结算的队列槽位。此效果只能配置在馈赠牌上。</summary>
        public static CardEffect ResolveQueuedCard(CardEffectCondition condition = CardEffectCondition.Always)
        {
            return new CardEffect(condition, CardEffectKind.ResolveQueuedCard, 1);
        }

        private static CardEffect FromZone(CardEffectKind kind, CardEffectZone source, int count,
            CardDefinition matchingCard, CardKeyword requiredKeywords, CardEffectCondition condition,
            CardEffectZone destination = default)
        {
            ValidateZone(source, nameof(source), allowRemoved: false);
            if ((requiredKeywords & ~CardDefinition.AvailableKeywords) != 0)
            {
                throw new ArgumentOutOfRangeException(nameof(requiredKeywords));
            }

            return new CardEffect(condition, kind, count)
            {
                Source = source,
                Destination = destination,
                Card = matchingCard,
                RequiredKeywords = requiredKeywords
            };
        }

        /// <summary>为本场挑战生成指定定义的临时卡牌实例。</summary>
        public static CardEffect CreateCards(
            CardDefinition card, CardEffectZone destination, int count = 1,
            CardEffectCondition condition = CardEffectCondition.Always)
        {
            ValidateDestination(destination, allowRemoved: false);
            return new CardEffect(condition, CardEffectKind.CreateCards, count)
            {
                Card = card ?? throw new ArgumentNullException(nameof(card)),
                Destination = destination
            };
        }

        /// <summary>排程时检查外层条件，指定操作在下回合基础抽牌后执行。</summary>
        public static CardEffect NextTurn(CardEffect operation, CardEffectCondition condition = CardEffectCondition.Always)
        {
            return new CardEffect(condition, CardEffectKind.NextTurn, 0)
            {
                Operation = operation ?? throw new ArgumentNullException(nameof(operation))
            };
        }

        private static void ValidateZone(CardEffectZone zone, string parameter, bool allowRemoved)
        {
            if (!Enum.IsDefined(typeof(CardEffectZone), zone) || (!allowRemoved && zone == CardEffectZone.Removed))
            {
                throw new ArgumentOutOfRangeException(parameter);
            }
        }

        private static void ValidateDestination(CardEffectZone destination, bool allowRemoved)
        {
            ValidateZone(destination, nameof(destination), allowRemoved);
            if (destination == CardEffectZone.DrawPile)
                throw new ArgumentOutOfRangeException(nameof(destination), "Specify the top or bottom of the draw pile.");
        }

        public CardEffectKind Kind { get; }

        /// <summary>根据效果类型表示收益、卡牌张数或容量增减。</summary>
        public int Amount { get; }

        public CardEffectCondition Condition { get; }

        /// <summary>固定收益在单张牌内的段数。多段收益仍只占一个槽位。</summary>
        public int RepeatCount { get; }

        public CardEffectZone Source { get; private set; }
        public CardEffectZone Destination { get; private set; }
        /// <summary>造牌使用的卡牌定义，或按稳定 ID 匹配的移牌筛选条件。</summary>
        public CardDefinition Card { get; private set; }
        public CardKeyword RequiredKeywords { get; private set; }
        public CardEffect Operation { get; private set; }
        public bool RequiresCardChoice { get; private set; }

        internal bool RequiresGift => Kind == CardEffectKind.ResolveQueuedCard || (Operation?.RequiresGift ?? false);

        internal bool GrantsBenefitDirectly => Kind is CardEffectKind.GainBenefit
            or CardEffectKind.GainBenefitPerEarlierCard or CardEffectKind.GainBenefitPerLaterCard
            or CardEffectKind.GainBenefitPerDrawnCard;
    }
}
