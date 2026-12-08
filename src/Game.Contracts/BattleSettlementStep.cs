using System.Collections.Generic;

namespace Game.Contracts
{
    public enum BattleSettlementKind
    {
        CardStarted,
        EffectResolved,
        CardExited,
        TurnStarted
    }

    /// <summary>结算过程中的一个界面时点。队列和手牌是该步完成时的只读副本。</summary>
    public sealed class BattleSettlementStep
    {
        public BattleSettlementStep(BattleSettlementKind kind, int turn, int queueCapacity,
            IEnumerable<CardInstance> queue, IEnumerable<CardInstance> hand, int drawCount, int discardCount,
            CardInstance card = null, int slotIndex = -1, CardEffectResolution effect = null,
            bool cardWasPlayed = true, long openingBenefit = 0)
        {
            Kind = kind;
            Turn = turn;
            QueueCapacity = queueCapacity;
            Queue = new List<CardInstance>(queue).AsReadOnly();
            Hand = new List<CardInstance>(hand).AsReadOnly();
            DrawCount = drawCount;
            DiscardCount = discardCount;
            Card = card;
            SlotIndex = slotIndex;
            Effect = effect;
            CardWasPlayed = cardWasPlayed;
            BenefitGained = effect?.BenefitGained ?? openingBenefit;
        }

        public BattleSettlementKind Kind { get; }
        public int Turn { get; }
        public int QueueCapacity { get; }
        /// <summary>缩容时暂时包含仍在结算、尚未出队的槽位。</summary>
        public IReadOnlyList<CardInstance> Queue { get; }
        public IReadOnlyList<CardInstance> Hand { get; }
        public int DrawCount { get; }
        public int DiscardCount { get; }
        public CardInstance Card { get; }
        /// <summary>当前卡牌所在的槽位。延期效果和回合开始没有结算槽位。</summary>
        public int SlotIndex { get; }
        public CardEffectResolution Effect { get; }
        public bool CardWasPlayed { get; }
        public long BenefitGained { get; }
    }
}
