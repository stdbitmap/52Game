using System;
using System.Collections.Generic;
using System.Linq;
using Game.Contracts;
using Game.Core;
using static Game.Content.TechnologyCards;
using static Game.Core.MapRoomKind;
using static Game.Core.RouteStage;

namespace Game.Content
{
    internal static class TechnologyRouteExpansion
    {
        internal static RunRouteDefinition Extend(RunRouteDefinition previous, Func<int, int, long?> ordinaryTarget) =>
            new RunRouteDefinition(previous.Rooms.Select(entry => (Refine(entry.Room), entry.Stages))
                .Concat(Rooms()), ordinaryTarget);

        private static IEnumerable<(RunLevelDefinition, RouteStage)> Rooms()
        {
            yield return Choice(Early, "工业生产", "夜班缺一把量具",
                "换班铃响了，公用卡尺还留在另一条线的锁柜里。值班员问是先照旧交货，还是去请负责检验的师傅回来。接班的学徒拿着交接簿等在柜前，他昨天就把这件事写过一遍。",
                new StoryChoice("把能复核的订单先交出去",
                    "把等量具的样件单放，先将标记齐全的货送到验收台。", 5,
                    outcome: "能核对的那车货赶上了装运。有两件还在台上等，接班人把它们的位置和用途写在簿子上一并交下去。"),
                new StoryChoice("请师傅校对公用量具",
                    "等保管员开柜，和两班的人一起核准量具，再约好谁来归还。", -2,
                    card: Card("bench_calibration"),
                    outcome: "师傅查出卡尺归零时偏了一点。学徒从头看了一遍，回头给两班都抄了一张「台架校准」记录。柜门边多了张借还表，下回还有人该教他怎么查旧记录。"));

            yield return Choice(Early, "科研人才", "点名册上的空格",
                "夜校来了几个还穿着车间围裙的学徒。师傅下周有一批急单，只能来上一晚。学徒们商量把进度赶在同一张考卷上，也有人想请师傅留下整套拆装工序，平时在厂里跟着做。",
                new StoryChoice("先保住这堂课",
                    "把最常用的操作集中讲一晚，另外把跟不上的人记下来。", 3,
                    insightGain: 1,
                    outcome: "那晚有人一直抄到工人交班，第二天还有人在门口等补课。师傅留下几道题，请大家把什么时候能上机写在点名册背面。"),
                new StoryChoice("安排学徒跟班上机",
                    "问各班能否留半段试验时间，让新手跟着师傅做一回。", -2,
                    card: Card("apprentice_training"),
                    outcome: "首班给了半块废料，学徒把头一回装反的夹具重新摆正。师傅把「学徒上机」的顺序记在操作单上，让下一班也照着留一回练习。"));

            yield return RewardRoom(Early, "工业生产", "修配铺的备件格",
                "修配铺把装错抽屉的零件摊开，一盒一盒写上用得着它们的机器。老技工从架子底下拉出一只空格，问你是先登记型号，还是先找一台机床把几种替换件试一遍。",
                new[] { "spare_part_index", "trial_component", "workshop_blueprint", "bench_calibration", "spare_routing",
                    "prototype_line", "shared_test_rig", "contract_ledger", "process_cards" },
                ("抄一份备件索引", "请技工把可通用和只配专机的零件分开标。",
                    "技工把试过的型号一一圈出。有两种尺寸只差一点，他另写了半页讲怎么拿游标去量。"),
                ("核对旧图纸与实物", "从最常坏的机件入手，先在桌上把尺寸比一遍。",
                    "有个学徒发现图纸漏标了一处倒角。两个人把对应零件另包好，让值夜班的人也能找来试装。"),
                ("问一轮替换件的去向", "请修过机器的人认领需要复测的零件，留下各自的工位。",
                    "三个工位分别挑了样品。没有人领的那只还留在铺里，技工把拿得准的用途写在盒底。"),
                ("商量应急领料办法", "同管理人约定休班时从哪里查索引、找钥匙。",
                    "修配铺愿意留一份台账在值班室，领走的备件由当班人签名，第二天再和原账对。"));

            yield return RewardRoom(Early, "科研人才", "第一批试件的交班箱",
                "试制员下夜班前把几块尺寸各异的试件放进同一只箱子，有的还带着机油。他很快要赶车，请白班的人先认清哪些试件是同一张图做的。",
                new[] { "shift_handover", "apprentice_training", "process_cards", "workshop_blueprint", "trial_component",
                    "batch_schedule", "peer_review", "replication_run", "small_batch" },
                ("把试件与工序卡对上", "同试制员分出同批试件，核清机床和操作者。",
                    "交班单少写过一道重磨。试制员赶走前补好时间，也注明哪一件夹过两次。"),
                ("留好学徒的第一次记录", "请做过返工的人把容易弄反的地方指给后来人。",
                    "学徒把报废的一件也装进箱，师傅说破边要朝上，下一组拿起来就知道发生过什么。"),
                ("向白班核对复测", "请白班接手仍需测量的试件，约好记录回到哪一页。",
                    "白班把待测的几件按工位排好。上一班抄错的号码一并改回，后面的数据终于能接着记。"),
                ("约定交班后的保管", "给试件找个交接时都能打开的地方，问清破损如何登记。",
                    "交班箱留在检验台下，每批只存到复测做完。两班各留了一张没有填满的交接单。"));

            yield return Choice(Middle, "国际标准", "两份不一样的合格单",
                "同一批样件拿到了两张不同的合格单。对方的工程师已经来信，愿意再跑一轮，只担心各厂还在照自己的办法计时。车间主任等着发货，想知道用哪张章能把货先送出去。",
                new StoryChoice("按目的地的标准先交付",
                    "把有争议的样件分批，先照收货方认可的办法验一遍。", 5,
                    outcome: "货车按期走了。两张单子仍都夹在同一本簿子里，下一笔订单进来时，检验员还要问对方到底看哪一张。"),
                new StoryChoice("把计时方法交给双方复测",
                    "把样件和原始读数寄给对方，请两边按同一流程做一次。", -1,
                    card: StandardsDraft, insightGain: 1,
                    outcome: "两边照同一张表记到最后，才发现有一项从不同的时点开始算。分歧写进了「通信标准草案」，回信上又多了一个能直接问清的人。"));

            yield return Choice(Middle, "产业链建设", "一炉材料先给谁",
                "替代线等着改配方，订单线等着最后一炉合格料。炉边的排程表被擦过几回。师傅能看出两种用法各要多少，没看清的是，再下一炉用的原料什么时候到。",
                new StoryChoice("把这一炉交给手头的订单",
                    "先把现有合同要用的料备齐，请试制组重排到货之后的工序。", 6,
                    outcome: "这一批赶上了交货。试制组在单上留下最晚开炉的时间，下一车原料若晚到，还要再改一次排程。"),
                new StoryChoice("留一炉头样件给试制组",
                    "从浇出来的料里留出头样，给替代线跑一遍关键工序。", -3,
                    card: Card("sample_trace"),
                    outcome: "订单还能凑上，但拣料的人多费了一班。试制组把头样和炉号对了两遍，补出一张「样件追溯」单，准备下回拿来比较。"));

            yield return RewardRoom(Middle, "国际标准", "分歧参数复测台",
                "几路学术联络人各寄来一份测试表。复测台只排得下眼下这批样件，值班员先把最难互相核对的页折了个角，请你挑一份与各组核实。",
                new[] { "standards_draft", "peer_review", "open_seminar", "fault_replay", "replication_run",
                    "bench_calibration", "sample_trace", "shared_test_rig", "quality_sampling" },
                ("认一认各表的测试起点", "请不同团队各自指出从哪一步开始计时。",
                    "三份表终于对出能互相读懂的一列，剩下的几处由记录人另附原始读数。"),
                ("对照两边的传感器记录", "选同一件样品，逐次对照原始数据。",
                    "有两项曾被填向相反的列。值班员把新表签好，保留旧页供后续团队核查。"),
                ("保留一次返工后的复验", "问清第一次为何作废，把第二次操作实际怎么做的抄下来。",
                    "工程师拿回原来的操作条，指出重新上电那一刻。两次测试都归了档，下一组可从这个差别查起。"),
                ("把共用台位排进班表", "问清远道来的联络人手里还有哪些要核对的事。",
                    "大家留给下一批样件的时间终于有了着落。未确定能来的人另外打电话，台上的样件不必等齐才开测。"));

            yield return RewardRoom(Middle, "产业链建设", "互换部件登记处",
                "几家厂把查过的替代件拿来登记。装配班一边卸纸箱一边问，遇到标号相近的部件，应在仓库拣好，还是把样件交给工位上的人试配。",
                new[] { "trial_component", "prototype_line", "spare_part_index", "component_pairing", "spare_routing",
                    "sample_trace", "shift_handover", "contract_ledger", "small_batch" },
                ("查验能共用的一组部件", "把零件和装配图对一遍，给拿不准的单独贴签。",
                    "试配的一组可以先入册。剩下几件留给各厂回去再量，纸箱没急着换成同一种标签。"),
                ("记下替代件的供应地址", "请送货的人把真正出样的工位写上，方便下回回访。",
                    "登记员发现两张名片来自同一生产组。他划出联系人和出样地，提醒采购先问这组还有没有排期。"),
                ("收存配对记录", "找此前已做过试装的人说明各组搭配，先核对用的是哪台机器。",
                    "装配班把机器铭牌也画在登记页上。有一组只在旧机上试过，留给下一班从原编号开始查。"),
                ("商定短缺时的联系顺序", "各厂说定能分出哪些料、多久能把样件送上车。",
                    "有两厂肯先互留电话，排不开的几项仍空着。仓库在表角写了回访日期。"));

            yield return Choice(Late, "信息公开", "样机旁的听证桌",
                "发布厅隔墙能听到试机声，楼下有医生、技工和前来核验的工程师等着。记者手里的参数表同演示员用的不是一版，档案员问是否先开一桌，让大家把资料的来处对清。",
                new StoryChoice("先开一桌核验原始记录",
                    "请测试人员带上原始记录，让同来核验的人一起复测。", -3,
                    facility: TechnologyPlans.Find("technology_open_validation"),
                    outcome: "走到第三项，医生看出自家医院的用法不在原来的条件表里。工程师请他留一个方便再测的时段，把问题和记录一起放入联合核验日程。",
                    commitmentHint: "医生翻到两份记录对不上的那一栏。「公开验证协议」一签，医院就能跟着复测这一项。"),
                new StoryChoice("依照已约好的日程发布",
                    "先把能说明的试验条件讲清，把尚待核实的事留待另一次会面。", 4,
                    insightGain: 1,
                    outcome: "发布会按时开始，几位来访者拿着记录回去。档案员收下一摞对照问题，请测试组先回答能从记录上查明的几项。"));

            yield return Choice(Late, "成果转化", "从样机到售后",
                "试用单位寄回第一张维修单，质量员找不到负责换件的人。样机师傅愿意自己去一趟，厂里担心以后每张维修单都要等他闲下来才有人管。",
                new StoryChoice("由样机组处理这一单",
                    "师傅带着工具去认清故障，这次先让试用单位把设备用回来。", 4,
                    outcome: "设备当天下午恢复使用。师傅把换下的件带回去标了日期，试用单位仍在问，万一下次遇到同一种问题该先找谁。"),
                new StoryChoice("请工艺员与维修班一起拆检",
                    "让维修班参与检查，把常见问题记成工位上就能查的办法。", -2,
                    card: Card("fault_replay"),
                    outcome: "师傅看着维修班重新查了一遍，问他们有几处为什么没照旧操作单做。他们把这次一起做出的「故障复盘」留了下来，下一张单由维修班先回话。"));

            yield return RewardRoom(Late, "成果转化", "售后件的回程车",
                "一辆给医院送设备的货车回程带了几个更换下来的部件。维修员认得磨痕，工艺员认得原本应该贴在哪边的标签。两人都跟车来了，请你听完再决定哪些记录值得带走。",
                new[] { "fault_replay", "component_pairing", "quality_sampling", "sample_trace", "prototype_line",
                    "trial_component", "process_cards", "small_batch", "peer_review" },
                ("把更换件与批次对照", "问清使用地点和换件日期，对照底账记录。",
                    "维修员把不相符的号码单独抄下来，请发货方回查。核准的批次写进试线的检查簿，后面可以接着测。"),
                ("请维修员演示拆检", "让工艺员看他怎么拆装，再确认操作单能否照此修改。",
                    "说明的第三步原来还缺一个手势。工艺员让维修员写成能照着做的提示，回去请当班工人先试。"),
                ("给异常件排一次复测", "从同批里试着找个能对照的部件，先把最容易误判的磨痕说清。",
                    "两件样品分装在盒的两侧，收件人按标签就能认出哪一件真送修过。技术组把试验时段也抄了一份。"),
                ("商定维修登记办法", "约好零件退回来后由谁拆验、由谁向使用方回话。",
                    "维修班负责回单，工艺员核对同批产品。两人在登记簿上各留了应答的时段。"));

            yield return RewardRoom(Late, "信息公开", "复测记录归档日",
                "档案室把先前受质疑的项目摆在窗边，有提交过的整册记录，也有只有口头说明的样件。几位参加复测的工程师都在，一位特意带来了当天忘记交的故障笔记。",
                new[] { "peer_review", "open_seminar", "quality_sampling", "fault_replay", "shift_handover",
                    "standards_draft", "replication_run", "process_cards", "workshop_blueprint" },
                ("核对公开稿的原始读数", "挑两项常被问到的读数，找到当时记下来的那一页。",
                    "有一项用了简称。记录人把当初的写法指给档案员看，公开页补上全称和测量的位置。"),
                ("留一份可以复做的操作单", "请复测人员从取样开始说，写下能照做的细节。",
                    "几组把都能做的步骤另抄一份，容易因设备而异的步骤旁补了各自的做法。"),
                ("比对故障与复验笔记", "查清哪一回中断，哪一回已经测完，给旧页添上日期。",
                    "两回记录终于分开，第一次中断的原因也留了下来。后来的团队可以照原稿对照第二次试验。"),
                ("安排接下来的档案核验", "约好谁答设备的问题，谁替使用方查到对应的试验页。",
                    "档案员把常问的几项登记在索引入口。原始测量的问题可以直接找当事人，其余仍从档案室登记。"));

            yield return (new RunLevelDefinition(Event, "工业生产", "百废初醒／封锁与自主",
                StoryDefinition.WithFixedCard("值班室里留着图",
                    "试制车间的值班室一直给夜班留着水和手电，今天窗台还多了一卷蓝图。绘图员查完旧机床的页码，没等交班就把复本摊开，请下一位进门的人带往试验台。",
                    WorkshopBlueprint,
                    "绘图员等你把测绘图卷好，才把值班桌上的纸本合起来。少了哪处尺寸，试验台可以照图上的联络办法再来问。")), Early | Middle);
        }

