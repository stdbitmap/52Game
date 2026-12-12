using System;
using System.Collections.Generic;
using System.Linq;
using Game.Contracts;
using Game.Core;

namespace Game.Content
{
    /// <summary>一个可选剧本，包含单局配置、独立战斗配置和共用文本。</summary>
    public sealed class ScenarioDefinition
    {
        private readonly RunDefinition[] _previousRuns;

        public ScenarioDefinition(RunDefinition run, ChallengeDefinition standaloneBattle, params RunDefinition[] previousRuns)
        {
            Run = run ?? throw new ArgumentNullException(nameof(run));
            StandaloneBattle = standaloneBattle ?? throw new ArgumentNullException(nameof(standaloneBattle));
            if (!ReferenceEquals(Run.Scenario, StandaloneBattle.Scenario))
            {
                throw new ArgumentException("Both configurations must share the scenario terms.", nameof(standaloneBattle));
            }

            _previousRuns = previousRuns.ToArray();
        }

        public string Id => Terms.Id;
        public ScenarioTerms Terms => Run.Scenario;
        public RunDefinition Run { get; }
        public ChallengeDefinition StandaloneBattle { get; }

        public RunDefinition FindRun(int contentRevision) => Run.ContentRevision == contentRevision
            ? Run : _previousRuns.FirstOrDefault(run => run.ContentRevision == contentRevision);
    }

    /// <summary>主菜单、独立战斗和存档读取使用的剧本目录。</summary>
    public static class ScenarioCatalog
    {
        internal const string EcologyHealth = "民意";
        internal const string TechnologyHealth = "研发经费";
        internal const string CultureHealth = "工坊信誉";
        internal const string EconomyHealth = "周转金";

        public static IReadOnlyList<ScenarioDefinition> All { get; } = Array.AsReadOnly(new[]
        {
            TechnologyScenarioContent.Create(Create(new ScenarioTerms("technology", "科技", "科技点", "设施", new ScenarioText(
                    "带领研发团队验证方案，积累科技点，完成最终验收。",
                    routeTitle: "研发路线", battleTitle: "技术验证", bossTitle: "项目验收", victoryTitle: "项目验收通过",
                    defeatTitle: TechnologyHealth + "已耗尽"), healthName: TechnologyHealth),
                "实验室补给", "一批备用器材送到了研发站。",
                "联合试验", "邻近实验室有一项付费测试，也愿意提供实验记录。")),
            EcologyScenarioContent.Create(Create(new ScenarioTerms("ecology", "生态", "生态点", "保护区", new ScenarioText(
                    "沿调查路线恢复栖息地，积累生态点，推进区域修复。",
                    routeTitle: "生态修复路线", battleTitle: "栖息地修复", bossTitle: "修复评估", victoryTitle: "区域修复达标",
                    defeatTitle: EcologyHealth + "已耗尽"), healthName: EcologyHealth, bonusName: "方案"),
                "巡护补给", "巡护站收到了补种和监测用的备用物资。",
                "联合巡护", "附近的巡护队有一项付费任务，并带来了近期的监测记录。")),
            BambooScenario.Create(Create(new ScenarioTerms("culture", "文化", "文化点", "博物馆", new ScenarioText(
                    "整理地方档案和藏品，积累文化点，为联合展览做准备。",
                    routeTitle: "策展路线", battleTitle: "展陈筹备", bossTitle: "联合展览", victoryTitle: "联合展览开幕",
                    defeatTitle: CultureHealth + "已耗尽"), healthName: CultureHealth),
                "展务物资", "馆方送来了一批备用的展陈物资。",
                "馆际合作", "合作馆正在寻找短期协作者，也开放了一批可付费查阅的档案。")),
            HardwareScenario.Create(Create(new ScenarioTerms("economy", "经济", "经济点", "子公司", new ScenarioText(
                    "推进经营项目，积累经济点，并提交本期经营成果。",
                    routeTitle: "经营路线", battleTitle: "经营项目", bossTitle: "经营评审", victoryTitle: "经营评审通过",
                    defeatTitle: EconomyHealth + "已耗尽"), healthName: EconomyHealth),
                "调拨物资", "业务站收到了可供项目使用的一批备用物资。",
                "商业合作", "附近的合作方有一份短期订单，并出售一份市场调查资料。"))
        }.Select(PlaytestFeedback.Apply).Select(FollowupPlaytestFeedback.Apply)
            .Select(FollowupPlaytestFeedback.ApplyHealthTuning).Select(EconomyNarrativeEdition.Apply)
            .Select(RoutePoolExpansion.Apply).Select(SharedCardPool.Apply).ToArray());

