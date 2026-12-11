using System;
using System.Collections.Generic;
using System.Linq;
using Game.Contracts;
using Game.Core;
using static Game.Contracts.CardEffectCondition;
using static Game.Contracts.CardEffectZone;

namespace Game.Content
{
    /// <summary>青溪镇的套牌和卡牌奖励共用这组定义。</summary>
    internal static class EcologyCards
    {
        private static readonly CardDefinition RiverSamples = Common("river_samples", "溪流水样",
            Gain(8), new CardEffect(CardEffectKind.GainBenefitPerLaterCard, 1));
        private static readonly CardDefinition OutletRegistry = Common("outlet_registry", "排口清册",
            Gain(8), Draw(1, FirstCard));
        private static readonly CardDefinition BankSurvey = Common("bank_survey", "河岸调查",
            Gain(7), Draw(1));
        private static readonly CardDefinition VillageCleanup = Common("village_cleanup", "村庄整治",
            Gain(8), Gain(5, FullQueue));
        private static readonly CardDefinition CollectionPoint = Common("collection_point", "垃圾收集点",
            Gain(9), CardEffect.MoveCards(Hand, DrawPileTop, 1));
        internal static readonly CardDefinition TeaSoil = Common("tea_soil", "茶园土样",
            Draw(1), Gain(6), new CardEffect(CardEffectKind.GainBenefitPerDrawnCard, 2));
        private static readonly CardDefinition SlopePlanting = Common("slope_planting", "边坡补植", CardKeyword.Exhaust,
            Gain(15));
        private static readonly CardDefinition WetlandCare = Common("wetland_care", "湿地养护",
            Gain(7), Gain(5, LastCard));
        private static readonly CardDefinition FloodPatrol = Common("flood_patrol", "汛期巡查", CardKeyword.Emergency,
            Gain(17), Gain(4, FirstCard));
        internal static readonly CardDefinition FactoryInspection = Common("factory_inspection", "工厂巡检",
            new CardEffect(CardEffectKind.GainBenefit, 5, repeatCount: 2));
        internal static readonly CardDefinition DustControl = Common("dust_control", "夜间抑尘", CardKeyword.Exhaust,
            Gain(12), Draw(1));
        internal static readonly CardDefinition TeaGrowersCouncil = Common("tea_growers_council", "茶农议事会",
            Gain(5), new CardEffect(CardEffectKind.GainBenefitPerEarlierCard, 2));
        private static readonly CardDefinition Retraining = Common("retraining", "转岗课堂",
            Gain(8), CardEffect.NextTurn(Draw(1)));
        private static readonly CardDefinition StagedRelocation = Common("staged_relocation", "分批入园",
            Gain(5), new CardEffect(CardEffectKind.GainBenefitPerLaterCard, 2));
        internal static readonly CardDefinition MineDrainage = Common("mine_drainage", "矿道排水", CardKeyword.Emergency,
            Gain(16), Gain(5, LastCard));
        private static readonly CardDefinition JointPatrol = Common("joint_patrol", "联合巡护",
            Gain(3), new CardEffect(CardEffectKind.GainBenefitPerEarlierCard, 3));
        internal static readonly CardDefinition PublishReadings = Common("publish_readings", "公开水质记录", CardKeyword.Gift,
            Gain(9), Draw(1));
        private static readonly CardDefinition BorrowedPump = Common("borrowed_pump", "借来的水泵", CardKeyword.Gift,
            Gain(11), CardEffect.MoveCards(DiscardPile, Hand, 1, matchingCard: BankSurvey));
        private static readonly CardDefinition MonitoringRota = Common("monitoring_rota", "轮值监测",
            Gain(7), CardEffect.NextTurn(Gain(5)));
        internal static readonly CardDefinition SiteReview = Common("site_review", "厂址复核",
            Gain(7), Draw(1), Gain(3, PreviousEffectDrewCards));
        private static readonly CardDefinition NativeNursery = Common("native_nursery", "乡土苗圃",
            Gain(7), CardEffect.CreateCards(SlopePlanting, Hand));
        internal static readonly CardDefinition TemporaryBench = Common("temporary_bench", "临时工作台", CardKeyword.Gift,
            Gain(5), CardEffect.ChangeQueueCapacity(1));
        private static readonly CardDefinition RepeatSampling = Common("repeat_sampling", "复验水样",
            Gain(8), CardEffect.MoveCards(DiscardPile, DrawPileTop, 1, matchingCard: RiverSamples));
        private static readonly CardDefinition FloodDispatch = Common("flood_dispatch", "防汛调度",
            Gain(7), CardEffect.PushToQueue(DrawPileTop, matchingCard: BankSurvey));