        private static RunLevelDefinition Refine(RunLevelDefinition room) => room.Name switch
        {
            "夜校里的图纸" => WithChoice(room, 1, choice => Commit(choice, "technology_training_shift",
                "「夜校轮训表」上得写明哪班带人。以后赶急单，也得给学徒留上机的时间。")),
            "人才回流潮" => WithChoice(room, 0, choice => Commit(choice, "technology_joint_bench",
                "实验室能另开一间，工装却只有一套。两组人往后都得照「联合试验台排班」来。")),
            "成果转化之困" => WithChoice(room, 0, choice => Commit(choice, "technology_pilot_alliance",
                "加入「产学研中试联盟」后，再碰上两件都合格却装不拢的事，车间和实验室得一起查。")),
            "第一次封锁" => WithChoice(room, 1, choice =>
                new StoryChoice(choice.Name, choice.Description, 7, ProcurementBacklog, choice.InsightGain,
                    choice.Facility, choice.Outcome, choice.CommitmentHint, choice.StoryFlag, choice.RemovedStoryFlag)),
            "产业链短板暴露" => WithChoice(room, 1, choice => choice.WithConditionalOutcome("path-dependence",
                "财务把换型号的开支继续记在旧订单下面，仓库还得等同一批货代逐家回话。")),
            "新一代青年的选择" => WithChoice(room, 0, choice => choice.WithConditionalOutcome("talent",
                "前些年留下来的研究员也来帮着面试。临走时，他们跟应聘者约了去实验室看还没人接手的课题。")),
            "最后的封锁" => room.WithConditionalBriefing("technology-outflow",
                "技术组认出清单上有一项工艺曾随转让合同交出去。能按新要求供货的厂先后回话，这一批都不再接单。"),
            _ => room
        };

