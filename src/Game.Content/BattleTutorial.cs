using Game.Contracts;
using Game.Core;

namespace Game.Content
{
    public static class BattleTutorial
    {
        public const int FirstBattleFloor = 2;
        public const string EarlyFinishLesson = "点「提前完成」能省下后几回合的生命，正式挑战还有机会多拿一份方案奖励。离全局目标还差得远？可以继续打，多攒收益。";
        public const string RoutePlanningLesson = "在正式地图上，顺着连线多看两层，均衡安排挑战、抉择和奖励房。缺收益就找挑战，缺好牌就找奖励房。";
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
                new ScenarioText("试着把两张牌排成一条交接队列。", battleTitle: "第一次交接",
                    defeatTitle: "练习结束"), healthName: "生命"),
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
            "领走练习牌组", "「备齐资料」给你 4 点收益。「联手交接」能给多少，取决于它前面排了几张牌。",
            0, outcome: "两张牌都到手了。点「继续」回到地图，沿连线进入挑战。");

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
                new StoryDefinition("领取起始牌", "行动站要换班了。领下这两张练习牌，试着在一回合内凑够 10 点收益。",
                    new[] { TakeStarter })),
            new RunLevelDefinition(MapRoomKind.Battle, "交接", null,
                Briefing("第一次交接", "把手牌拖进空槽，点「结束回合」。卡牌从左往右结算，回合数旁会显示本回合消耗的生命。" +
                    $"\n\n正式剧本里，生命分别叫「{ScenarioCatalog.EcologyHealth}」「{ScenarioCatalog.TechnologyHealth}」「{ScenarioCatalog.CultureHealth}」和「{ScenarioCatalog.EconomyHealth}」。降到 0 时，本局结束。"),
                "挑一个奖励包。选包后，在清单里领完想要的奖励再点「继续」，没领的就会放弃。"),
            new RunLevelDefinition(MapRoomKind.Event, SupplyTopic, null,
                new StoryDefinition("路边的行动站", "离下一班到站还有一会儿。你可以歇一歇，恢复生命，也可以翻翻交接记录，赚取 Insight。",
                    new[]
                    {
                        new StoryChoice("歇一歇，补充生命", "恢复 5 点生命。生命降到 0 时，本局结束。", 5,
                            outcome: "你趴在桌上眯了一会儿。再睁眼时，下一班的车刚好进站。"),
                        new StoryChoice("复盘，赚取 Insight", "获得 2 点 Insight。每花 1 点，就能预览一个奖励包。", 0,
                            insightGain: 2, outcome: "你在记录里找到了漏记的两笔物料。下次选奖励包时，可以先看看里面有什么。")
                    })),
            new RunLevelDefinition(MapRoomKind.Reward, SupplyTopic, null,
                Briefing("补给与交接方案", "选包免费。想先看里面有什么，点「查看内容」，花 1 点 Insight。试试选含「交接清单」的包，再点方案旁的「获取」。"),
                rewardActionNames: new[] { "领取一张牌", "补充材料", "保存记录", "领取交接方案与卡牌" },
                rewardActionDetails: new[]
                {
                    ("从候选牌中选一张加入牌组。", "点卡牌旁的「选择」，挑一张带去下一场挑战。"),
                    ("查看有哪些材料。", "整理好材料后继续。"),
                    ("查看相关记录。", "整理好记录后继续。"),
                    ("选一张牌，还能拿到方案「交接清单」。", "领卡和拿方案要分两步。点「选择」领卡，点「获取」拿方案。两项都领完再点「继续」。")
                }),
            new RunLevelDefinition(MapRoomKind.Battle, "交接", null,
                Briefing("下一班接手", "这次要拿到 14 点收益。领过「交接清单」的话，开场就有 2 点。记住，「联手交接」前面每有一张牌，就能得 6 点。"),
                "领取想带走的奖励，然后点「继续」完成教程。", benefitTarget: 14)
        };

        public static RunSession CreateRun() => RunSession.CreatePractice(Practice, new RunRandom(52), Rooms);

        private static StoryDefinition Briefing(string name, string description) =>
            new StoryDefinition(name, description, new[] { new StoryChoice("继续", "查看下一步。", 0) });

        public static string Hint(BattleSnapshot snapshot)
        {
            if (snapshot.Phase == BattlePhase.Won)
                return "交接完成！点「继续」去选奖励包。";
            if (snapshot.Phase == BattlePhase.Lost)
                return "回合用完了。普通挑战失败会额外扣 14 点生命。点「继续」返回地图。";
            if (snapshot.CanFinishEarly)
                return "已达标！" + EarlyFinishLesson;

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
                    ? "顺序正确。「备齐资料」得 4 点，「联手交接」得 6 点。点「结束回合」结算。"
                    : "顺序反了。「联手交接」前面没牌就得 0 点。把「备齐资料」拖到它左边。";
            }
            if (prepareSlot >= 0)
            {
                return prepareSlot == snapshot.Queue.Count - 1
                    ? "把「备齐资料」往左移一格，给后面的牌留个空槽。"
                    : "把「联手交接」拖到「备齐资料」右边。前面每有一张牌就得 6 点，空槽不算。";
            }
            if (handoverSlot >= 0)
            {
                return handoverSlot == 0
                    ? "把「联手交接」拖到靠右的空槽，给「备齐资料」留位置。"
                    : "把「备齐资料」拖到「联手交接」左边的空槽。";
            }

            return snapshot.Turn == 1
                ? "把手牌里的「备齐资料」拖到队列靠左的空槽。"
                : "还剩一回合。先放「备齐资料」，再把「联手交接」拖到它右边。";
        }
    }
}
