using System;
using System.Collections.Generic;
using System.Linq;
using Game.Contracts;
using Game.Core;

namespace Game.Content
{
    /// <summary>地图演示使用的套装、奖励池和挑战参数。</summary>
    public static class RunDemoContent
    {
        private static readonly CardDefinition DetailPlan = new CardDefinition(
            "detail_plan", "细化方案", new[]
            {
                new CardEffect(CardEffectKind.GainBenefit, 9),
                new CardEffect(CardEffectKind.GainBenefitPerLaterCard, 1)
            });

        private static readonly CardDefinition JointWork = new CardDefinition(
            "joint_work", "联合协作", new[]
            {
                new CardEffect(CardEffectKind.GainBenefit, 4),
                new CardEffect(CardEffectKind.GainBenefitPerEarlierCard, 3)
            });

        private static readonly CardDefinition Supplies = new CardDefinition(
            "additional_supplies", "补充材料", new[]
            {
                new CardEffect(CardEffectKind.GainBenefit, 7),
                new CardEffect(CardEffectKind.Draw, 1)
            });

        private static readonly CardDefinition IntegratedWork = new CardDefinition(
            "integrated_work", "统合推进", new[]
            {
                new CardEffect(CardEffectKind.GainBenefit, 15),
                new CardEffect(CardEffectKind.Draw, 1)
            }, rarity: CardRarity.Rare);

        private static readonly CardDefinition CombinedEffort = new CardDefinition(
            "combined_effort", "整体联动", new[]
            {
                new CardEffect(CardEffectKind.GainBenefit, 5),
                new CardEffect(CardEffectKind.GainBenefitPerEarlierCard, 6)
            }, rarity: CardRarity.Rare);

        private static readonly CardDefinition SpecialGrant = new CardDefinition(
            "special_grant", "特别拨款",
            new[] { new CardEffect(CardEffectKind.GainBenefit, 27) }, CardKeyword.Gift, rarity: CardRarity.Rare);

        private static readonly CardDefinition[] Rewards =
        {
            DetailPlan, JointWork, Supplies, IntegratedWork, CombinedEffort, SpecialGrant
        };

        public static RunDefinition CreateRun(ScenarioTerms scenario)
        {
            if (ScenarioCatalog.TryGet(scenario?.Id, out var catalogEntry) && ReferenceEquals(catalogEntry.Terms, scenario))
            {
                return catalogEntry.Run;
            }

            return CreateRun(BattleDemoContent.CreateChallenge(scenario), stories: null);
        }

        internal static RunDefinition CreateRun(ChallengeDefinition battle, IEnumerable<StoryDefinition> stories,
            IEnumerable<RunLevelDefinition> levels = null, int contentRevision = 0,
            IEnumerable<FacilityDefinition> commonBonuses = null, IEnumerable<FacilityDefinition> rareBonuses = null,
            bool enableBonuses = false)
        {
            var scenario = battle.Scenario;
            var balanced = battle.StartingDeck;
            var teamwork = balanced.ToArray();
            teamwork[2] = JointWork;
            teamwork[4] = Supplies;
            teamwork[7] = JointWork;

            var starters = new[]
            {
                new StarterSet("稳步推进", balanced),
                new StarterSet("联合攻坚", teamwork)
            };

            return CreateRun(
                scenario,
                starters,
                Rewards,
                commonBonuses ?? new[]
                {
                    Bonus("foundation", $"基础{scenario.FacilityName}", FacilityEffect.OpeningBenefit, 5),
                    Bonus("support_center", $"支援{scenario.FacilityName}", FacilityEffect.OpeningDraw, 1),
                    Bonus("cooperation_center", $"协作{scenario.FacilityName}", FacilityEffect.VictoryRecovery, 4)
                },
                rareBonuses ?? new[]
                {
                    Bonus("advanced_center", $"先进{scenario.FacilityName}", FacilityEffect.QueueCapacity, 1),
                    Bonus("flagship", $"旗舰{scenario.FacilityName}", FacilityEffect.TurnBenefit, 4),
                    Bonus("integrated_center", $"综合{scenario.FacilityName}", FacilityEffect.LossProtection, 10)
                }, stories, levels, contentRevision);

            FacilityDefinition Bonus(string id, string name, FacilityEffect effect, int amount) =>
                enableBonuses ? new FacilityDefinition(id, name, effect, amount) : new FacilityDefinition(id, name);
        }

