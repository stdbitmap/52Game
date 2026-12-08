using System;
using System.Collections.Generic;
using System.Linq;
using Game.Contracts;
using Game.Core;
using static Game.Contracts.CardEffectCondition;
using static Game.Contracts.CardEffectZone;

namespace Game.Content
{
    internal static class TechnologyCards
    {
        private static readonly CardDefinition ShiftLog = Normal("shift_log", "工序记录", Gain(4));

        internal static readonly CardDefinition ContractLedger = Normal("contract_ledger", "订单账册",
            Gain(8), new CardEffect(CardEffectKind.GainBenefitPerLaterCard, 2));
        private static readonly CardDefinition FoundationNotes = Normal("foundation_notes", "基础学科笔记",
            Gain(7), Draw(1), new CardEffect(CardEffectKind.GainBenefitPerDrawnCard, 2));
        private static readonly CardDefinition ParallelTasks = Normal("parallel_tasks", "并行试制",
            Gain(10), CardEffect.NextTurn(Draw(1)));

        internal static readonly CardDefinition TrialComponent = Normal("trial_component", "自制替代件",
            Gain(8), new CardEffect(CardEffectKind.GainBenefitPerEarlierCard, 2));
        internal static readonly CardDefinition PrototypeLine = Normal("prototype_line", "共用试制线",
            Gain(7), CardEffect.PushToQueue(DrawPile, TrialComponent), Gain(4, PreviousEffectPushedCard));
        internal static readonly CardDefinition StandardsDraft = Normal("standards_draft", "通信标准草案",
            Gain(7), new CardEffect(CardEffectKind.GainBenefitPerEarlierCard, 2), Gain(4, LastCard));

        internal static readonly CardDefinition WorkshopBlueprint = Normal("workshop_blueprint", "机床测绘图",
            Gain(7), CardEffect.MoveCards(DrawPile, DrawPileTop, 1, FoundationNotes), Draw(1, PreviousEffectMovedCards));
        internal static readonly CardDefinition PeerReview = Normal("peer_review", "交叉复核",
            Gain(8), new CardEffect(CardEffectKind.GainBenefitPerDrawnCard, 3));

        internal static readonly CardDefinition PilotTransfer = Special("pilot_transfer", "中试转化规程",
            Gain(14), CardEffect.NextTurn(CardEffect.ChangeQueueCapacity(1)), CardEffect.NextTurn(Draw(2)));
        internal static readonly CardDefinition OpenTestRecords = Special("open_test_records", "公开测试记录",
            Gain(12), Draw(2), new CardEffect(CardEffectKind.GainBenefitPerDrawnCard, 3));

        internal static IReadOnlyList<CardDefinition> CommonV9 { get; } = Array.AsReadOnly(new[]
        {
            ContractLedger, FoundationNotes, ParallelTasks, TrialComponent, PrototypeLine, StandardsDraft,
            WorkshopBlueprint, PeerReview,
            Normal("shared_test_rig", "共用测试台", Gain(8), CardEffect.NextTurn(CardEffect.ChangeQueueCapacity(1))),
            Normal("replication_run", "独立复现实验", Gain(8), Draw(1), Gain(3, PreviousEffectDrewCards)),
            Normal("batch_schedule", "批量交付排程", Gain(8), Gain(6, FullQueue)),
            Normal("revised_order", "修订采购清单", Gain(10), Draw(1, FirstCard))
        });

        internal static IReadOnlyList<CardDefinition> RareV9 { get; } = Array.AsReadOnly(new[]
        {
            PilotTransfer, OpenTestRecords,
            Special("independent_supply", "自主供应链", Gain(14), CardEffect.PushToQueue(DrawPile, TrialComponent),
                Gain(8, PreviousEffectPushedCard)),
            Special("production_acceptance", "量产验收", Gain(16), Gain(8, FullQueue)),
            Special("joint_test_network", "联合试验网", Gain(13), Draw(1), CardEffect.NextTurn(Draw(2)))
        });

        internal static IReadOnlyList<CardDefinition> Common { get; } = Array.AsReadOnly(CommonV9.Concat(new[]
        {
            Normal("spare_part_index", "备件索引", Gain(8),
                CardEffect.MoveCards(DrawPile, DrawPileTop, 1, TrialComponent), Gain(3, PreviousEffectMovedCards)),
            Normal("bench_calibration", "台架校准", Gain(7), Gain(4, FirstCard), CardEffect.NextTurn(Gain(3), FirstCard)),
            Normal("shift_handover", "试制交班", Gain(8), CardEffect.NextTurn(Draw(1), LastCard),
                CardEffect.NextTurn(Gain(3), LastCard)),
            Normal("sample_trace", "样件追溯", Gain(9),
                CardEffect.MoveCards(DiscardPile, DrawPileTop, 1, TrialComponent),
                CardEffect.NextTurn(Draw(1), PreviousEffectMovedCards)),
            Normal("process_cards", "工艺卡整理", Gain(7),
                CardEffect.MoveCards(DrawPile, DrawPileBottom, 1, ShiftLog), Draw(1, PreviousEffectMovedCards)),
            Normal("apprentice_training", "学徒上机", Gain(8),
                CardEffect.NextTurn(CardEffect.ChangeQueueCapacity(1), FirstCard), CardEffect.NextTurn(Draw(1), FirstCard)),
            Normal("fault_replay", "故障复盘", Gain(8), CardEffect.ChooseDiscardCard(DrawPileTop),
                Gain(4, PreviousEffectMovedCards)),
            Normal("open_seminar", "公开研讨", Gain(8), new CardEffect(CardEffectKind.GainBenefitPerDrawnCard, 2),
                CardEffect.NextTurn(Draw(1), LastCard)),
            Normal("quality_sampling", "良品抽检", Gain(8), Draw(1, LastCard), Gain(3, PreviousEffectDrewCards)),
            Normal("spare_routing", "备件统筹", Gain(6), CardEffect.PushToQueue(DrawPileTop),
                Gain(2, PreviousEffectPushedCard)),
            Normal("component_pairing", "模块配对", Gain(7), CardEffect.MoveCards(DiscardPile, Hand, 1, TrialComponent),
                CardEffect.PushToQueue(Hand, TrialComponent, condition: PreviousEffectMovedCards)),
            Normal("small_batch", "小批试单", Gain(8), Gain(4, FullQueue), CardEffect.NextTurn(Gain(3), FullQueue))
        }).ToArray());

