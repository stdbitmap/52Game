using System.Collections.Generic;
using System.Linq;
using Game.Contracts;
using Game.Core;
using static Game.Contracts.CardEffectCondition;
using static Game.Contracts.CardEffectKind;

namespace Game.Content
{
    internal static class PlaytestFeedback
    {
        internal static ScenarioDefinition Apply(ScenarioDefinition previous)
        {
            var old = previous.Terms;
            var terms = previous.Id == "ecology" ? RenameEcology(old) : old;
            var revisedCards = new Dictionary<CardDefinition, CardDefinition>();

            CardDefinition Revise(CardDefinition card)
            {
                if (!revisedCards.TryGetValue(card, out var revised))
                {
                    revised = ReviseCard(old.Id, card);
                    revisedCards.Add(card, revised);
                }
                return revised;
            }

            var run = previous.Run.WithPlaytestFeedback(Revise, room => PlaytestVictoryText.Apply(old.Id, room), terms);
            var priorBattle = previous.StandaloneBattle;
            var battle = new ChallengeDefinition(terms, priorBattle.TurnLimit, priorBattle.BenefitTarget,
                priorBattle.CardsPerTurn, priorBattle.StartingDeck.Select(Revise));
            var history = Enumerable.Range(0, previous.Run.ContentRevision + 1).Select(previous.FindRun)
                .Where(version => version != null).ToArray();
            return new ScenarioDefinition(run, battle, history);
        }

        private static ScenarioTerms RenameEcology(ScenarioTerms previous)
        {
            const string title = "青溪十年";
            var text = previous.Text;
            var scenarioText = new ScenarioText(text.Briefing, routeTitle: title, battleTitle: text.BattleTitle,
                bossTitle: text.BossTitle, victoryTitle: text.VictoryTitle, defeatTitle: text.DefeatTitle,
                defeatDescription: text.DefeatDescription, victoryDescription: text.VictoryDescription,
                partialVictoryDescription: text.PartialVictoryDescription);
            return new ScenarioTerms(previous.Id, title, previous.BenefitName, previous.FacilityName,
                scenarioText, previous.HealthName, previous.BonusName);
        }

        private static CardDefinition ReviseCard(string scenarioId, CardDefinition card)
        {
            IReadOnlyList<CardEffect> effects = card.Id switch
            {
                "eco_flood_patrol" => new[] { new CardEffect(GainBenefit, 15), new CardEffect(GainBenefit, 6, FirstCard) },
                "eco_mine_drainage" => new[] { new CardEffect(GainBenefit, 15), new CardEffect(GainBenefit, 6, LastCard) },
                "technology_quality_sampling" => new[]
                {
                    new CardEffect(GainBenefit, 15),
                    new CardEffect(Draw, 1, LastCard),
                    new CardEffect(GainBenefit, 4, PreviousEffectDrewCards)
                },
                _ => card.Effects
            };

            if (scenarioId is not ("culture" or "economy"))
            {
                return effects == card.Effects ? card : new CardDefinition(card.Id, card.Name, effects,
                    card.Keywords, card.ArtworkAddress, card.DescriptionAddress, card.Rarity);
            }

            CardKeyword keywords = card.Keywords | (card.Id switch
            {
                "culture_knife" or "culture_ledger" or "culture_photo"
                    or "economy_ledger" or "economy_gauge" or "economy_handover" => CardKeyword.Innate,
                "culture_sample" or "culture_batch" or "economy_trial" or "economy_restart" => CardKeyword.Exhaust,
                _ => CardKeyword.None
            });
            string folder = scenarioId == "culture" ? "Culture" : "Economy";
            bool exhibition = card.Id == "culture_sign";
            return new CardDefinition(card.Id, exhibition ? "展品说明" : card.Name, effects, keywords,
                $"CardArt/{folder}/{card.Id}", exhibition ? "CardDescriptions/culture_sign" : card.DescriptionAddress,
                card.Rarity);
        }
    }
}
