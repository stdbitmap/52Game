using System;

namespace Game.Contracts
{
    /// <summary>一局与战斗快照共用的剧本 ID、术语和展示文字。</summary>
    public sealed class ScenarioTerms
    {
        public ScenarioTerms(string id, string name, string benefitName, string facilityName, ScenarioText text = null,
            string healthName = "资金", string bonusName = null)
        {
            Id = RequireText(id, nameof(id));
            Name = RequireText(name, nameof(name));
            BenefitName = RequireText(benefitName, nameof(benefitName));
            FacilityName = RequireText(facilityName, nameof(facilityName));
            HealthName = RequireText(healthName, nameof(healthName));
            BonusName = RequireText(bonusName ?? facilityName, nameof(bonusName));
            Text = text ?? ScenarioText.Default;
        }

        /// <summary>用于选择和查找剧本的稳定 ID。</summary>
        public string Id { get; }

        /// <summary>用于剧本选择界面和挑战标题的名称。</summary>
        public string Name { get; }

        /// <summary>收益计数的显示名，例如科技点。</summary>
        public string BenefitName { get; }

        /// <summary>设施类内容在当前剧本中的叫法，例如保护区或子公司。</summary>
        public string FacilityName { get; }
        /// <summary>局内生命资源的称呼，例如资金或民意。</summary>
        public string HealthName { get; }
        /// <summary>加成资源在当前剧本中的类别名称。</summary>
        public string BonusName { get; }
        public ScenarioText Text { get; }

        private static string RequireText(string value, string parameterName)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("A scenario term is required.", parameterName);
            }

            return value;
        }
    }

    /// <summary>主菜单、路线、关卡和结果页共享的剧本文字。</summary>
    public sealed class ScenarioText
    {
        internal static ScenarioText Default { get; } = new ScenarioText(string.Empty);

        public ScenarioText(string briefing, string routeTitle = "挑战路线", string battleTitle = "挑战关卡",
            string bossTitle = "首领关卡", string victoryTitle = "路线通关", string defeatTitle = "资金已用尽",
            string defeatDescription = null, string victoryDescription = null, string partialVictoryDescription = null)
        {
            Briefing = briefing ?? string.Empty;
            RouteTitle = routeTitle;
            BattleTitle = battleTitle;
            BossTitle = bossTitle;
            VictoryTitle = victoryTitle;
            DefeatTitle = defeatTitle;
            DefeatDescription = defeatDescription;
            VictoryDescription = victoryDescription;
            PartialVictoryDescription = partialVictoryDescription;
        }

        public string Briefing { get; }
        public string RouteTitle { get; }
        public string BattleTitle { get; }
        public string BossTitle { get; }
        public string VictoryTitle { get; }
        public string DefeatTitle { get; }
        public string DefeatDescription { get; }
        public string VictoryDescription { get; }
        public string PartialVictoryDescription { get; }
    }
}
