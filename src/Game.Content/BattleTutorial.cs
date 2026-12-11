using Game.Contracts;
using Game.Core;

namespace Game.Content
{
    public static class BattleTutorial
    {
        public const int FirstBattleFloor = 2;
        public const string EarlyFinishLesson = "提前完成可以省下剩余回合的生命消耗，正式挑战还有机会多一个方案奖励。继续结算能为全局目标多攒收益，按剩余生命和累计进度取舍。";
        public const string RoutePlanningLesson = "路线规划要提前看后续连线，均衡安排挑战、抉择和奖励房，兼顾累计收益、生命和牌组成长。";
        private const string SupplyTopic = "补给";

        private static readonly CardDefinition Prepare = new CardDefinition(
            "tutorial_prepare", "备齐资料",
            new[] { new CardEffect(CardEffectKind.GainBenefit, 4) },
            artworkAddress: "CardArt/Ecology/eco_site_review");

        private static readonly CardDefinition Handover = new CardDefinition(
            "tutorial_handover", "联手交接",
            new[] { new CardEffect(CardEffectKind.GainBenefitPerEarlierCard, 6) },
            artworkAddress: "CardArt/Ecology/eco_joint_patrol");

        public static ChallengeDefinition Challenge { get; } = new ChallengeDefinition(
            new ScenarioTerms("tutorial", "新手教程", "收益", "方案",
                new ScenarioText("试着把两张牌排成一条交接队列。", battleTitle: "第一次交接")),
            2, 10, 2, new[] { Prepare, Handover });

        private static readonly CardDefinition[] RewardCards =
        {
            new CardDefinition("tutorial_supplies", "领用物料",
                new[] { new CardEffect(CardEffectKind.GainBenefit, 6) },
                artworkAddress: "CardArt/Ecology/eco_borrowed_pump"),
            new CardDefinition("tutorial_review", "核对记录",
                new[] { new CardEffect(CardEffectKind.GainBenefit, 8) },
                artworkAddress: "CardArt/Ecology/eco_publish_readings")
        };
        private static readonly FacilityDefinition Checklist = new FacilityDefinition(
            "tutorial_checklist", "交接清单", FacilityEffect.OpeningBenefit, 2, rewardTopic: SupplyTopic);

        private static readonly StoryChoice TakeStarter = new StoryChoice(
            "领走练习牌组", "带上「备齐资料」和「联手交接」。领完后点「继续」，沿地图上的连线走。",
            0, outcome: "两张牌已加入练习牌组。返回地图，下一站是挑战。");

        private static readonly RunDefinition Practice = new RunDefinition(
            Challenge.Scenario, new[] { new StarterSet(TakeStarter.Name, Challenge.StartingDeck, TakeStarter) },
            RewardCards, RewardCards, new[] { Checklist }, new[] { Checklist },
            battleTurnLimit: Challenge.TurnLimit, battleBenefitTarget: Challenge.BenefitTarget,
            cardsPerTurn: Challenge.CardsPerTurn, initialFunds: 40, battleFailureCost: 14, initialInsight: 1,
            cardRewardChoices: 2, groupRewardOptions: true, chargeHealthEachTurn: true,
            useRewardPackages: true, manualPlans: true);

