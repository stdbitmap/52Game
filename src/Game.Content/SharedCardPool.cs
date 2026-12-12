using System.Collections.Generic;
using System.Linq;
using Game.Contracts;
using Game.Core;
using static Game.Contracts.CardEffectCondition;
using static Game.Contracts.CardEffectKind;
using static Game.Contracts.CardEffectZone;

namespace Game.Content
{
    /// <summary>四个剧本共享效果，名称、基础牌与检索对象取自本剧本。</summary>
    internal static class SharedCardPool
    {
        internal static ScenarioDefinition Apply(ScenarioDefinition previous)
        {
            var run = previous.Run;
            var basicId = run.Scenario.Id switch
            {
                "ecology" => "ecology_starter_notes",
                "technology" => "technology_shift_log",
                _ => run.Scenario.Id + "_basic"
            };
            var basic = run.StarterSets[0].Cards.First(card => card.Id == basicId);
            var added = Additions(run, basic).ToArray();
            var updates = ReviseSearchCards(run, basic);
            var replacements = Replacements(run.Scenario.Id);
            var pool = run.CommonCards.Concat(run.RareCards)
                .Where(card => !replacements.ContainsKey(card.Id))
                .Select(card => updates.TryGetValue(card.Id, out var revisedCard) ? revisedCard : card)
                .Concat(added).ToArray();
            var byId = pool.ToDictionary(card => card.Id);
            string ReplaceId(string id) => replacements.TryGetValue(id, out var replacement) ? replacement : id;
            // 基础牌和事件诅咒不进奖励池。事件、开局和主题包共用同一份替换关系。
            CardDefinition Revise(CardDefinition card) => replacements.ContainsKey(card.Id)
                ? byId[ReplaceId(card.Id)] : updates.TryGetValue(card.Id, out var updated) ? updated : card;
            var revised = run.WithRewardCardPool(pool.Where(card => card.Rarity == CardRarity.Common),
                pool.Where(card => card.Rarity == CardRarity.Rare), Revise, rareChancePerCandidate: 4,
                reviseRoom: room => room.WithRewardCardIds(ReplaceId));
            return FollowupPlaytestFeedback.WithHistory(previous, revised);
        }

        private static Dictionary<string, string> Replacements(string id) => id switch
        {
            "ecology" => new Dictionary<string, string>
            {
                ["eco_village_cleanup"] = "eco_concentrate",
                ["eco_collection_point"] = "eco_unburden",
                ["eco_staged_relocation"] = "eco_bridge",
                ["eco_flood_dispatch"] = "eco_make_room",
                ["eco_quarry_rewilding"] = "eco_overdraft"
            },
            "technology" => new Dictionary<string, string>
            {
                ["technology_batch_schedule"] = "technology_bridge",
                ["technology_spare_routing"] = "technology_make_room",
                ["technology_component_pairing"] = "technology_sample_trace",
                ["technology_independent_supply"] = "technology_precision_tooling",
                ["technology_production_acceptance"] = "technology_assembly_line",
                ["technology_joint_test_network"] = "technology_build_up"
            },
            "culture" => new Dictionary<string, string>
            {
                ["culture_master_basket"] = "culture_all_in",
                ["culture_cooperate"] = "culture_assembly_line"
            },
            "economy" => new Dictionary<string, string>
            {
                ["economy_shift"] = "economy_bridge",
                ["economy_review"] = "economy_revisit",
                ["economy_channels"] = "economy_make_room",
                ["economy_lease"] = "economy_build_up",
                ["economy_signing"] = "economy_assembly_line"
            },
            _ => throw new System.ArgumentException("Unknown scenario", nameof(id))
        };

        private static CardEffect Gain(int amount, CardEffectCondition condition = Always) =>
            new CardEffect(GainBenefit, amount, condition);

        private static CardEffect DrawCards(int amount, CardEffectCondition condition = Always) =>
            new CardEffect(Draw, amount, condition);

        private static Dictionary<string, CardDefinition> ReviseSearchCards(RunDefinition run, CardDefinition basic)
        {
            var cards = run.CommonCards.ToDictionary(card => card.Id);
            var revised = new Dictionary<string, CardDefinition>();
            void Update(string id, params CardEffect[] effects)
            {
                var card = cards[id];
                revised.Add(id, new CardDefinition(id, card.Name, effects, card.Keywords,
                    card.ArtworkAddress, card.DescriptionAddress, card.Rarity));
            }

            // 命中时优先抽取或压入目标，未命中仍执行下一条独立效果。
            void SearchSet(string draw, string drawTarget, string push, string pushTarget,
                string recycle, string followUp, string sort)
            {
                Update(draw, Gain(8), CardEffect.MoveCards(DrawPile, DrawPileTop, 1, cards[drawTarget]), DrawCards(1));
                Update(push, Gain(7), CardEffect.MoveCards(DrawPile, DrawPileTop, 1, cards[pushTarget]),
                    CardEffect.PushToQueue(DrawPileTop));
                Update(recycle, Gain(8), CardEffect.ChooseDiscardCard(DrawPileTop), CardEffect.PushToQueue(DrawPileTop));
                Update(followUp, Gain(9), CardEffect.PushToQueue(DrawPile, cards[pushTarget]),
                    CardEffect.NextTurn(DrawCards(2), PreviousEffectPushedCard));
                Update(sort, Gain(9), CardEffect.MoveCards(DrawPile, DrawPileBottom, 2, basic), DrawCards(1));
            }

            switch (run.Scenario.Id)
            {
                case "ecology":
                    SearchSet("eco_outlet_registry", "eco_river_samples", "eco_factory_inspection", "eco_site_review",
                        "eco_repeat_sampling", "eco_monitoring_rota", "eco_wetland_care");
                    break;
                case "technology":
                    SearchSet("technology_workshop_blueprint", "technology_foundation_notes", "technology_spare_part_index",
                        "technology_trial_component", "technology_sample_trace", "technology_prototype_line", "technology_process_cards");
                    break;
                case "culture":
                    SearchSet("culture_book", "culture_basket", "culture_review", "culture_basket",
                        "culture_steps", "culture_schedule", "culture_batch");
                    break;
                case "economy":
                    SearchSet("economy_check", "economy_sample", "economy_transfer", "economy_sample",
                        "economy_service", "economy_rebook", "economy_cancellations");
                    break;
            }
            return revised;
        }