        internal static IReadOnlyList<ScenarioTerms> Terms { get; } = Array.AsReadOnly(All.Select(item => item.Terms).ToArray());

        public static bool TryGet(string id, out ScenarioDefinition scenario)
        {
            scenario = All.FirstOrDefault(item => string.Equals(item.Id, id, StringComparison.Ordinal));
            return scenario != null;
        }

        private static ScenarioDefinition Create(ScenarioTerms terms, string supplyTitle, string supplyDescription,
            string cooperationTitle, string cooperationDescription)
        {
            var battle = BattleDemoContent.CreateChallenge(terms);
            var defaults = RunDefinition.DefaultStories;
            var names = terms.Id switch
            {
                "technology" => new[] { "转让备用器材", "留给研发组", "接手联合试验", "调阅实验原始记录", "去下一处试验点" },
                "culture" => new[] { "转让剩余展具", "留作布展备用", "协助合作馆编目", "查阅合作馆档案", "返回布展现场" },
                "economy" => new[] { "出让闲置库存", "调拨给项目组", "接下短期订单", "购买市场调研", "继续执行原计划" },
                _ => new[] { "转让备用物资", "留给巡护队", "参加联合巡护", "调阅近期监测表", "继续沿河巡查" }
            };
            int index = 0;
            StoryChoice Rename(StoryChoice choice) => new StoryChoice(names[index++], choice.Description,
                choice.FundsDelta, choice.Card, choice.InsightGain, choice.Facility, choice.Outcome);
            var stories = new[]
            {
                new StoryDefinition(supplyTitle, supplyDescription, defaults[0].Choices.Select(Rename), defaults[0].RandomCardChoiceIndex),
                new StoryDefinition(cooperationTitle, cooperationDescription, defaults[1].Choices.Select(Rename), defaults[1].RandomCardChoiceIndex)
            };
            var previous = RunDemoContent.CreateRun(battle, stories);
            var previousBonuses = RunDemoContent.CreateRun(battle, stories, contentRevision: 1, enableBonuses: true);
            var previousProgression = RunDemoContent.WithProgression(previousBonuses);
            var previousVaried = RunDemoContent.WithVariedChallenges(previousProgression);
            var previousGrouped = RunDemoContent.WithVariedChallenges(previousVaried, groupRewardOptions: true);
            var previousPressure = RunDemoContent.WithEncounterPressure(previousGrouped);
            if (terms.Id == "ecology")
            {
                return new ScenarioDefinition(previousPressure, battle, previousGrouped, previousVaried, previousProgression,
                    previousBonuses, previous);
            }
            var previousStarters = WithStarterAndStoryRewards(previousPressure);
            var previousPackages = previousStarters.WithRewardPackages();
            return new ScenarioDefinition(previousPackages.WithPhasedRoute(PhasedRouteContent.Standard(previousPackages)),
                battle, previousPackages, previousStarters, previousPressure,
                previousGrouped, previousVaried, previousProgression, previousBonuses, previous);
        }

        private static RunDefinition WithStarterAndStoryRewards(RunDefinition previous)
        {
            var (basic, task, description, outcome, removalTitle, removalDescription) = previous.Scenario.Id switch
            {
                "technology" => ("实验便笺", "未完成的试验复验", "接下赶进度的联合试验，剩余复验由研发组补做。",
                    "合作方按期拨付经费，并把尚未完成的复验交给研发组。它会一直占用后续试验的计划名额。",
                    "向评审组申请撤项", "阶段评审允许撤下一项工作，把无需继续执行的试验从项目计划划去。"),
                "culture" => ("藏品便笺", "待清点的借展件", "先接手急需编目的借展件，剩余清点工作带回馆里。",
                    "合作馆结清编目报酬。剩余借展件还没有完成清点，筹展期间要一直从排期中给它留出位置。",
                    "与馆方审定展品清单", "和馆方一起缩减原定展陈范围，将一项材料从布展清单撤下。"),
                _ => ("项目便笺", "遗留的售后单", "先接下短期订单，把未处理的售后事项一并转入项目组。",
                    "首笔订单款到账，未妥善处理的售后事项也转入项目组。后续排班都得为这份工单留位置。",
                    "在阶段复盘中核销一项工作", "团队同意终止一项旧工作，腾出空间执行接下来的经营计划。")
            };
            var stories = new[]
            {
                previous.Stories[0],
                RunDemoContent.WithFirstChoiceBurden(previous.Stories[1], previous.Scenario.Id + "_pending_work",
                    task, description, outcome)
            };
            return RunDemoContent.WithLeanStarters(previous, basic,
                RunReward.RemoveCard(removalTitle, removalDescription), stories: stories);
        }
    }
}