        private static RunLevelDefinition WithChoice(RunLevelDefinition room, int index, Func<StoryChoice, StoryChoice> change)
        {
            var story = room.Story;
            var choices = story.Choices.ToArray();
            choices[index] = change(choices[index]);
            return new RunLevelDefinition(room.Kind, room.Topic, room.Period,
                new StoryDefinition(story.Name, story.Description, choices, story.RandomCardChoiceIndex),
                room.Aftermath, room.RewardActionNames, room.PreferredRewardCards, room.BenefitTarget, room.RewardActionDetails);
        }

        private static StoryChoice Commit(StoryChoice choice, string planId, string hint) =>
            new StoryChoice(choice.Name, choice.Description, choice.FundsDelta, choice.Card, choice.InsightGain,
                TechnologyPlans.Find(planId), choice.Outcome, hint, choice.StoryFlag, choice.RemovedStoryFlag);

        private static CardDefinition Card(string id) =>
            Common.Single(card => card.Id == "technology_" + id);

        private static (RunLevelDefinition, RouteStage) Choice(RouteStage stage, string topic, string name,
            string description, params StoryChoice[] choices) =>
            (new RunLevelDefinition(Event, topic, Period(stage), new StoryDefinition(name, description, choices)), stage);

        private static (RunLevelDefinition, RouteStage) RewardRoom(RouteStage stage, string topic, string name,
            string description, IEnumerable<string> cardIds, params (string Name, string Description, string Outcome)[] actions) =>
            (new RunLevelDefinition(Reward, topic, Period(stage),
                new StoryDefinition(name, description, new[] { new StoryChoice("查看安排", description, 0) }),
                rewardActionNames: actions.Select(action => action.Name),
                preferredRewardCards: cardIds.Select(id => "technology_" + id),
                rewardActionDetails: actions.Select(action => (action.Description, action.Outcome))), stage);

        private static string Period(RouteStage stage) => stage switch
        {
            Early => "百废初醒",
            Middle => "封锁与自主",
            _ => "星辰决断"
        };
    }
}
