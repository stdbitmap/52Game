using System;
using System.Collections.Generic;
using System.Linq;
using Game.Contracts;
using Game.Core;
using static Game.Content.NarrativeText;

namespace Game.Content
{
    internal static partial class EconomyNarrativeEdition
    {
        internal const int Revision = 13;
        internal const string Briefing = "2003年，陈启在病床边接过父亲的钥匙，连夜赶回德海五金。账上三万二，欠了十二万料款，厂门口还有人等着领工资。今夜，你要决定先找谁谈。二十年后，又该把钥匙交给谁？";

        internal static ScenarioDefinition Apply(ScenarioDefinition previous)
        {
            if (previous.Id != "economy")
                return previous;

            var rewrites = EarlyRooms().Concat(MiddleRooms()).Concat(LateRooms()).Concat(RecurringRooms())
                .ToDictionary(entry => entry.Name, entry => entry.Rewrite, StringComparer.Ordinal);
            if (rewrites.Count != previous.Run.Route.Rooms.Count)
                throw new InvalidOperationException("The hardware narrative must cover every room on the route.");

            var rooms = previous.Run.Route.Rooms.Select(entry => (Room: rewrites[entry.Room.Name](entry.Room), entry.Stages)).ToArray();
            var opening = rooms.Single(entry => entry.Room.Kind == MapRoomKind.Start).Room.Story;
            var starters = previous.Run.StarterSets.Select((set, index) =>
                new StarterSet(set.Name, set.Cards, opening.Choices[index]));
            var old = previous.Terms;
            var text = old.Text;
            var terms = new ScenarioTerms(old.Id, old.Name, old.BenefitName, old.FacilityName,
                new ScenarioText(Briefing, text.RouteTitle, text.BattleTitle, text.BossTitle, text.VictoryTitle,
                    text.DefeatTitle, text.DefeatDescription, text.VictoryDescription, text.PartialVictoryDescription),
                old.HealthName, old.BonusName);
            var removal = RunReward.RemoveCard("核销失效工单",
                "同班组核对已经撤单、后续不用再开的工单，把仍要履行的订单和旧设备维修册另放。",
                "班长在撤单栏签了字。仓管把旧流转票收入档案夹，还要交货的那一联继续夹在桌上。");
            var run = previous.Run.WithRevisedRouteContent(rooms, starters, StageIntro, terms, removal);
            var oldBattle = previous.StandaloneBattle;
            var battle = new ChallengeDefinition(terms, oldBattle.TurnLimit, oldBattle.BenefitTarget,
                oldBattle.CardsPerTurn, oldBattle.StartingDeck);
            var history = Enumerable.Range(0, previous.Run.ContentRevision + 1).Select(previous.FindRun)
                .Where(version => version != null).ToArray();
            return new ScenarioDefinition(run, battle, history);
        }

        private static string StageIntro(RouteStage stage) => stage switch
        {
            RouteStage.Middle =>
                "二〇〇五年，厂门口卖早饭的摊子往后挪了两回。来拉货的车一多，拐弯就蹭着棚。陈德海戴上眼镜，在新车间的图纸上替司机画了一条宽宽的进车道。\n\n到了二〇〇八年秋，传真机一口气吐出两页撤单通知。星期五要付的料款和工资，一笔也没少。",
            RouteStage.Late =>
                "二〇一〇年以后，老客户还带着磨旧的样件来厂里下单。妹妹小雨的手机上，有人发来一张照片，圈出置物架上空着的两个孔，问能不能只买两颗螺丝。\n\n二〇二三年，沈明远来谈收购。他问陈启，要是哪天厂长不在，下一批货谁能签字放行？",
            _ => null
        };

        private static IEnumerable<(string Name, Func<RunLevelDefinition, RunLevelDefinition> Rewrite)> RecurringRooms()
        {
            yield return Room("量具柜的校验签",
                "开柜的人说两把卡尺只差一点，检验员请他拿同一块标准件量第三把。三次读数落在三张纸上，偏大的那一把昨天还量过待发件。柜钥匙要交给夜班，得先替下一个领尺的人把这几张纸认清。",
                rewards: new[]
                {
                    ("抄出三把卡尺的刻号、标准件读数和试过它们的班次。", "新表夹到首件记录后面，再有人问那批尺寸怎么来的，班长能指出是哪一把尺。"),
                    ("沿黄签卡尺的借用联反查还在库里的货。", "库管把两箱待发件推回秤旁。箱上同时留原读数和复测位置，夜班能从那里接手。"),
                    ("让每班先领尺的人用标准件看一次零位。", "柜边换了张新签，领尺的工人自己填第一次比对值。下一把尺偏了，有人能早一班发现。")
                });
            yield return Room("库房的余料托盘",
                "库管翻出几盒旧订单留下的通用螺栓。计划员称过一只空箱才发现账上算进了纸箱的分量。采购单还没盖章，值得先问这批剩料能顶什么用。夜班也来找螺栓，问仓里哪一盒真能领。",
                rewards: new[]
                {
                    ("试装一件并核对规格，把确认能用的数量从新采购单里扣掉。", "库管按试装件给余料换签。采购先把实际短缺的数发出去，免得新料来时又说不清收了多少。"),
                    ("按正在做的工单分装，给能用的一筐留下第二联。", "夜班对着第二联领走已经拨好的货。没认出的两盒仍放在托盘上，领用单上没把它们算进去。"),
                    ("请退料的班组查清每盒从哪道工序下来。", "使用人把昨天拆下来的那一盒认了出来。库管补上批次，把没证实的料放到待查架另一侧。")
                });
            yield return Room("修理铺的旧件挂板",
                "街口修理铺不把坏件全扔，旧件用铁丝穿起来挂在墙上。阿珍对过返修日，两个坏孔出在不同的单子上。师傅愿意把零件借给你一晚，借之前问能不能也让工人来看看平时怎么装。",
                rewards: new[]
                {
                    ("带返修件回厂，用原来那副检具重试。", "一件倒过来还是能推到底。检验员写下错位的那一格，留给夜班试一块定位挡片。"),
                    ("把新件带到铺内，请师傅照平常的顺序重新装一遍。", "厂里以为先拧靠里那颗就行。阿珍在柜后亲手试，才发现旧扳手搭不上，把顺序和手能伸进去的位置一同记下来。"),
                    ("抄下挂板上的返修日期，请接单员逆查当时的出库联。", "接单员找到相邻的两批，给留样都换了能看清日期的签，返修件归还时也有一张查得到的照片。")
                });
        }
    }
}
