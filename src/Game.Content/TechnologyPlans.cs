using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using static Game.Core.FacilityEffect;

namespace Game.Content
{
    internal static class TechnologyPlans
    {
        private const string Production = "工业生产";
        private const string Talent = "科研人才";
        private const string SupplyChain = "产业链建设";
        private const string Standards = "国际标准";
        private const string Cooperation = "国际合作";
        private const string Patents = "知识产权";
        private const string Disclosure = "信息公开";
        private const string Transfer = "成果转化";

        internal static IReadOnlyList<FacilityDefinition> Common { get; } = Array.AsReadOnly(new[]
        {
            Plan("equipment_register", "设备调拨台账", OpeningBenefit, 6),
            Plan("open_workshop", "开放试制车间", OpeningDraw, 1),
            Plan("revolving_fund", "试制周转金", VictoryRecovery, 6),

            Plan("training_shift", "夜校轮训表", LaterTurnDraw, 1, OpeningDraw, 1, Talent),
            Plan("joint_bench", "联合试验台排班", QueueCapacity, 1, OpeningDraw, 1, Talent),
            Plan("open_validation", "公开验证协议", TurnBenefit, 3, FirstTurnHealthCost, 1, Disclosure),
            Plan("machine_retrofit", "旧机床改造排期", OpeningBenefit, 9, QueueCapacity, 1, Production),
            Plan("split_delivery", "分批交货清单", OpeningDraw, 1, LaterTurnDraw, 1, Production),
            Plan("continuity_fund", "停线周转预案", LossProtection, 6, FirstTurnHealthCost, 1, Production),
            Plan("substitute_inspection", "替代件联检册", TurnBenefit, 2, OpeningDraw, 1, SupplyChain),
            Plan("dual_sourcing", "关键件双源台账", LossProtection, 8, OpeningDraw, 1, SupplyChain),
            Plan("standards_rotation", "标准草案轮审表", LaterTurnDraw, 1, QueueCapacity, 1, Standards),
            Plan("interop_workshop", "互通试验议程", OpeningDraw, 1, QueueCapacity, 1, Standards),
            Plan("shared_calibration", "跨境计量互认备忘录", QueueCapacity, 1, LaterTurnDraw, 1, Cooperation),
            Plan("prior_art_archive", "专利证据归档规程", OpeningBenefit, 8, LaterTurnDraw, 1, Patents),
            Plan("factory_trial", "联合试车验收单", VictoryRecovery, 5, OpeningDraw, 1, Transfer),
            Plan("maintenance_roster", "设备检修轮值簿", TurnBenefit, 2, FirstTurnHealthCost, 1)
        });

        internal static IReadOnlyList<FacilityDefinition> Rare { get; } = Array.AsReadOnly(new[]
        {
            Plan("parallel_bench", "并联试验台", QueueCapacity, 1),
            Plan("shared_lab", "开放联合实验室", LaterTurnDraw, 1),
            Plan("backup_parts", "关键零件储备", LossProtection, 9),

            Plan("pilot_alliance", "产学研中试联盟", QueueCapacity, 2, OpeningDraw, 1, Transfer),
            Plan("replication_network", "跨所复现实验网", LaterTurnDraw, 2, QueueCapacity, 1),
            Plan("scaleup_protocol", "跨厂量产导入规程", TurnBenefit, 4, OpeningDraw, 1, Transfer),
            Plan("equipment_credit", "中试设备联保基金", VictoryRecovery, 9, FirstTurnHealthCost, 1, Transfer),
            Plan("reserve_agreement", "关键工序互保协议", LossProtection, 11, OpeningDraw, 1),
            Plan("reference_lab", "计量基准联合实验室", OpeningBenefit, 14, LaterTurnDraw, 1)
        });

        internal static FacilityDefinition Find(string id) => Common.Concat(Rare)
            .FirstOrDefault(plan => plan.Id == id) ?? throw new KeyNotFoundException($"Unknown technology plan: {id}");

        private static FacilityDefinition Plan(string id, string name, FacilityEffect benefit, int amount,
            FacilityEffect drawback = None, int cost = 0, string topic = null) =>
            new FacilityDefinition("technology_" + id, name, benefit, amount, drawback, cost, rewardTopic: topic);
    }
}