        internal static IReadOnlyList<CardDefinition> All { get; } = Array.AsReadOnly(new[]
        {
            RiverSamples, OutletRegistry, BankSurvey, VillageCleanup, CollectionPoint, TeaSoil,
            SlopePlanting, WetlandCare, FloodPatrol, FactoryInspection, DustControl, TeaGrowersCouncil,
            Retraining, StagedRelocation, MineDrainage, JointPatrol, PublishReadings, BorrowedPump,
            MonitoringRota, SiteReview, NativeNursery, TemporaryBench, RepeatSampling, FloodDispatch,

            // 稀有牌把水质监测、工厂转型与队列调度扩展成不同的构筑方向。
            Rare("watershed_stewardship", "青溪长效管护", CardKeyword.None,
                Gain(13), new CardEffect(CardEffectKind.GainBenefitPerLaterCard, 3)),
            Rare("buffer_corridor", "生态缓冲走廊", CardKeyword.Gift,
                Gain(10), CardEffect.ChangeQueueCapacity(2)),
            Rare("clean_production", "清洁生产协议", CardKeyword.None,
                Gain(14), Draw(2), new CardEffect(CardEffectKind.GainBenefitPerDrawnCard, 2)),
            Rare("cooperative_seedlings", "茶社育苗计划", CardKeyword.None,
                Gain(13), CardEffect.NextTurn(CardEffect.CreateCards(SlopePlanting, Hand, 2))),
            Rare("quarry_rewilding", "废矿山复绿", CardKeyword.Exhaust,
                Gain(21), Gain(6, FullQueue)),
            Rare("emergency_reserve", "流域应急储备", CardKeyword.Emergency,
                Gain(18), new CardEffect(CardEffectKind.GainBenefitPerEarlierCard, 3)),
            Rare("watershed_station", "流域监测站", CardKeyword.None,
                Gain(12), CardEffect.NextTurn(CardEffect.ChangeQueueCapacity(2)), CardEffect.NextTurn(Draw(2))),
            Rare("qingxi_hearing", "青溪联合听证", CardKeyword.Gift,
                CardEffect.ResolveQueuedCard(), Gain(10))
        });

        internal static IReadOnlyList<StarterSet> StarterSets { get; } = Array.AsReadOnly(new[]
        {
            new StarterSet("沿河巡护", new[]
            {
                RiverSamples, RiverSamples, OutletRegistry, BankSurvey, BankSurvey, TeaSoil,
                SlopePlanting, WetlandCare, FloodPatrol, FloodDispatch, PublishReadings, RepeatSampling
            }),
            new StarterSet("协作转型", new[]
            {
                FactoryInspection, FactoryInspection, VillageCleanup, VillageCleanup, TeaGrowersCouncil, JointPatrol,
                Retraining, StagedRelocation, MineDrainage, DustControl, SiteReview, TemporaryBench
            })
        });

        internal static IReadOnlyList<CardDefinition> InnateOpeners { get; } =
            Array.AsReadOnly(new[] { OutletRegistry, Retraining });

