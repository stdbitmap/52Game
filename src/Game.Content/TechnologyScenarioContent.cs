using System.Collections.Generic;
using System.Linq;
using Game.Contracts;
using Game.Core;

namespace Game.Content
{
    internal static class TechnologyScenarioContent
    {
        internal static ScenarioDefinition Create(ScenarioDefinition previous)
        {
            var terms = new ScenarioTerms("technology", "东陆星辰", "科技点", "设施", new ScenarioText(
                "你负责东陆的工业和科研。港口的工人等着补发工资，实验室的经费只够撑到月底。眼下，接一笔代工订单就能让旧厂复工。可等到海外停供，谁能造出火箭上那枚缺不得的零件？",
                routeTitle: "东陆星辰", battleTitle: "技术攻关", bossTitle: "最后的封锁", defeatTitle: "封锁线合拢",
                defeatDescription: $"{previous.Terms.HealthName}耗尽，最后一条试制线停转。读取区域检查点后，可以重新选择本区域的路线。"),
                healthName: previous.Terms.HealthName, bonusName: "方案");
            var starters = TechnologyCards.CreateStarters(TechnologyRouteContent.Opening.Choices);
            var route = TechnologyRouteContent.Create(OrdinaryTarget);
            var commonPlans = new[]
            {
                new FacilityDefinition("technology_equipment_register", "设备调拨台账", FacilityEffect.OpeningBenefit, 6),
                new FacilityDefinition("technology_open_workshop", "开放试制车间", FacilityEffect.OpeningDraw, 1),
                new FacilityDefinition("technology_revolving_fund", "试制周转金", FacilityEffect.VictoryRecovery, 6)
            };
            var rarePlans = new[]
            {
                new FacilityDefinition("technology_parallel_bench", "并联试验台", FacilityEffect.QueueCapacity, 1),
                new FacilityDefinition("technology_shared_lab", "开放联合实验室", FacilityEffect.LaterTurnDraw, 1),
                new FacilityDefinition("technology_backup_parts", "关键零件储备", FacilityEffect.LossProtection, 9)
            };
            RunDefinition CreateRun(int revision, IEnumerable<CardDefinition> commonCards, IEnumerable<CardDefinition> rareCards,
                RunRouteDefinition runRoute, bool manualPlans = false) =>
                new RunDefinition(terms, starters, commonCards, rareCards,
                    manualPlans ? TechnologyPlans.Common : commonPlans, manualPlans ? TechnologyPlans.Rare : rarePlans,
                    battleTurnLimit: 4, battleBenefitTarget: 88, bossTurnLimit: 6, bossBenefitTarget: 300,
                    initialFunds: 130, battleFailureCost: 14, stories: runRoute.Rooms
                        .Where(entry => entry.Room.Kind == MapRoomKind.Event).Select(entry => entry.Room.Story),
                    contentRevision: revision, totalBenefitTarget: 1800, scaleChallengeTargets: true, cardRewardChoices: 3,
                    varyBattleTurns: true, groupRewardOptions: true, chargeHealthEachTurn: true, upgradeRepeatedBonuses: manualPlans,
                    rareCardRemoval: RunReward.RemoveCard("核销已结试制单", "各组核对进度后，同意从台账撤下一项旧工作。",
                        outcome: "档案员在旧记录上盖下核销章，把空出的位置留给下一轮试制。"),
                    useRewardPackages: true, route: runRoute, manualPlans: manualPlans, partialBenefitTarget: 1400);

            var revision9 = CreateRun(9, TechnologyCards.CommonV9, TechnologyCards.RareV9, route);
            var revision10 = CreateRun(10, TechnologyCards.Common, TechnologyCards.Rare, route);
            var advancedCards = TechnologyCards.Common.Concat(TechnologyCards.Rare)
                .ToDictionary(card => card.Id, TechnologyCards.WithAdvancedRules);
            var revision11 = CreateRun(revision10.ContentRevision,
                TechnologyCards.Common.Where(card => card.Id != TechnologyCards.ProcurementBacklog.Id),
                TechnologyCards.Rare, TechnologyRouteExpansion.Extend(route, TargetWithTradeoffs), manualPlans: true)
                .WithRevisedCards(card => advancedCards.TryGetValue(card.Id, out var revised) ? revised : card);
            var revision12 = revision11.WithPhasedRoute(new RunRouteDefinition(revision11.Route.Rooms, BalancedTarget));
            var run = TechnologyNarrative.Revise(revision12);
            var battle = new ChallengeDefinition(terms, 3, 75, 5, run.StarterSets[0].Cards);
            var history = Enumerable.Range(0, previous.Run.ContentRevision + 1).Select(previous.FindRun)
                .Append(revision9).Append(revision10).Append(revision11).Append(revision12).ToArray();
            return new ScenarioDefinition(run, battle, history);
        }

        private static long? OrdinaryTarget(int floor, int turns)
        {
            int perTurn = RunMap.StageForFloor(floor) switch
            {
                RouteStage.Early => 22 + floor - 2,
                RouteStage.Middle => 31 + (floor - 11) * 6 / 5,
                _ => 42 + (floor - 21) * 3 / 2
            };
            return perTurn * turns;
        }

        private static long? TargetWithTradeoffs(int floor, int turns)
        {
            int adjustment = RunMap.StageForFloor(floor) switch
            {
                RouteStage.Middle => 2,
                RouteStage.Late => 4,
                _ => 0
            };
            return OrdinaryTarget(floor, turns) - adjustment * turns;
        }

        private static long? BalancedTarget(int floor, int turns)
        {
            // 开局按六张起始牌的产出增长，中期给领取少量奖例牌的玩家留过渡空间。
            int perTurn = RunMap.StageForFloor(floor) switch
            {
                RouteStage.Early => 21 + (floor - 2) * 5 / 8,
                RouteStage.Middle => 25 + (floor - 11) * 2 / 3,
                _ => 31 + (floor - 21) * 3 / 2
            };
            return perTurn * turns;
        }
    }
}