        private static IEnumerable<CardDefinition> Additions(RunDefinition run, CardDefinition basic)
        {
            var (prefix, folder) = run.Scenario.Id switch
            {
                "ecology" => ("eco", "Ecology"),
                "technology" => ("technology", "Technology"),
                "culture" => ("culture", "Culture"),
                "economy" => ("economy", "Economy"),
                _ => throw new System.ArgumentException("Unknown scenario", nameof(run))
            };

            CardDefinition Card(string key, string ecology, string technology, string culture, string economy,
                CardRarity rarity, CardKeyword keywords, params CardEffect[] effects)
            {
                string id = prefix + "_" + key;
                string name = prefix switch
                {
                    "eco" => ecology, "technology" => technology, "culture" => culture, _ => economy
                };
                return new CardDefinition(id, name, effects, keywords, $"CardArt/{folder}/{id}", rarity: rarity);
            }

            const CardRarity common = CardRarity.Common, rare = CardRarity.Rare;
            const CardKeyword none = CardKeyword.None, exhaust = CardKeyword.Exhaust;

            yield return Card("reuse", "旧册寻线", "旧件利用", "余篾成器", "余料再用", common, none,
                Gain(8), CardEffect.PushToQueue(DrawPile, basic), Gain(6, PreviousEffectPushedCard));
            yield return Card("mentoring", "老带新巡河", "跟班实习", "师傅带徒", "师徒跟班", common, none,
                Gain(9), CardEffect.NextTurn(CardEffect.CreateCards(basic, Hand, 2)));
            yield return Card("phase_out", "清理旧档", "淘汰旧工艺", "剔除旧样", "核销旧单", common, none,
                Gain(10), CardEffect.MoveCards(DrawPile, Removed, 2, basic), DrawCards(1, PreviousEffectMovedCards));
            var pushBasic = CardEffect.PushToQueue(DrawPile, basic);
            var onPush = Gain(4, PreviousEffectPushedCard);
            yield return Card("assembly_line", "分段联查", "并台联试", "分桌合编", "流水作业", rare, none,
                Gain(12), CardEffect.ChangeQueueCapacity(2),
                pushBasic, onPush, pushBasic, onPush);

            yield return Card("flexible", "进退有据", "试制与定型", "起底收口", "接单结款", common, none,
                Gain(8), DrawCards(2, FirstCard), Gain(9, LastCard));
            yield return Card("bridge", "上下游联动", "工序衔接", "承上启下", "两班接力", common, none,
                Gain(5), new CardEffect(GainBenefitPerEarlierCard, 2), new CardEffect(GainBenefitPerLaterCard, 2));
            yield return Card("make_room", "预留巡护人手", "备用工位", "留有余地", "插单生产", common, none,
                Gain(9), CardEffect.PushToQueue(DrawPileTop), Gain(5, PreviousEffectPushedCard));
            yield return Card("all_in", "最后一次听证", "孤注一掷", "独作一器", "押上整单", rare, exhaust,
                Gain(12), Gain(10, FirstCard), Gain(16, LastCard));

            yield return Card("revisit", "旧案重查", "重读底稿", "翻找旧样", "调阅底单", common, none,
                Gain(8), CardEffect.ChooseDiscardCard(Hand), Gain(5, PreviousEffectMovedCards));
            yield return Card("legacy", "乡老口述", "传帮带", "经验传承", "老工长交底", rare, none,
                Gain(12), CardEffect.ChooseDiscardCard(DrawPileTop), CardEffect.ChooseDiscardCard(Hand));
            yield return Card("unburden", "清理积案", "轻装上阵", "补完欠单", "结清积单", common, none,
                Gain(10), CardEffect.MoveCards(DiscardPile, Removed, 1, requiredKeywords: CardKeyword.Curse),
                Gain(8, PreviousEffectMovedCards));

            yield return Card("concentrate", "集中清淤", "集中资源", "专心精编", "并线赶工", common, none,
                Gain(19), CardEffect.ChangeQueueCapacity(-2));
            yield return Card("overdraft", "连夜抢修", "通宵攻关", "连夜赶货", "透支生产", rare, none,
                Gain(29), CardEffect.NextTurn(CardEffect.ChangeQueueCapacity(-2)));
            yield return Card("long_term", "封山育林", "长线投入", "养竹待用", "远期备料", common, none,
                Gain(5), CardEffect.NextTurn(Gain(14)), CardEffect.NextTurn(DrawCards(1)));
            yield return Card("build_up", "蓄水备春耕", "厚积薄发", "开仓放料", "集中投产", rare, exhaust,
                Gain(6), CardEffect.NextTurn(CardEffect.ChangeQueueCapacity(2)),
                CardEffect.NextTurn(DrawCards(3)), CardEffect.NextTurn(Gain(8)));
        }
    }
}