        internal static RunDefinition CreateRun(ScenarioTerms scenario, IEnumerable<StarterSet> starters,
            IReadOnlyList<CardDefinition> cards, IEnumerable<FacilityDefinition> commonBonuses,
            IEnumerable<FacilityDefinition> rareBonuses, IEnumerable<StoryDefinition> stories,
            IEnumerable<RunLevelDefinition> levels, int contentRevision)
        {
            return new RunDefinition(scenario, starters,
                cards.Where(card => card.Rarity == CardRarity.Common),
                cards.Where(card => card.Rarity == CardRarity.Rare),
                commonBonuses, rareBonuses, stories: stories, levels: levels, contentRevision: contentRevision);
        }

        internal static RunDefinition WithProgression(RunDefinition previous,
            IEnumerable<CardDefinition> innateCards = null, IEnumerable<RunLevelDefinition> levels = null,
            IReadOnlyList<StoryChoice> openingChoices = null)
        {
            var upgrades = (innateCards ?? new[] { DetailPlan }).ToDictionary(card => card,
                card => new CardDefinition(card.Id, card.Name, card.Effects, card.Keywords | CardKeyword.Innate,
                    card.ArtworkAddress, card.DescriptionAddress, card.Rarity));

            CardDefinition CurrentCard(CardDefinition card) => upgrades.TryGetValue(card, out var upgraded) ? upgraded : card;

            return new RunDefinition(previous.Scenario,
                previous.StarterSets.Select((set, index) =>
                    new StarterSet(set.Name, set.Cards.Select(CurrentCard), openingChoices?[index] ?? set.OpeningChoice)),
                previous.CommonCards.Select(CurrentCard), previous.RareCards.Select(CurrentCard),
                previous.CommonFacilities, previous.RareFacilities,
                battleTurnLimit: 4, battleBenefitTarget: 82, bossTurnLimit: 6, bossBenefitTarget: 184,
                cardsPerTurn: previous.CardsPerTurn, initialFunds: previous.InitialFunds,
                battleFailureCost: previous.BattleFailureCost, initialInsight: previous.InitialInsight,
                stories: previous.Stories, levels: levels ?? (previous.Levels.Count == 0 ? null : previous.Levels),
                contentRevision: previous.ContentRevision + 1, totalBenefitTarget: 1500,
                scaleChallengeTargets: true, cardRewardChoices: 3);
        }

        internal static RunDefinition WithVariedChallenges(RunDefinition previous, bool groupRewardOptions = false) =>
            new RunDefinition(previous.Scenario, previous.StarterSets, previous.CommonCards, previous.RareCards,
                previous.CommonFacilities, previous.RareFacilities,
                battleTurnLimit: previous.BattleTurnLimit, battleBenefitTarget: previous.BattleBenefitTarget,
                bossTurnLimit: previous.BossTurnLimit, bossBenefitTarget: previous.BossBenefitTarget,
                cardsPerTurn: previous.CardsPerTurn, initialFunds: previous.InitialFunds,
                battleFailureCost: previous.BattleFailureCost, initialInsight: previous.InitialInsight,
                stories: previous.Stories, levels: previous.Levels.Count == 0 ? null : previous.Levels,
                contentRevision: previous.ContentRevision + 1, totalBenefitTarget: previous.TotalBenefitTarget,
                scaleChallengeTargets: true, cardRewardChoices: 3, varyBattleTurns: true,
                groupRewardOptions: groupRewardOptions,
                upgradeRepeatedBonuses: groupRewardOptions && previous.Scenario.Id == "ecology");