        internal static IReadOnlyList<CardDefinition> Rare { get; } = Array.AsReadOnly(RareV9.Concat(new[]
        {
            Special("precision_tooling", "精密工装", Gain(13), CardEffect.ChangeQueueCapacity(1),
                CardEffect.PushToQueue(DrawPile, TrialComponent), Gain(6, PreviousEffectPushedCard)),
            Special("joint_standards", "联合标准", Gain(12), new CardEffect(CardEffectKind.GainBenefitPerEarlierCard, 3),
                Gain(4, LastCard)),
            Special("civilian_rollout", "民用试点", Gain(13), new CardEffect(CardEffectKind.GainBenefitPerLaterCard, 3),
                CardEffect.NextTurn(Draw(1), FirstCard)),
            Special("independent_test_center", "自主试验中心", Gain(12), Draw(2),
                new CardEffect(CardEffectKind.GainBenefitPerDrawnCard, 2), CardEffect.NextTurn(Gain(5), LastCard)),
            Special("coastal_supply_network", "港口联供网", Gain(14),
                CardEffect.ChooseDiscardCard(DrawPileTop, LastCard), CardEffect.NextTurn(Draw(2), LastCard))
        }).ToArray());

        internal static StarterSet[] CreateStarters(IReadOnlyList<StoryChoice> opening) => new[]
        {
            Starter(opening[0], ContractLedger),
            Starter(opening[1], FoundationNotes),
            Starter(opening[2], ParallelTasks)
        };

        internal static CardDefinition ProcurementBacklog { get; } =
            CreateCard("revised_order", "积压采购单", CardRarity.Common, Array.Empty<CardEffect>(), CardKeyword.Curse);

        internal static CardDefinition WithAdvancedRules(CardDefinition card) => card.Id switch
        {
            "technology_contract_ledger" or "technology_foundation_notes" or "technology_parallel_tasks" =>
                new CardDefinition(card.Id, card.Name, card.Effects, CardKeyword.Innate, card.ArtworkAddress,
                    card.DescriptionAddress, card.Rarity),
            "technology_revised_order" => ProcurementBacklog,
            "technology_small_batch" => CreateCard("small_batch", card.Name, card.Rarity,
                new[] { Gain(11), Gain(4, FullQueue), CardEffect.NextTurn(Gain(3), FullQueue) }, CardKeyword.Exhaust),
            "technology_quality_sampling" => CreateCard("quality_sampling", card.Name, card.Rarity,
                new[] { Gain(16), Draw(1, LastCard), Gain(3, PreviousEffectDrewCards) }, CardKeyword.Emergency),
            "technology_civilian_rollout" => CreateCard("civilian_rollout", card.Name, card.Rarity,
                new[] { Gain(23), Draw(1) }, CardKeyword.Gift),
            _ => card
        };

        private static StarterSet Starter(StoryChoice choice, CardDefinition featured) =>
            new StarterSet(choice.Name, new[] { ShiftLog, ShiftLog, ShiftLog, ShiftLog, ShiftLog, featured }, choice);

        private static CardDefinition Normal(string id, string name, params CardEffect[] effects) =>
            CreateCard(id, name, CardRarity.Common, effects);

        private static CardDefinition Special(string id, string name, params CardEffect[] effects) =>
            CreateCard(id, name, CardRarity.Rare, effects);

        private static CardDefinition CreateCard(string id, string name, CardRarity rarity, CardEffect[] effects,
            CardKeyword keywords = CardKeyword.None)
        {
            string cardId = "technology_" + id;
            return new CardDefinition(cardId, name, effects, keywords, artworkAddress: $"CardArt/Technology/{cardId}", rarity: rarity);
        }

        private static CardEffect Gain(int amount, CardEffectCondition condition = Always) =>
            new CardEffect(CardEffectKind.GainBenefit, amount, condition);

        private static CardEffect Draw(int amount, CardEffectCondition condition = Always) =>
            new CardEffect(CardEffectKind.Draw, amount, condition);
    }
}
