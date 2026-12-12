using System;
using System.Collections.Generic;
using System.Linq;
using Game.Contracts;
using Game.Core;

namespace Game.Content
{
    internal static class FollowupPlaytestFeedback
    {
        internal static ScenarioDefinition Apply(ScenarioDefinition previous)
        {
            // Ordinary goals are per turn. Each range uses the same floor boundaries across scenarios.
            var (early, middle, late, boss) = previous.Id switch
            {
                "technology" => ((24, 30), (31, 42), (43, 49), 365),
                "ecology" => ((24, 34), (35, 45), (42, 52), 435),
                "culture" => ((26, 32), (36, 46), (47, 55), 410),
                "economy" => ((28, 36), (39, 52), (53, 62), 440),
                _ => throw new ArgumentOutOfRangeException(nameof(previous))
            };

            long? OrdinaryTarget(int floor, int turns)
            {
                int perTurn = RunMap.StageForFloor(floor) switch
                {
                    RouteStage.Early => Interpolate(early, floor - 2, 8),
                    RouteStage.Middle => Interpolate(middle, floor - 11, 9),
                    _ => Interpolate(late, floor - 21, 8)
                };
                return perTurn * turns;
            }

            var rooms = previous.Run.Route.Rooms.Select(entry => (FollowupStoryText.Apply(previous.Id, entry.Room), entry.Stages))
                .Concat(AdditionalRewards(previous.Id));
            Func<CardDefinition, CardDefinition> reviseCard = previous.Id == "ecology" ? EcologyCards.FollowupBalance() : null;
            var run = previous.Run.WithPlaytestBalance(rooms, OrdinaryTarget, boss, ReviseFacility,
                rewardRoomRecovery: 3, reviseCard: reviseCard);
            return WithHistory(previous, run);
        }

        internal static ScenarioDefinition ApplyHealthTuning(ScenarioDefinition previous)
        {
            var run = previous.Run.WithHealthAndRewardTuning(amount => Math.Clamp(amount + 3, 5, 15),
                rewardRoomRecovery: 8, battleRareCardChancePercent: 8);
            return WithHistory(previous, run);
        }

        internal static ScenarioDefinition WithHistory(ScenarioDefinition previous, RunDefinition run)
        {
            var history = Enumerable.Range(0, previous.Run.ContentRevision + 1).Select(previous.FindRun)
                .Where(version => version != null).ToArray();
            return new ScenarioDefinition(run, previous.StandaloneBattle, history);
        }

        private static int Interpolate((int First, int Last) range, int offset, int interval) =>
            range.First + ((range.Last - range.First) * offset + interval / 2) / interval;

        private static FacilityDefinition ReviseFacility(FacilityDefinition plan)
        {
            int amount = plan.Id switch
            {
                "economy_payroll_review" => 5,
                "economy_stock_register" => 4,
                _ => plan.Amount
            };
            return amount == plan.Amount ? plan : new FacilityDefinition(plan.Id, plan.Name,
                plan.Effect, amount, plan.Drawback, plan.DrawbackAmount, plan.RewardTopic);
        }