        private static readonly RunLevelDefinition[] Rooms =
        {
            new RunLevelDefinition(MapRoomKind.Start, "准备", null,
                new StoryDefinition("领取起始牌", "你来帮行动站交接一批材料。先选好带进挑战的牌组。",
                    new[] { TakeStarter })),
            new RunLevelDefinition(MapRoomKind.Battle, "交接", null,
                Briefing("第一次交接", "把手牌拖进队列，再按从左到右的顺序结算。每结算一轮会扣除生命，扣多少写在回合旁边。"),
                "挑战达标后可以选一个奖励包。进清单后再选卡，点「继续」可以放弃待领项。"),
            new RunLevelDefinition(MapRoomKind.Event, SupplyTopic, null,
                new StoryDefinition("路边的行动站", "两位联络员都能帮忙。一个能补给生命，另一个能带你复盘并赚取 Insight。",
                    new[]
                    {
                        new StoryChoice("歇一歇，补充生命", "恢复 5 点生命。生命降到 0 时，本局结束。", 5,
                            outcome: "你补充了体力。右上角的生命数已经更新。"),
                        new StoryChoice("复盘，赚取 Insight", "获得 2 点 Insight。奖励包的每次预览需要 1 点。", 0,
                            insightGain: 2, outcome: "你从记录里找到了新的线索。右上角的 Insight 已经增加。")
                    })),
            new RunLevelDefinition(MapRoomKind.Reward, SupplyTopic, null,
                Briefing("补给与交接方案", "先点「查看内容」花 1 点 Insight 预览，再点「选择」打开清单。想试用策略，挑含「交接清单」的包，在清单里点「获取」。"),
                rewardActionNames: new[] { "领取一张牌", "补充材料", "保存记录", "领取交接方案与卡牌" },
                rewardActionDetails: new[]
                {
                    ("在候选卡牌里挑一张。", "选中的牌会加入牌组。"),
                    ("查看有哪些材料。", "整理好材料后继续。"),
                    ("查看相关记录。", "整理好记录后继续。"),
                    ("可选一张牌，并单独领取「交接清单」。", "先看清单。想让方案在下一场生效，要亲手点「获取」。")
                }),
            new RunLevelDefinition(MapRoomKind.Battle, "交接", null,
                Briefing("下一班接手", "用现在的牌组再完成一次交接。领取了「交接清单」，开场就会多 2 点收益。达到目标后，可以提前完成来节省生命。"),
                "领取想带走的奖励，然后点「继续」完成教程。", benefitTarget: 14)
        };

        public static RunSession CreateRun() => RunSession.CreatePractice(Practice, new RunRandom(52), Rooms);

        private static StoryDefinition Briefing(string name, string description) =>
            new StoryDefinition(name, description, new[] { new StoryChoice("继续", "查看下一步。", 0) });

        public static string Hint(BattleSnapshot snapshot)
        {
            if (snapshot.Phase == BattlePhase.Won)
                return "挑战达标。点击「继续」查看本场的奖励。";
            if (snapshot.Phase == BattlePhase.Lost)
                return "回合已用完。普通挑战失败会再扣 14 点生命。点击「继续」返回路线。";
            if (snapshot.CanFinishEarly)
                return "已达到本场目标。" + EarlyFinishLesson;

            int prepareSlot = -1;
            int handoverSlot = -1;
            for (int slot = 0; slot < snapshot.Queue.Count; slot++)
            {
                var card = snapshot.Queue[slot]?.Definition;
                if (card == Prepare)
                    prepareSlot = slot;
                else if (card == Handover)
                    handoverSlot = slot;
            }

            if (prepareSlot >= 0 && handoverSlot >= 0)
            {
                return prepareSlot < handoverSlot
                    ? "顺序正确。点击「结束回合」，观察两张牌从左到右结算。"
                    : "顺序反了。拖动队列里的牌，把「备齐资料」排到「联手交接」左边。";
            }
            if (prepareSlot >= 0)
            {
                return prepareSlot == snapshot.Queue.Count - 1
                    ? "把「备齐资料」往左移一格，给后面的牌留个空槽。"
                    : "把「联手交接」拖到「备齐资料」右边的空槽。";
            }
            if (handoverSlot >= 0)
            {
                return handoverSlot == 0
                    ? "把「联手交接」拖到靠右的空槽，给「备齐资料」留位置。"
                    : "把「备齐资料」拖到「联手交接」左边的空槽。";
            }

            return snapshot.Turn == 1
                ? "把手牌里的「备齐资料」拖到队列靠左的空槽。"
                : "还有一回合。先把「备齐资料」拖到靠左的空槽，再把另一张牌排在它右边。";
        }
    }
}
