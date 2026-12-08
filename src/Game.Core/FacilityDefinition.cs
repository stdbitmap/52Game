using System;

namespace Game.Core
{
    public enum FacilityEffect
    {
        None,
        OpeningBenefit,
        OpeningDraw,
        QueueCapacity,
        TurnBenefit,
        VictoryRecovery,
        LossProtection,
        FirstTurnHealthCost,
        LaterTurnDraw
    }

    /// <summary>本局持有的被动加成。旧剧本中的加成仍可只配置名称。</summary>
    public sealed class FacilityDefinition
    {
        public FacilityDefinition(string id, string name, FacilityEffect effect = FacilityEffect.None, int amount = 0,
            FacilityEffect drawback = FacilityEffect.None, int drawbackAmount = 0, string rewardTopic = null)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("A facility needs an ID.", nameof(id));
            }

            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("A facility needs a name.", nameof(name));
            }

            if (!Enum.IsDefined(typeof(FacilityEffect), effect))
            {
                throw new ArgumentOutOfRangeException(nameof(effect));
            }

            if (effect == FacilityEffect.None ? amount != 0 : amount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount));
            }

            if (drawback is not (FacilityEffect.None or FacilityEffect.OpeningDraw or FacilityEffect.LaterTurnDraw or FacilityEffect.QueueCapacity
                or FacilityEffect.FirstTurnHealthCost) || (drawback == FacilityEffect.None ? drawbackAmount != 0 : drawbackAmount <= 0))
            {
                throw new ArgumentException("A drawback must reduce draw or queue capacity, or raise first-turn health cost.",
                    nameof(drawback));
            }

            Id = id;
            Name = name;
            Effect = effect;
            Amount = amount;
            Drawback = drawback;
            DrawbackAmount = drawbackAmount;
            RewardTopic = rewardTopic;
        }

        public string Id { get; }
        public string Name { get; }
        public FacilityEffect Effect { get; }
        public int Amount { get; }
        public FacilityEffect Drawback { get; }
        public int DrawbackAmount { get; }
        public string RewardTopic { get; }

        internal long AmountFor(FacilityEffect effect)
        {
            long benefit = Effect == effect ? Amount : 0;
            long cost = Drawback == effect ? DrawbackAmount : 0;
            return effect == FacilityEffect.FirstTurnHealthCost ? benefit + cost : benefit - cost;
        }
    }
}