        private static IEnumerable<(RunLevelDefinition Room, RouteStage Stages)> AdditionalRewards(string scenarioId)
        {
            if (scenarioId == "culture")
            {
                yield return Reward("工坊往来", "竹料", "竹料场的试折架",
                    "竹料商把新进的竹子截成短条，按含水量绑成三束。你们约好各带一段回工坊试折，断口照片贴回同一张验收单，总比下批货到了再争好坏有用。",
                    new[] { "culture_knife", "culture_batch" },
                    ("带回试折样条", "各取一根偏湿和偏干的样条，回工坊用同一把刀起篾。", "师傅把样条的批号刻在端头。晾过一夜，仍能认出哪一根出自哪一批。"),
                    ("约定退换界线", "请料商在验收单上写明什么样的断口可以退料。", "料商留下两截退料的样子，以后拉货来的伙计也能照着认。"),
                    ("抄下晾料日程", "把场里翻料和出库的日期抄给负责领料的人。", "两家工坊改约同一天领料，能一起凑车，也能在装车前多晾半天。"));
                yield return Reward("工坊往来", "档案", "文化站的回访信",
                    "文化站收到三封看过竹器的来信。有位老师想带学生来，一位买家提醒提梁有毛刺，还有位老人认出了旧箩筐的织法。值班员把联系方式抄到信封背面，留给你逐一回访。",
                    new[] { "culture_photo", "culture_ledger" },
                    ("请老师来看一堂课", "先约老师来工坊摸一遍工具，再定适合学生的环节。", "老师挑了不动刀的编底练习，两边留好了能看清手势的座位。"),
                    ("把提梁带回修整", "问清哪一侧最容易扎手，把磨过的提梁还给买家试提。", "买家用它提了一趟菜。师傅据此在工序卡上补了一道反手检查。"),
                    ("登门问箩筐织法", "带着箩筐的照片去问老人，请他指出从哪一条篾起头。", "老人借来旧箩筐给你看实物，值班员补记了编法的本地叫法。"));
                yield return Reward("工坊往来", "交付", "集市散场的点货单",
                    "摊主把当天卖掉和退回的竹器各摆一边。退回的不是同一种款式，底沿倒都在同一个位置磨白了。你们把三只篮子留在摊后，试过新垫片再带走。",
                    new[] { "culture_sample", "culture_sign" },
                    ("记录磨损位置", "把磨白的位置描在样纸上，请编篮的师傅带回一份。", "返修只抬高磨损的一侧，装东西时篮底仍然放得稳。"),
                    ("试一趟新垫片", "让摊主用换了垫片的篮子照旧收摊。", "第二天清早摊主送回篮子，垫片有一点位移，师傅找到了需要加固的位置。"),
                    ("核对退货单", "把三个篮子的款号与摊主的退货记录对上。", "退货表多了一栏磨损位置。再收到同类篮子，就能沿着记录查到具体批次。"));
            }
            else if (scenarioId == "economy")
            {
                yield return Reward("厂内往来", "质检", "量具柜的校验签",
                    "检验员当着两班工人的面，用同一块标准件复测了三把旧卡尺。读数偏大的那把先贴黄签停用，新对照表放进量具柜，接班的人开柜就看得见。",
                    new[] { "economy_gauge", "economy_trial" },
                    ("带走读数对照表", "抄下三把尺的编号和复测结果，交给负责留样的班长。", "下一批首件能对出是哪把尺量的，留样记录也有了对应的编号。"),
                    ("查上次用尺记录", "从黄签卡尺的借用单上找出还在厂里的批次。", "库管把两箱待发件留下，等夜班取合格的尺重测。"),
                    ("定下接班检查", "请每班第一个领尺的人先用标准件摸一次零位。", "量具柜旁添了首领人员的签字格，有偏差当天就有人报。"));
                yield return Reward("厂内往来", "周转", "库房的余料托盘",
                    "库管找出几盒订做件剩下的通用螺栓。计划员先拿空箱过秤，再把可顶用的数量写上领料单，只给缺口开新采购单。",
                    new[] { "economy_ledger", "economy_shift" },
                    ("核对余料与缺口", "让领料的人试装一份，再在采购单里扣除能用的数量。", "采购单少列了两盒螺栓，库管照试装结果留出合用的料。"),
                    ("把零件按工单分筐", "请接班的工友在领完首批后给余料也挂上工单号。", "夜班知道哪筐螺栓留给次日交货，换活时少开了一箱新料。"),
                    ("补录零散退料", "找上周退料的班组逐项确认剩料从哪道工序下来。", "库管补齐批号，把用途还要再验的料移去了待查架。"));
                yield return Reward("厂内往来", "交接", "修理铺的旧件挂板",
                    "街口修理铺把换下来的三种零件钉在木板上，旁边写着返修日期。同一个孔位坏了两回。师傅把旧件借给你，约定下批到货时当面比对。",
                    new[] { "economy_handover", "economy_restart" },
                    ("把旧件带回比对", "请工友把返修件放上原来的检具，看看坏孔能否查出来。", "有一件摆反也能塞进检具。工友做了定位挡块，另约一班试用。"),
                    ("跟师傅试装一遍", "带上新件到修理铺，看师傅按平时的顺序装回去。", "试装才发现旧扳手够不到这个角。你把实际拧紧的顺序补到装配记录。"),
                    ("对上两回返修的批号", "抄下挂板的日期，让接单员反查当时的出库条。", "两次返修来自相邻批次。接班的人把两批抽样件并排放好，等早班复验。"));
            }
        }

        private static (RunLevelDefinition Room, RouteStage Stages) Reward(string period, string topic, string title,
            string briefing, string[] cards, params (string Name, string Description, string Outcome)[] actions) =>
            (new RunLevelDefinition(MapRoomKind.Reward, topic, period,
                new StoryDefinition(title, briefing, new[] { new StoryChoice("继续", "确认现场材料。", 0) }),
                rewardActionNames: actions.Select(action => action.Name), preferredRewardCards: cards,
                rewardActionDetails: actions.Select(action => (action.Description, action.Outcome))), RouteStage.All);
    }
}