        internal static CardDefinition WithCombos(CardDefinition card)
        {
            // 回收样品、巡检联动、培训育苗都有各自的目标牌。匹配按稳定 ID，旧版本牌库不受影响。
            var effects = card.Id switch
            {
                "eco_river_samples" => new[] { Gain(6), new CardEffect(CardEffectKind.GainBenefitPerLaterCard, 2) },
                "eco_outlet_registry" => new[]
                {
                    Gain(7), CardEffect.MoveCards(DrawPileTop, Hand, 1, matchingCard: RiverSamples, condition: FirstCard)
                },
                "eco_repeat_sampling" => new[]
                {
                    Gain(6), CardEffect.MoveCards(DiscardPile, DrawPileTop, 1, matchingCard: RiverSamples),
                    Draw(1, PreviousEffectMovedCards)
                },
                "eco_flood_dispatch" => new[]
                {
                    Gain(6), CardEffect.PushToQueue(DrawPileTop, matchingCard: BankSurvey),
                    Gain(4, PreviousEffectPushedCard)
                },
                "eco_factory_inspection" => new[]
                {
                    Gain(8), CardEffect.PushToQueue(DrawPileTop, matchingCard: SiteReview),
                    Gain(4, PreviousEffectPushedCard)
                },
                "eco_site_review" => new[]
                {
                    Gain(6), new CardEffect(CardEffectKind.GainBenefitPerEarlierCard, 2), Draw(1)
                },
                "eco_clean_production" => new[]
                {
                    Gain(13), CardEffect.PushToQueue(DrawPileTop, matchingCard: FactoryInspection),
                    Gain(6, PreviousEffectPushedCard)
                },
                "eco_tea_growers_council" => new[]
                {
                    Gain(6), CardEffect.MoveCards(DiscardPile, Hand, 1, matchingCard: TeaSoil),
                    Gain(6, PreviousEffectMovedCards)
                },
                "eco_native_nursery" => new[]
                {
                    Gain(7), CardEffect.NextTurn(CardEffect.CreateCards(SlopePlanting, Hand, 2))
                },
                "eco_retraining" => new[]
                {
                    Gain(6), CardEffect.NextTurn(CardEffect.CreateCards(DustControl, Hand))
                },
                "eco_cooperative_seedlings" => new[]
                {
                    Gain(9), CardEffect.CreateCards(SlopePlanting, Hand),
                    CardEffect.NextTurn(CardEffect.CreateCards(SlopePlanting, Hand, 2))
                },
                _ => null
            };
            string name = card.Id switch
            {
                "eco_village_cleanup" => "村巷整治",
                "eco_temporary_bench" => "村口临时工作台",
                "eco_mine_drainage" => "旧矿道排水记录",
                "eco_native_nursery" => "青溪乡土苗圃",
                _ => card.Name
            };
            return effects == null && name == card.Name ? card
                : new CardDefinition(card.Id, name, effects ?? card.Effects, card.Keywords,
                    card.ArtworkAddress, card.DescriptionAddress, card.Rarity);
        }

        internal static RunDefinition WithPileRules(RunDefinition previous)
        {
            var revised = new Dictionary<CardDefinition, CardDefinition>();
            return previous.WithRevisedCards(ReviseCard);

            CardDefinition ReviseCard(CardDefinition card)
            {
                if (!revised.TryGetValue(card, out var current))
                {
                    var effects = card.Effects.Select(ReviseEffect).ToArray();
                    current = effects.SequenceEqual(card.Effects) ? card : new CardDefinition(card.Id,
                        card.Name, effects, card.Keywords, card.ArtworkAddress, card.DescriptionAddress, card.Rarity);
                    revised.Add(card, current);
                }
                return current;
            }

            CardEffect ReviseEffect(CardEffect effect)
            {
                if (effect.Kind == CardEffectKind.MoveCards && effect.Source == DiscardPile
                    && effect.Destination is Hand or DrawPileTop or DrawPileBottom)
                    return CardEffect.ChooseDiscardCard(effect.Destination, effect.Condition);

                if (effect.Source is DrawPileTop or DrawPileBottom)
                {
                    if (effect.Kind == CardEffectKind.PushToQueue)
                        return CardEffect.PushToQueue(DrawPile, effect.Card, effect.RequiredKeywords, effect.Condition);
                    if (effect.Kind == CardEffectKind.MoveCards && effect.Destination == Hand)
                        return CardEffect.MoveCards(DrawPile, Hand, effect.Amount, effect.Card, effect.RequiredKeywords, effect.Condition);
                }

                if (effect.Kind == CardEffectKind.NextTurn)
                {
                    var operation = ReviseEffect(effect.Operation);
                    if (operation != effect.Operation)
                        return CardEffect.NextTurn(operation, effect.Condition);
                }
                if (effect.Kind == CardEffectKind.CreateCards)
                {
                    var card = ReviseCard(effect.Card);
                    if (card != effect.Card)
                        return CardEffect.CreateCards(card, effect.Destination, effect.Amount, effect.Condition);
                }
                return effect;
            }
        }