        internal static RunDefinition WithEncounterPressure(RunDefinition previous,
            IEnumerable<RunLevelDefinition> levels = null, Func<CardDefinition, CardDefinition> adjustCard = null,
            Func<FacilityDefinition, FacilityDefinition> adjustBonus = null)
        {
            bool ecology = previous.Scenario.Id == "ecology";
            adjustCard ??= card => card;
            adjustBonus ??= bonus => bonus;
            return new RunDefinition(previous.Scenario,
                previous.StarterSets.Select(set =>
                    new StarterSet(set.Name, set.Cards.Select(adjustCard), set.OpeningChoice)),
                previous.CommonCards.Select(adjustCard), previous.RareCards.Select(adjustCard),
                previous.CommonFacilities.Select(adjustBonus), previous.RareFacilities.Select(adjustBonus),
                battleTurnLimit: previous.BattleTurnLimit, battleBenefitTarget: ecology ? 88 : 82,
                bossTurnLimit: previous.BossTurnLimit, bossBenefitTarget: ecology ? 196 : 184,
                cardsPerTurn: previous.CardsPerTurn, initialFunds: ecology ? 100 : 130,
                battleFailureCost: 14, initialInsight: previous.InitialInsight, stories: previous.Stories,
                levels: levels ?? (previous.Levels.Count == 0 ? null : previous.Levels),
                contentRevision: previous.ContentRevision + 1, totalBenefitTarget: previous.TotalBenefitTarget,
                scaleChallengeTargets: true, cardRewardChoices: 3, varyBattleTurns: true, groupRewardOptions: true,
                upgradeRepeatedBonuses: ecology, chargeHealthEachTurn: true);
        }

        internal static RunDefinition WithLeanStarters(RunDefinition previous, string basicCardName,
            RunReward rareRemoval, IReadOnlyList<CardDefinition> signatureCards = null,
            IEnumerable<StoryDefinition> stories = null, IEnumerable<RunLevelDefinition> levels = null,
            string basicCardArtworkAddress = null)
        {
            bool ecology = previous.Scenario.Id == "ecology";
            var basic = new CardDefinition(previous.Scenario.Id + "_starter_notes", basicCardName,
                new[] { new CardEffect(CardEffectKind.GainBenefit, 4) }, artworkAddress: basicCardArtworkAddress);
            signatureCards ??= new[] { previous.CommonCards.Single(card => card.Id == DetailPlan.Id), Supplies };
            var starters = previous.StarterSets.Select((set, index) => new StarterSet(set.Name,
                Enumerable.Repeat(basic, 5).Append(signatureCards[index]), set.OpeningChoice));

            return new RunDefinition(previous.Scenario, starters, previous.CommonCards, previous.RareCards,
                previous.CommonFacilities, previous.RareFacilities,
                battleTurnLimit: previous.BattleTurnLimit, battleBenefitTarget: previous.BattleBenefitTarget,
                bossTurnLimit: previous.BossTurnLimit, bossBenefitTarget: previous.BossBenefitTarget,
                cardsPerTurn: previous.CardsPerTurn, initialFunds: previous.InitialFunds,
                battleFailureCost: previous.BattleFailureCost, initialInsight: previous.InitialInsight,
                stories: stories ?? previous.Stories, levels: levels ?? (previous.Levels.Count == 0 ? null : previous.Levels),
                contentRevision: previous.ContentRevision + 1, totalBenefitTarget: previous.TotalBenefitTarget,
                scaleChallengeTargets: true, cardRewardChoices: 3, varyBattleTurns: true, groupRewardOptions: true,
                upgradeRepeatedBonuses: ecology, chargeHealthEachTurn: true,
                openingTargetReduction: ecology ? 32 : 26, rareCardRemoval: rareRemoval);
        }

        internal static StoryDefinition WithFirstChoiceBurden(StoryDefinition story, string cardId, string cardName,
            string description, string outcome, string artworkAddress = null)
        {
            var choices = story.Choices.ToArray();
            var first = choices[0];
            var burden = new CardDefinition(cardId, cardName, Array.Empty<CardEffect>(), CardKeyword.Curse,
                artworkAddress: artworkAddress);
            choices[0] = new StoryChoice(first.Name, description, first.FundsDelta,
                burden, first.InsightGain, first.Facility, outcome);
            return new StoryDefinition(story.Name, story.Description, choices, story.RandomCardChoiceIndex);
        }
    }
}
