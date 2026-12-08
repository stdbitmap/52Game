using System;
using System.Collections.Generic;
using System.Linq;
using Game.Contracts;
using Game.Core;

namespace Game.Content
{
    /// <summary>列出指定版本的单局中能获得或生成的卡牌。</summary>
    public static class CardCatalog
    {
        public static IReadOnlyList<CardDefinition> ForRun(RunDefinition run)
        {
            var cards = new Dictionary<string, CardDefinition>(StringComparer.Ordinal);
            var stories = run.Route != null
                ? run.Route.Rooms.Select(entry => entry.Room.Story)
                : run.Levels.Select(level => level.Story).Concat(run.Stories);

            // 优先展示玩家实际领取的版本，例如带固有的起始牌。
            foreach (var starter in run.StarterSets)
            {
                foreach (var card in starter.Cards)
                    cards.TryAdd(card.Id, card);
                if (starter.OpeningChoice?.Card is CardDefinition openingCard)
                    cards.TryAdd(openingCard.Id, openingCard);
            }
            foreach (var card in run.CommonCards.Concat(run.RareCards))
                cards.TryAdd(card.Id, card);
            foreach (var story in stories)
            {
                if (story.FixedCard != null)
                    cards.TryAdd(story.FixedCard.Id, story.FixedCard);
                foreach (var choice in story.Choices)
                {
                    if (choice.Card != null)
                        cards.TryAdd(choice.Card.Id, choice.Card);
                }
            }

            foreach (var card in cards.Values.ToArray())
                AddGeneratedCards(card, cards);

            return Array.AsReadOnly(cards.Values.OrderBy(card => card.Id, StringComparer.Ordinal).ToArray());
        }

        private static void AddGeneratedCards(CardDefinition card, Dictionary<string, CardDefinition> cards)
        {
            foreach (var effect in card.Effects)
            {
                // 延后的操作也可以生成只在战斗里出现的牌。
                for (var operation = effect; operation != null; operation = operation.Operation)
                {
                    if (operation.Kind == CardEffectKind.CreateCards && cards.TryAdd(operation.Card.Id, operation.Card))
                        AddGeneratedCards(operation.Card, cards);
                }
            }
        }
    }
}
