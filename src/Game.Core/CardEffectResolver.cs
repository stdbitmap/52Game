using System;
using System.Collections.Generic;
using Game.Contracts;

namespace Game.Core
{
    /// <summary>本卡触发时的队列与回合状态，用于判定条件和动态收益。</summary>
    internal readonly struct CardEffectContext
    {
        internal CardEffectContext(int earlierCards, int laterCards, bool isQueueFull, bool isLastCard,
            bool hasQueuePosition = true)
        {
            EarlierCards = earlierCards;
            LaterCards = laterCards;
            IsQueueFull = isQueueFull;
            IsLastCard = isLastCard;
            HasQueuePosition = hasQueuePosition;
        }

        internal int EarlierCards { get; }
        internal int LaterCards { get; }
        internal bool IsQueueFull { get; }
        internal bool IsLastCard { get; }
        internal bool HasQueuePosition { get; }
    }

    /// <summary>按卡牌定义的顺序执行效果，保留每步结果供后续效果和界面读取。</summary>
    internal static class CardEffectResolver
    {
        internal static IEnumerable<BattleCardChoice> Resolve(
            CardInstance card,
            int slotIndex,
            IReadOnlyList<CardEffect> effects,
            CardEffectContext context,
            BattleSession battle,
            List<CardResolution> queueResolutions)
        {
            var resolutions = new List<CardEffectResolution>(effects.Count);
            CardEffectResolution previous = null;

            foreach (var effect in effects)
            {
                CardEffectResolution result;
                if (!MeetsCondition(effect.Condition, context, previous))
                {
                    result = CardEffectResolution.Skipped(effect);
                }
                else if (effect.RequiresCardChoice)
                {
                    var choice = battle.CreateDiscardChoice(card, effect);
                    int moved = 0;
                    if (choice != null)
                    {
                        yield return choice;
                        moved = battle.MoveChosenDiscardCard(effect.Destination);
                    }
                    result = new CardEffectResolution(effect, cardsMoved: moved);
                }
                else if (effect.Kind == CardEffectKind.ResolveQueuedCard)
                {
                    var nested = battle.ResolveNextQueuedCard(queueResolutions);
                    if (nested != null)
                    {
                        foreach (var choice in nested)
                            yield return choice;
                    }
                    result = new CardEffectResolution(effect, cardsDequeued: nested == null ? 0 : 1);
                }
                else
                {
                    result = Apply(effect, card, slotIndex, context, battle);
                }

                // 上一步只看同一卡上的紧邻效果。按抽牌数加收益则统计本回合已发生的所有效果抽牌。
                previous = result;
                resolutions.Add(result);
                battle.RecordEffect(card, context.HasQueuePosition ? slotIndex : -1, result);
            }

            queueResolutions.Add(new CardResolution(card, slotIndex, resolutions));
        }

        private static bool MeetsCondition(
            CardEffectCondition condition, CardEffectContext context, CardEffectResolution previous)
        {
            return condition switch
            {
                CardEffectCondition.Always => true,
                CardEffectCondition.FirstCard => context.HasQueuePosition && context.EarlierCards == 0,
                CardEffectCondition.LastCard => context.IsLastCard,
                CardEffectCondition.FullQueue => context.IsQueueFull,
                CardEffectCondition.PreviousEffectDrewCards => previous?.CardsDrawn > 0,
                CardEffectCondition.PreviousEffectMovedCards => previous?.CardsMoved > 0,
                CardEffectCondition.PreviousEffectPushedCard => previous?.CardsPushed > 0,
                _ => throw new ArgumentOutOfRangeException(nameof(condition), condition, null)
            };
        }

        private static CardEffectResolution Apply(CardEffect effect, CardInstance card, int slotIndex,
            CardEffectContext context, BattleSession battle)
        {
            switch (effect.Kind)
            {
                case CardEffectKind.Draw:
                    return new CardEffectResolution(effect, cardsDrawn: battle.DrawFromEffect(effect.Amount));
                case CardEffectKind.MoveCards:
                    return new CardEffectResolution(effect, cardsMoved: battle.MoveCards(effect));
                case CardEffectKind.CreateCards:
                    return new CardEffectResolution(effect, cardsCreated: battle.CreateCards(effect));
                case CardEffectKind.PushToQueue:
                    return new CardEffectResolution(effect, cardsPushed: battle.PushToQueue(effect) ? 1 : 0);
                case CardEffectKind.NextTurn:
                    return new CardEffectResolution(effect,
                        operationsScheduled: battle.ScheduleNextTurn(card, slotIndex, effect.Operation) ? 1 : 0);
                case CardEffectKind.ChangeQueueCapacity:
                    return new CardEffectResolution(effect, queueCapacityDelta: battle.ChangeQueueCapacity(effect.Amount));
            }

            int multiplier = effect.Kind switch
            {
                CardEffectKind.GainBenefit => 1,
                CardEffectKind.GainBenefitPerEarlierCard => context.EarlierCards,
                CardEffectKind.GainBenefitPerLaterCard => context.LaterCards,
                CardEffectKind.GainBenefitPerDrawnCard => battle.EffectDrawsThisTurn,
                _ => throw new InvalidOperationException($"Unsupported card effect: {effect.Kind}.")
            };
            return new CardEffectResolution(effect, (long)effect.Amount * multiplier, cardsDrawn: 0);
        }
    }
}