        internal static Func<CardDefinition, CardDefinition> FollowupBalance()
        {
            var revised = new Dictionary<CardDefinition, CardDefinition>();
            return ReviseCard;

            CardDefinition ReviseCard(CardDefinition card)
            {
                if (revised.TryGetValue(card, out var current))
                    return current;

                // Raise the direct payout of developed cards while keeping the basic opening card
                // and the bonus for completing a combination at their original values.
                var effects = card.Effects.ToArray();
                int gainIndex = card.Id == "ecology_starter_notes" ? -1 : Array.FindIndex(effects,
                    effect => effect.Kind == CardEffectKind.GainBenefit && effect.Condition == Always);
                if (gainIndex >= 0)
                {
                    var gain = effects[gainIndex];
                    int bonus = card.HasKeyword(CardKeyword.Gift) ? 3
                        : card.HasKeyword(CardKeyword.Exhaust) || card.HasKeyword(CardKeyword.Emergency) ? 4 : 7;
                    if (card.Rarity == CardRarity.Common)
                        bonus = Math.Min(bonus, Math.Max(0, 15 - effects.Sum(UnconditionalBenefit)));
                    if (bonus >= gain.RepeatCount)
                        effects[gainIndex] = new CardEffect(gain.Kind, gain.Amount + bonus / gain.RepeatCount, gain.RepeatCount);
                }
                for (int index = 0; index < effects.Length; index++)
                    effects[index] = ReviseGeneratedCard(effects[index]);

                current = effects.SequenceEqual(card.Effects) ? card : new CardDefinition(card.Id,
                    card.Name, effects, card.Keywords, card.ArtworkAddress, card.DescriptionAddress, card.Rarity);
                revised.Add(card, current);
                return current;
            }

            CardEffect ReviseGeneratedCard(CardEffect effect)
            {
                if (effect.Kind == CardEffectKind.CreateCards)
                {
                    var card = ReviseCard(effect.Card);
                    return card == effect.Card ? effect
                        : CardEffect.CreateCards(card, effect.Destination, effect.Amount, effect.Condition);
                }
                if (effect.Kind == CardEffectKind.NextTurn && effect.Operation.Kind == CardEffectKind.CreateCards)
                {
                    var operation = ReviseGeneratedCard(effect.Operation);
                    return operation == effect.Operation ? effect : CardEffect.NextTurn(operation, effect.Condition);
                }
                return effect;
            }
        }

        private static int UnconditionalBenefit(CardEffect effect) => effect.Condition != Always ? 0
            : effect.Kind == CardEffectKind.GainBenefit ? effect.Amount * effect.RepeatCount
            : effect.Kind == CardEffectKind.NextTurn ? UnconditionalBenefit(effect.Operation) : 0;

        private static CardDefinition Common(string id, string name, params CardEffect[] effects) =>
            Common(id, name, CardKeyword.None, effects);

        private static CardDefinition Common(string id, string name, CardKeyword keywords, params CardEffect[] effects) =>
            new CardDefinition("eco_" + id, name, effects, keywords, artworkAddress: ArtworkAddress("eco_" + id));

        private static CardDefinition Rare(string id, string name, CardKeyword keywords, params CardEffect[] effects) =>
            new CardDefinition("eco_" + id, name, effects, keywords,
                artworkAddress: ArtworkAddress("eco_" + id), rarity: CardRarity.Rare);

        internal static string ArtworkAddress(string cardId) => "CardArt/Ecology/" + cardId;

        private static CardEffect Gain(int amount, CardEffectCondition condition = Always) =>
            new CardEffect(CardEffectKind.GainBenefit, amount, condition);

        private static CardEffect Draw(int amount, CardEffectCondition condition = Always) =>
            new CardEffect(CardEffectKind.Draw, amount, condition);
    }
}
