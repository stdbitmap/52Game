using System;
using Game.Contracts;
using Game.Core;
using static Game.Content.LocalBusinessContent;
using static Game.Contracts.CardEffectCondition;
using static Game.Contracts.CardEffectZone;
using static Game.Core.MapRoomKind;
using static Game.Core.RouteStage;

namespace Game.Content
{
    internal static class HardwareScenario
    {
        private static readonly CardDefinition Basic = Card("basic", "车间工单", new[] { Gain(4) });
        private static readonly CardDefinition Ledger = Card("ledger", "周转账本", new[] { Gain(9), Later(2) });
        private static readonly CardDefinition Gauge = Card("gauge", "首件检具", new[] { Gain(10), Gain(5, FirstCard) });
        private static readonly CardDefinition Handover = Card("handover", "班组交接", new[] { Gain(11), CardEffect.NextTurn(DrawCards(1)), Gain(3, LastCard) });
        private static readonly CardDefinition Sample = Card("sample", "首件留样", new[] { Gain(9), Earlier(2) });
        private static readonly CardDefinition Check = Card("check", "量具复核", new[] { Gain(8), CardEffect.MoveCards(DrawPile, DrawPileTop, 1, Sample), DrawCards(1, PreviousEffectMovedCards) });
        private static readonly CardDefinition Shift = Card("shift", "停线排班", new[] { Gain(9), CardEffect.NextTurn(CardEffect.ChangeQueueCapacity(1), FirstCard) });
        private static readonly CardDefinition Checklist = Card("checklist", "交班清单", new[] { Gain(10), CardEffect.NextTurn(DrawCards(1), LastCard), Gain(3, LastCard) });
        private static readonly CardDefinition Compliance = Card("compliance", "整改台账", new[] { Gain(8), CardEffect.ChooseDiscardCard(DrawPileTop), Gain(4, PreviousEffectMovedCards) });
        private static readonly CardDefinition Hours = Card("hours", "工时复核", new[] { Gain(9), DrawCards(1), PerDraw(2) });
        private static readonly CardDefinition Review = Card("review", "批次复盘", new[] { Gain(8), CardEffect.MoveCards(DiscardPile, DrawPileTop, 1, Sample), CardEffect.NextTurn(DrawCards(1), PreviousEffectMovedCards) });
        private static readonly CardDefinition BatchDelivery = Card("batch_delivery", "分批交货", new[] { Gain(9), Later(2), Gain(4, FirstCard) });
        private static readonly CardDefinition Inspection = Card("inspection", "设备点检", new[] { Gain(9), Gain(5, FirstCard), CardEffect.NextTurn(Gain(4), FirstCard) });
        private static readonly CardDefinition Transfer = Card("transfer", "换线工序", new[] { Gain(8), CardEffect.PushToQueue(DrawPile, Sample), Gain(4, PreviousEffectPushedCard) });
        private static readonly CardDefinition Specification = Card("specification", "试制规格", new[] { Gain(10), Gain(5, FullQueue) });
        private static readonly CardDefinition Cancellations = Card("cancellations", "断单清册", new[] { Gain(8), CardEffect.MoveCards(DrawPile, DrawPileBottom, 1, Basic), DrawCards(1, PreviousEffectMovedCards) });
        private static readonly CardDefinition Cash = Card("cash", "回款顺序", new[] { Gain(9), Gain(6, LastCard) });
        private static readonly CardDefinition Trial = Card("trial", "小批试单", new[] { Gain(8), Gain(4, FullQueue), CardEffect.NextTurn(Gain(4), FullQueue) });
        private static readonly CardDefinition Rebook = Card("rebook", "交期复约", new[] { Gain(8), DrawCards(1, FirstCard), Gain(5, PreviousEffectDrewCards) });
        private static readonly CardDefinition Partner = Card("partner", "外协验收", new[] { Gain(9), Earlier(2), Gain(4, LastCard) });
        private static readonly CardDefinition Channels = Card("channels", "双渠道拣货", new[] { Gain(9), CardEffect.PushToQueue(DrawPileTop), Gain(3, PreviousEffectPushedCard) });
        private static readonly CardDefinition Service = Card("service", "售后工单", new[] { Gain(8), CardEffect.ChooseDiscardCard(DrawPileTop), CardEffect.NextTurn(Gain(5), PreviousEffectMovedCards) });
        private static readonly CardDefinition Restart = Card("restart", "复工清单", new[] { Gain(9), CardEffect.NextTurn(DrawCards(2), FirstCard) });
        private static readonly CardDefinition EmergencyPlan = Card("emergency_plan", "应急排产", new[] { Gain(14), Earlier(3) }, keywords: CardKeyword.Emergency);
        private static readonly CardDefinition LateOrder = Card("late_order", "紧交期工单", Array.Empty<CardEffect>(), keywords: CardKeyword.Curse);
        private static readonly CardDefinition Staff = Card("staff", "用工交接表", new[] { Gain(14), CardEffect.NextTurn(DrawCards(2)), CardEffect.NextTurn(CardEffect.ChangeQueueCapacity(1)) }, CardRarity.Rare);
        private static readonly CardDefinition Inventory = Card("inventory", "库存盘活", new[] { Gain(13), DrawCards(2), PerDraw(3) }, CardRarity.Rare);
        private static readonly CardDefinition SharedGauge = Card("shared_gauge", "共用检具台", new[] { Gain(14), CardEffect.ChangeQueueCapacity(1), CardEffect.PushToQueue(DrawPile, Sample), Gain(6, PreviousEffectPushedCard) }, CardRarity.Rare);
        private static readonly CardDefinition ConfirmedCash = Card("confirmed_cash", "实收审定", new[] { Gain(15), Earlier(3), Gain(4, LastCard) }, CardRarity.Rare);
        private static readonly CardDefinition Lease = Card("lease", "临时租机", new[] { Gain(14), CardEffect.NextTurn(CardEffect.ChangeQueueCapacity(2)), CardEffect.NextTurn(Gain(6)) }, CardRarity.Rare);
        private static readonly CardDefinition Lines = Card("lines", "双线交付", new[] { Gain(13), Later(3), CardEffect.NextTurn(Gain(5), FullQueue) }, CardRarity.Rare);
        private static readonly CardDefinition Resupply = Card("resupply", "可替代料号", new[] { Gain(13), CardEffect.ChooseDiscardCard(DrawPileTop), CardEffect.NextTurn(DrawCards(2), PreviousEffectMovedCards) }, CardRarity.Rare);
        private static readonly CardDefinition QuickChange = Card("quick_change", "快速调模", new[] { Gain(13), CardEffect.PushToQueue(DrawPileTop), Gain(5, PreviousEffectPushedCard) }, CardRarity.Rare);
        private static readonly CardDefinition Signing = Card("signing", "连续批次签收", new[] { Gain(15), Gain(9, FullQueue) }, CardRarity.Rare);

        private static readonly FacilityDefinition PayrollReview = new FacilityDefinition("economy_payroll_review", "工资与工时复核",
            FacilityEffect.VictoryRecovery, 7, FacilityEffect.FirstTurnHealthCost, 1);
        private static readonly FacilityDefinition SampleRegister = new FacilityDefinition("economy_sample_register", "首件留样台",
            FacilityEffect.OpeningDraw, 1, FacilityEffect.FirstTurnHealthCost, 1);
        private static readonly FacilityDefinition StockRegister = new FacilityDefinition("economy_stock_register", "通用件盘用",
            FacilityEffect.TurnBenefit, 5, FacilityEffect.OpeningDraw, 1);
        private static readonly FacilityDefinition RepairBudget = new FacilityDefinition("economy_repair_budget", "检修预留款",
            FacilityEffect.LossProtection, 7, FacilityEffect.FirstTurnHealthCost, 1);
        private static readonly FacilityDefinition LocalWork = new FacilityDefinition("economy_local_work", "散单周转",
            FacilityEffect.OpeningBenefit, 8);

        private static CardDefinition Card(string id, string name, CardEffect[] effects,
            CardRarity rarity = CardRarity.Common, CardKeyword keywords = CardKeyword.None)
        {
            string subject = id switch
            {
                "ledger" or "cash" or "confirmed_cash" => "ledger",
                "gauge" or "check" or "shared_gauge" => "gauge",
                "handover" or "shift" or "checklist" or "hours" or "staff" or "signing" => "handover",
                "sample" or "review" or "specification" or "trial" or "partner" => "samples",
                "inspection" or "transfer" or "restart" or "emergency_plan" or "lease" or "quick_change" => "press",
                "batch_delivery" or "channels" or "service" or "lines" => "shipment",
                "inventory" or "resupply" => "inventory",
                "cancellations" or "late_order" => "backlog",
                _ => "work_order"
            };
            return new CardDefinition("economy_" + id, name, effects, keywords,
                artworkAddress: $"CardArt/economy/{subject}", rarity: rarity);
        }

        internal static ScenarioDefinition Create(ScenarioDefinition previous)
        {
            var terms = new ScenarioTerms("economy", "德海五金", "经济点", "方案", new ScenarioText(
                "2003年，陈启从深圳回镇接下父亲的五金厂。二十年里，你要在工资、交付、设备和回款之间维持周转，最后决定把车间钥匙交给谁。",
                routeTitle: "德海五金", battleTitle: "经营挑战", bossTitle: "德海五金经营评审",
                defeatTitle: "钥匙还在", defeatDescription: $"{previous.Terms.HealthName}耗尽，车间暂停接单，墙上只留核对工资和退料的电话。有人回来取工具，也有人来拿没有寄出的样件。陈启在值班桌旁等到最后一个工友走，按约登记下次能来核账的时段。关灯前他把钥匙挂回去，钩子后面还压着父亲早年写的第一张检验签。"),
                healthName: previous.Terms.HealthName, bonusName: "方案");
            return LocalBusinessContent.Create(previous, terms, Basic, new[] { Ledger, Gauge, Handover },
                new[] { Ledger, Gauge, Handover, Sample, Check, Shift, Checklist, Compliance, Hours, Review, BatchDelivery, Inspection, Transfer, Specification, Cancellations, Cash, Trial, Rebook, Partner, Channels, Service, Restart, EmergencyPlan },
                new[] { Staff, Inventory, SharedGauge, ConfirmedCash, Lease, Lines, Resupply, QuickChange, Signing },
                new[] { PayrollReview, SampleRegister, StockRegister, RepairBudget, LocalWork }, Rooms(), ChapterIntro,
                RunReward.RemoveCard("核销失效工单", "与工友确认一项已经停办、无需续做的工单。",
                    outcome: "工友在已停的一项旁签名，给还能履约的货留下一行。"));
        }

        private static string ChapterIntro(RouteStage stage) => stage switch
        {
            Middle => "2005到2008年，厂里谈过三百万的新车间，旧冲床也到了得停机检修的时候。到了2008年，海外客户发来取消订单的传真，库里还压着货，料款和工资照旧到期。厂里要把先前谈过的扩产、设备和用工账重新摊开，看眼下还能做到哪一步。",
            Late => "断单之后，德海经历过停线整改，也试过让网店和代工同时走。2020年前后，订单停摆，父亲去世前回到车间看了看角落那台老冲床，只说「这台机器，别卖」。阿珍和老黄带着还能回来的工友复过工。到2023年，沈明远把收购条款送回工厂。陈启决定把车间账和复工后的实际交付情况一起带上桌。",
            _ => null
        };

        private static (RunLevelDefinition, RouteStage)[] Rooms() => new[]
        {
            Story(Start, Early, "接厂与保交付　2003—2004", "接厂", "雨夜接厂",
                "清明前，镇工业区的铁皮屋顶全是雨。陈德海在车间倒下，账上有三万二，欠着十二万料款。病床上，他把钥匙推到陈启手里，只说了句「厂在，人在」。\n\n镇医院的长椅上，陈启把厂里的钥匙揣进兜里。回到车间，昌叔说模具三年前就该换，会计在订单边压着一叠还没签完的工资单。周先生的传真要等明天回。陈启先把三件事里的一件排进白班。",
                Option("先把账对清", "把到账日和付料款日分开列。",
                    "会计和你逐笔标出哪天进款、哪天付料款。最早到期的几张单单独夹在一起。"),
                Option("先试一件合格品", "到检验台先试一个合格件。",
                    "昌叔把带毛刺的废件摆在图纸旁，阿珍替你抄好尺寸。合格的第一件被留下供下一班核对。"),
                Option("先和班组对交期", "把能开工的机台逐台报给班组。",
                    "你在交班时把订单念给两个班组听。老黄指出有一台冲床只能开半班，阿珍在墙上改了排班。")),
            Story(Event, Early, "接厂与保交付　2003—2004", "订单", "二十万件的传真",
                "周先生要二十万件五金件，四十五天交货。定金能让厂里买足原料，逾期的约定赔款却比厂账还大。昌叔拿着同规格的旧件站在传真机边。",
                Option("四十五天交足二十万件", "收定金，按原交期争取料款。",
                    "三成定金到账，供应商同意放料。会计把每批交货日用红笔圈了出来。", funds: 13, card: LateOrder),
                Option("只接十万件，争取两个月", "先把首批尺寸和试模时间签清。",
                    "周先生把另一半交给强记五金，同意首批按两个月排。陈启先给阿珍留出一次完整试模。", funds: -2, card: Trial),
                Option("推掉大单，去镇上接散活", "用小单给旧模留出复测窗口。",
                    "周先生把传真收回去。附近两家店送来急修件，现金来得慢，昌叔能腾出机台复测旧模。", card: Sample, insight: 1)),
            Story(Event, Early, "接厂与保交付　2003—2004", "用工", "工资先发多少",
                "厂门口站了二十几个人。会计说今天账上只留得出八千，明早还有原料商来结账。阿珍把两班人员签过名的名单摊开。",
                Option("分两次发，写明补发日", "留出下批材料款，把补发日写进账。",
                    "先发的钱按名单发出去。有人等厂里守第二次约，另一位当场请了三天假去找短工。", funds: 5),
                Option("提前收货款，发齐工资", "用后续订单回款付眼下工资。",
                    "小徐帮厂里核过能提前收的款，周先生同意预付一笔。工资发了，下一票货的回款要先抵这笔钱。", funds: -3, plan: PayrollReview, commitment: "阿珍把工时表压在工资单底下。「钱先发齐。交班以后，咱们挨个把夜班的数对一遍。」"),
                Option("请两班工友当面核工时", "请两班人员逐一确认实际欠款。",
                    "陈启说明钱能付到哪一天，逐个确认已发和未发金额。有几个人去别厂问活，留下的人手里各有一份厂里签过的单。", card: Hours, insight: 1)),
            Story(Event, Early, "接厂与保交付　2003—2004", "质检", "模具该换了",
                "废品筐又满了。昌叔找来两件毛刺最重的样品，算给陈启看一年报废多少铁。隔壁肥仔强的模具也许能借来试。",
                Option("停机两天修旧模", "先重做毛刺样并记录可跑规格。",
                    "两天的工时挪去修模，老黄在修后样上写明能跑的规格。眼下省钱，试产排期得重写。", card: Inspection),
                Option("动用备料钱换新模", "扣出首批作核验，货款稍后结。",
                    "新模送来的那天，阿珍先扣下一小批做尺寸核验。交付顺了，下一次备料要等回款。", funds: -5, plan: SampleRegister, commitment: "昌叔在检验桌上腾了块地方。「往后每批头一件留这儿，夜班来了还得再量一次。」"),
                Option("向肥仔强借模试一批", "说明试产条件与归还日。",
                    "肥仔强借出备用模，双方在纸上写了归还日。第一批先过检，后面谈报价时他也会提到这次帮忙。", card: Specification, insight: 1)),
            Story(Event, Early, "接厂与保交付　2003—2004", "周转", "信用社的柜台",
                "小徐把贷款表翻到抵押一栏，问家里的楼是不是陈启一个人能作主。旧货市场老板则记得陈德海那块上海牌手表。",
                Option("和父母商量拿房子作抵押", "在担保签字前先核最晚还款日。",
                    "你把最坏情形和还款日写出来。父亲只同意较小的额度，签完让你把副本留在病床边。", funds: 10),
                Option("押上父亲的表试用设备", "同父亲约定可赎日期，只试一台。",
                    "陈启征得父亲同意后把旧表押给老板，约好到期可赎。老板让他先领一台，另一台等验过再议。", funds: -3, card: Inspection),
                Option("把一道工序交给强记", "请同行承接实际能验收的一批。",
                    "肥仔强有台机空着，愿意按批结算。首批能开工了，样件和交货名单都得多对一次。", card: Partner)),
            Story(Event, Early, "接厂与保交付　2003—2004", "订单", "茶楼里的新报价",
                "肥仔强的价格比你低。周先生把两家的报价压在一壶普洱下面，问德海是否跟。阿珍带来的工序表有一道重复转运。",
                Option("只接白班做得完的量", "只签两班排得下的件数。",
                    "周先生把单拆分。你把分到的件数照实写进排期，原先留着等大单的一个工位暂时空着。", funds: 6),
                Option("试试少倒一趟筐", "保留检验，先试着少转运一次。",
                    "你和阿珍试着省掉重复转运，把检验留下。重算的报价比原来低一点，周先生愿意给一小单验证。", card: Transfer),
                Option("这一单跟强记的价", "列明新价到何时重谈。",
                    "周先生当场确认订单。会计讲清新报价能撑几批，陈启先写下到期重谈的日子。", funds: 10, card: LateOrder)),
            Story(Event, Early, "接厂与保交付　2003—2004", "用工", "工资单上的名字",
                "验厂员发现工资单缺签字，休息区又有人在等登记。昌叔担心两个年长工友换岗后没活做，提出等检查完再补名。",
                Option("补登工时，暂留原岗", "将工时与防护条件逐项列入复核。",
                    "你让两名工友当面确认工时，验厂员把适岗和防护列成两项复核。班组得腾出时间补记录。", card: Hours),
                Option("给两人安排带薪试岗", "征得同意后给两人各一班试岗。",
                    "你先问当事人愿不愿去做检具保养和出入库复核，两人各试一班。老黄回头把试岗时间算进工时。", card: Checklist, insight: 1),
                Option("逐人谈离岗补偿", "先向本人交代清楚结清日期。",
                    "其中一人决定回家照料亲属，另一人留下重新排班。会计把结清日期写给要走的人，整改预算因此少了一截。", funds: -4, card: Compliance)),
            Challenge(Battle, Early, "接厂与保交付　2003—2004", "质检", "首件交货",
                "凌晨三点，第一件就起了毛刺，废品筐边放着一桶冷茶。无论接了外贸单还是本地散单，客户天亮都要看一件能验的货。",
                "阿珍在检验单上签字，把首件和卡尺读数留给夜班。第一车按约出门。",
                "首件没有按时确认，暂缓整批装货。你打电话改期，把复测尺寸留在台面。",
                new[] { Sample, Check }),
            Challenge(Battle, Early, "接厂与保交付　2003—2004", "排产", "停电夜",
                "台风过境，机器停在半程。老黄去检查备用电源，班长把等料、待检和可以先装箱的货分开写在门板上。",
                "复电后按清单逐台开机，首批货赶上交接。陈启蹲在门口吃盒饭，听见有人第一次叫他陈厂长。",
                "装车窗口错过，仓管重约提货。老黄留下能安全复机的批次和停机原因。",
                new[] { Shift, Checklist }),
            Challenge(Battle, Early, "接厂与保交付　2003—2004", "质检", "验厂整改",
                "客户把消防通道、签字记录和防护缺项圈了出来，留给德海一份复核清单。阿珍把其中能当天解决的几项贴到车间墙上。",
                "通道清出，实做工时逐项对上。客户愿意继续评估一笔试单，复查日期仍在墙上。",
                "复查只验过一部分项目，试单暂缓。阿珍把剩下的工作按责任人重新排班。",
                new[] { Compliance, Hours }),
            Challenge(Battle, Early, "接厂与保交付　2003—2004", "质检", "混箱返工",
                "抽检发现一箱混了不合格件。昌叔把同一批的另外两箱往回拖，装车人已经在厂门口等。",
                "三箱按批次复核，能交的贴上新签。工人把返工时间登记在本班。",
                "可交件数少于预期，仓管把剩下的箱子隔离，客户另收到部分交货说明。",
                new[] { Review, Sample }),
            RewardRoom(Reward, Early, "接厂与保交付　2003—2004", "质检", "质检桌下的留样盒",
                "阿珍要在交班前清点以前留下的废件和样件。她把有日期、有尺寸、还有人记得怎么做的那几件挑出来。",
                ("接过首件和尺寸表", "留样与检测顺序一起核收。", "阿珍将合格样和检测顺序一同交接。",
                    new[] { Sample, Check }),
                ("整理一次返工记录", "带回反复出问题的工序记录。", "昌叔指给你看哪一道工序最常返工。",
                    new[] { Review, Transfer })),
            RewardRoom(Reward, Early, "接厂与保交付　2003—2004", "周转", "信用社的回执卷",
                "小徐从柜台拿出一份已盖章的回单，提醒陈启哪张付款日期不能排在同一天。",
                ("核对到期日", "核对不能排在同一天的付款。", "在营收表旁补一列实收日。",
                    new[] { Ledger, Cash }),
                ("列一份分批付款表", "先按头一批结账，余批另约。", "供应商同意先对第一批的量。",
                    new[] { BatchDelivery, Shift })),

            Story(Event, Middle, "扩张与断单　2005—2008", "周转", "三百万的纸面预算",
                "小徐把扩产预算推回桌上，请陈启分清谁出钱、哪一段能试做。父亲把笔放到床边，说欠债都是要还的。厂房还没动，钢材商已经改了报价。",
                Option("申请整条线的贷款", "先取得家里和信用社的书面条件。",
                    "家里在还款日历上签字以后，信用社才肯收完整方案。能往下走的设备增多，厂里先冻结一笔现钱。", funds: -8, card: Shift),
                Option("先建一段试制线", "把试线与后续预算分开。",
                    "你先留一条可复验的产线和一笔维修钱。新客户要等试线跑完才肯承诺数量。", card: Trial, insight: 1),
                Option("缓建车间，按班租邻厂机器", "先按班次议设备与租金。",
                    "肥仔强同意按班租一台冲床，追加了设备损耗条款。厂里没背新车间的固定开支，能排的班次受别人限制。", funds: 6, card: Transfer)),
            Story(Event, Middle, "扩张与断单　2005—2008", "排产", "换机还是修机",
                "1986年的老冲床停下，飞轮旁出现裂纹。老黄拉好隔离线，给出修复、新机和二手验收三份排期。",
                Option("订新机，给装机留出白班", "先把装机检验的时间从交期里扣掉。",
                    "装机和验收占掉几个白班。阿珍把过渡单拆给同规格的产线，账本多了一笔分期。", funds: -6, card: Transfer),
                Option("留出检修费，修好再接单", "检修后只承诺小批。",
                    "老黄按检修要求保留换下的旧件。恢复前按小批接活，旺季的工时要让掉一部分。", funds: -3, plan: RepairBudget, commitment: "老黄在班表上圈出两格。「修机的钱留了，复检这几班也得空着，别又排上货了。」"),
                Option("带样件去试二手冲床", "试运转通过再付剩余款。",
                    "先试运转并交第一笔款，问题件由卖家返修。德海能添一台设备，交期先按验收日算。", card: Inspection, insight: 1)),
            Story(Event, Middle, "扩张与断单　2005—2008", "用工", "车站还有二十分钟",
                "肥仔强给昌叔开出更高的工资。昌叔把工艺笔记和一张客户联络便笺交给陈启，去车站前说，要给家里留条后路。车票还没检。",
                Option("涨工钱，留昌叔一个月", "把工钱和带教时段一起谈清。",
                    "你报出厂里付得起的工钱，再请他带两人独立调模。昌叔答应先走完一个月，看约定能否照做。", funds: -6, card: Handover, flag: "hardware-training"),
                Option("办完交接，送昌叔上车", "先还私人笔记，再复印车间共用页。",
                    "你把私人笔记还给他，只复印厂里共用的工艺页。昌叔同意以后接一个复核电话，也让你主动问旧客户还要不要样。", card: Specification, insight: 1, flag: "hardware-training"),
                Option("请昌叔回来教两天", "另付两天工资，请他核样交接。",
                    "你另约两天核样并付工钱。昌叔还是走，阿珍拿到带教时段，接手检具的那班有准信。", funds: -3, card: Review, flag: "hardware-training")),
            Story(Event, Middle, "扩张与断单　2005—2008", "订单", "展会的两箱样品",
                "深圳会展中心闭馆前，沈明远问德海能不能做精度更高的支架。妹妹小雨从家里来电话，网上有人问置物架能否零卖。",
                Option("把样件留给沈明远", "请采购方留下实测标准。",
                    "对方愿意安排试单，条件是先看三批一致性记录。阿珍带回新的验收要求。", card: Specification),
                Option("交给小雨上网试卖", "先卖现货，给配件单开一盒。",
                    "她先挂现成的置物架，三位买家里有一位问螺丝能否补寄。仓库第一次另设零售配件盒。", card: Service),
                Option("带样回访老客户", "将展会上得到的联络信息交给各业务员。",
                    "你把名片分给业务员，先问几家原客户还有哪些小批需求。电话有人接，报价要按更少的量重算。", funds: 5, card: Rebook)),
            Story(Event, Middle, "扩张与断单　2005—2008", "周转", "退税与材料款",
                "会计把到手的回款逐笔划掉，有一批货按原报价做下去已盖不住成本。钢材商只肯按本周的付款条件留货。",
                Option("带着用料账去谈新价", "按真实用料重算小批报价。",
                    "两位客户要求拆批，一位干脆暂停，你把能买到的料只锁到首批。", card: BatchDelivery),
                Option("按原价交完这批货", "本批照实交付，续单换报价。",
                    "对方按原合同收货，你拿到回款。会计在亏损单旁记下不得原价续订。", funds: 7),
                Option("先停做亏得最多的那一款", "把现料按能改做的规格分架。",
                    "仓库跟车间对过料号，找到能做另外两种小件的库存。返料、降价和改工序要各核一次。", card: Cancellations, insight: 1)),
            Story(Event, Middle, "扩张与断单　2005—2008", "周转", "仓里这批货找谁接",
                "取消单压在库顶，有几箱规格能转给本地厂，其他带客户标签。业务员把一份低价收货单和原合同放在一起。",
                Option("只卖获准转手的通用件", "拿到书面授权后再处理通用件。",
                    "你先拿到可转售的书面确认，仓管拆分通用件和专用件。第一笔回款只够顶一小段开销。", funds: 8, card: Cancellations),
                Option("替原客户留货，分批来提", "记好保留期，每周复查防锈。",
                    "客户愿意确认一批保留期。货留在仓里，库管每周还得巡一次防锈和占位。", funds: -2, card: Rebook),
                Option("把能改的货返工再卖", "复核料号和设备后试作另一种规格。",
                    "阿珍对照仓库料号核工艺，老黄检查现有设备能否加工。新用途有了，返工成本从本批里扣。", funds: -4, plan: StockRegister, commitment: "阿珍把两张只差一个字母的货签并在一起。「这批要改做别的，得一箱箱验过才能领。」")),
            Challenge(Battle, Middle, "扩张与断单　2005—2008", "排产", "飞轮停住的下午",
                "老黄已经封住机台，墙上还有没交货的几笔排期。你要把其它线能接的活、待复验的工序和必须改期的货排开。",
                "首批换线件过检，机台按实际选定的修复或换机方案继续登记。",
                "有一批件尺寸没过，立即转入待验区。业务员带着新日期去回电话。",
                new[] { Inspection, Transfer }),
            Challenge(Battle, Middle, "扩张与断单　2005—2008", "质检", "试线交接",
                "第三批样件刚送上检具。采购方问，眼前能用的工位能不能按这套规格连续交付。阿珍把前两批的样件也放到桌上。",
                "三次记录对得上，阿珍将剩余偏差单独归档，采购方愿意讨论试供。",
                "样本中仍有一批不稳定，厂里只承诺已验证的数量。",
                new[] { Specification, Check }),
            Challenge(Battle, Middle, "扩张与断单　2005—2008", "周转", "断单之夜",
                "海外订单取消，电话几次打不通。库里有成品，门口有人等工资；可把加班换成什么能回款的活，要对着现金日历一项项算。",
                "先找出可改签的货，工资与账期逐笔谈到明确日期。阿珍把未能处理的几项留在次日白板上。",
                "几笔回款仍未确认，工厂减开一班，与工友核清欠薪。哪些货能拆、哪些要留样，列清单交给白班。",
                new[] { Cancellations, Cash }),
            Challenge(Battle, Middle, "扩张与断单　2005—2008", "订单", "老客户的限期试单",
                "一位留着德海旧样品的客户来电话，问厂里还能不能试做一小批支架。他愿意寄旧样回来，请你先按实测结果报交期。",
                "首批按承诺交出，老客将尺寸写在下一份订单背面。",
                "不能准时足量，业务员先报能兑现的范围，给客户留出另找厂的时间。",
                new[] { Trial, Rebook }),
            RewardRoom(RareReward, Middle, "扩张与断单　2005—2008", "交接", "关掉两台机以后",
                "有两台机器这几天没有开。阿珍把空出来的工位擦干净。会计、仓管和班组把工资签收、可改做的货和还能续约的订单各占一块桌面。陈启可以先带走一份手头能用的安排。",
                ("接过班组交接和欠薪清册", "把有争议的工时留给班长核签。", "会计把有争议的工时另贴一页，请班长逐个核。",
                    new[] { Staff, Lines }),
                ("清点能改做的库存", "写清货的授权与复验要求。", "仓管在清册上写明哪些能转卖、哪些得重新验料。",
                    new[] { Inventory, Resupply }),
                ("取走试线的复用资料", "找出三次都留过对照样的页。", "阿珍把三次有对照样的记录装进资料袋。",
                    new[] { SharedGauge, QuickChange })),
            RewardRoom(Reward, Middle, "扩张与断单　2005—2008", "订单", "会展中心的回访册",
                "小雨把展会名片和网店留下的第一批问询编成一份册子，标出得送样和只问过价的两类。",
                ("接过小批客户名单", "选两家已经约好看样的回访。", "两家客户约了下周看样，资料可留给下一班业务。",
                    new[] { Trial, Rebook }),
                ("整理零售退换记录", "把零售问题按配件、包装和尺寸分类。", "小雨按配件、包装和尺寸分开来电。",
                    new[] { Service, Channels })),

            Story(Event, Late, "转身与交接　2010—2023", "质检", "白封条边的复核清单",
                "旧电镀线因排口问题停运，王科长送来复核要求。厂里要安排当季表面处理，手头能立即调度的资金不足以全线改造。",
                Option("留在原厂，分段整改", "让复核合格的部分分批恢复。",
                    "先停涉事工序并留样。阿珍把整改分成两段，复核合格的部分才安排复产，交期暂时只能按小批承诺。", funds: -5, card: Compliance),
                Option("送一小批到合格的外厂", "核查资质，先取一批作对照。",
                    "你核过对方资质和实际产能，先派人验一批。自家少背眼下的设备款，货要多走一道验收。", card: Partner),
                Option("改卖少做表面处理的款式", "先上表面处理较少的品类。",
                    "店里先上需要较少表面处理的产品。原订单要重新核价，老客户问你还能不能做原来的规格。", funds: 6, card: Specification)),
            Story(Event, Late, "转身与交接　2010—2023", "订单", "手机上的订单",
                "两种包装箱堆在一起，网店销量起来，周先生担心自己的渠道跟你同价。小雨请你算清改版和发货由谁负责。",
                Option("给网店另编货号", "给线上套装单列售后和拣货。",
                    "线下保留原规格，线上用独立套装和售后清单。拣货要多认一套标签。", card: Channels),
                Option("算清退换费用再谈价", "把退换和服务费用列进报价。",
                    "把平台费用、退换和经销服务列进报价。周先生保留了部分老客，有一批原单改小。", card: Cash),
                Option("网店限单，腾一班查错件", "先停活动加量，留一天核货号。",
                    "小雨暂停活动页的加量，替仓库留出一天核错发。眼前少卖一批，下次投诉能按货号查。", card: Service, insight: 1)),
            Story(Event, Late, "转身与交接　2010—2023", "排产", "机器旁的站位",
                "演示机做完一轮，老师傅站在最后面。采购合同写得很快，新的验收和上手训练还没人排班。",
                Option("先买一台，安排带薪试岗", "熟手和新员工结对试岗。",
                    "阿珍让熟手和年轻人一组，能独立复核才换岗。头一月工时省不出多少，设备款已经开始记。", funds: -6, card: Restart),
                Option("先让机器接手搬运和上料", "先替换搬运或重复上料。",
                    "老黄先给搬运和重复上料做试点。老师傅仍守原规格，新增产能要等下一轮。", funds: -3, card: Transfer),
                Option("先记两周停机时间", "先核算停机与维护。",
                    "你请销售把维护和停机成本留下。工厂短期照旧排班，小雨整理当季延误最多的工序。", card: Inspection, insight: 1)),
            Story(Event, Late, "转身与交接　2010—2023", "周转", "收购方的增长表",
                "沈明远的财务把“每年增长30%”圈了一遍。陈启问按实销还是按出库算，阿珍把去年一批没收到货款的出库件画在纸上。",
                Option("摊开原账，请对方重新估价", "提供实销和实际到账的账页。",
                    "对方把估值收了一截，愿意接着谈前提和董事席位。会计把原始数据归了档。", card: Cash, insight: 1),
                Option("把三年目标拆开逐期核账", "分阶段把收入和库存核在两本账上。",
                    "几项库存释放单列核算，只有真实回款的订单进收入目标。谈判多花几轮，班组能核对具体承诺。", card: Ledger, insight: 1),
                Option("先请沈明远投一小笔", "约定后续增持另行评估。",
                    "资本先投一段试行计划，后续增持另评估。眼下融资少了，厂里可以先看合作是否照履约。", funds: 6, card: Rebook)),
            Story(Event, Late, "转身与交接　2010—2023", "交接", "老冲床还能放在哪里",
                "腾车间的人说废铁有人收。老黄擦出铭牌的一角，看见“1986”。阿珍问如果留着，谁来保管、占哪块地。",
                Option("把整台冲床留在厂里", "把机器移进停机展示区。",
                    "机台移到安全的展示区，老黄把拆换件记录钉在说明牌后。", funds: -3, card: Inspection, flag: "hardware-press"),
                Option("留下铭牌，腾地方给新人", "保留铭牌，原工位留作试岗。",
                    "整机经确认后清退，铭牌留在班组交接墙，腾出的工位安排给新一轮训练。", card: Checklist, flag: "hardware-plate"),
                Option("把老冲床送到职校", "和职校对清非运行教具的条件。",
                    "职校愿收作非运行教具，厂里负责一次资料交接。学生后来能看到老机器当年怎么验活。", insight: 2, flag: "hardware-school")),
            Story(Event, Late, "转身与交接　2010—2023", "用工", "复工名单少三个人",
                "复工留下的旧班表有三处空着，阿珍把当时记下的联系方式翻出来。有人另找了厂，也有人回家后还没决定回不回来。",
                Option("按明早能到的人开一班", "先用能独立验收的班组开工。",
                    "小雨挨个确认住处和到岗日，等能到的人再排培训。车间暂时只开可独立验活的一班。", card: Restart),
                Option("给回厂的人换个岗位试试", "按试岗岗位支付工钱。",
                    "两位返岗工人先试售后和成品质检，工钱按明确岗位发。老师傅少一段生产时间，要有人顶班。", funds: -3, card: Hours),
                Option("给晚些回来的工友留位", "结清旧账，把复聘日期写给原班组。",
                    "陈启结清旧账，给原班组留复聘日期。近期按在厂人手接单，交期拉长。", insight: 2, card: Rebook)),
            Challenge(Battle, Late, "转身与交接　2010—2023", "质检", "复核池边的送检单",
                "检验桌上放着两份取样记录。王科长要看每批货的表面处理记录和实际去向，送外协的货也得拿同批样件来比对。",
                "移交表和检测记录逐项对应，本批按复核结果处理。王科长把下一次抽检条件写在回执末页。",
                "试验只完成一部分，待核批次继续封存，能够合法交付的货另走清单。",
                new[] { Compliance, Partner }),
            Challenge(Battle, Late, "转身与交接　2010—2023", "订单", "网店试销的返货",
                "小雨拿来退货寄件单，一箱少配件，一箱货签贴反。仓库同时要装经销商的一车货。",
                "两个渠道分别核准库存，配件补寄有了回单。账本记录的是实收和实退。",
                "本次活动先缩量，新老包装临时分架，无法核对的单暂停发运。",
                new[] { Channels, Service }),
            Challenge(Battle, Late, "转身与交接　2010—2023", "排产", "复工预案再走一遍",
                "以2020年的停摆做一次演练。阿珍拿出当年三台临时设备的装机记录，让各组按现在的供应商和在岗人数重新过一遍。",
                "备用供货、首批试机和返岗名单都有人签领。原来的口罩机作为复盘实例留档。",
                "一处备件来源仍无法确认，复工预案改成先开一条独立线。",
                new[] { Restart, EmergencyPlan }),
            Challenge(Battle, Late, "转身与交接　2010—2023", "交接", "新老班组交接",
                "下一班负责人要自己用在手的图纸和检具确认一件样品。老黄带着交班簿在旁边等，准备签字就走。",
                "样品检过，下一班把仍要问老师傅的两个问题写进工序页，并安排复验。",
                "人能到岗，某项检验仍需要代签复核。陈启把本周这项工单留给两班共管。",
                new[] { Handover, Checklist }),
            RewardRoom(Reward, Late, "转身与交接　2010—2023", "交接", "交接桌的三个档案夹",
                "沈明远的会计、阿珍和小雨各留一份资料。陈启准备当面看完再决定哪些能算进未来的承诺。",
                ("领取真实交付简表", "将试单、压货和到账分栏。", "会计把压货、试单和到账分栏。",
                    new[] { Cash, Trial }),
                ("领走下季度的班组名单", "按能上岗、需培训和转岗分别登记。", "阿珍按能独立上岗、需要训练、愿意转岗三类盖章。",
                    new[] { Handover, Hours }),
                ("把新订单和售后放在一起", "把渠道订单和对应退换页一起给下一班。", "小雨把客服回执一并放进文件夹。",
                    new[] { Channels, Service })),
            Challenge(Boss, Late, "转身与交接　2010—2023", "评审", "德海五金经营评审",
                $"厂里的钥匙和那支从酒店带回来的签字笔摆在同一张桌上。沈明远递来拟收购六成股份的条款，愿意谈分期，但要见到实销和回款。阿珍问班组和设备接下来归谁管，小雨问还没送到客户手里的那批货由谁负责。陈启看着第一张复写纸上的数字，又想起二十年前父亲把钥匙推过来的那只手。\n\n先选一份经营意向。接下来用实销回款、排产和员工交接三张清单完成评审。{ScenarioCatalog.EconomyHealth}仍大于零时，最终分档决定这份意向能兑现到哪一步。",
                "负责交付、回款和留岗的人分别签字，把当场能执行的事项交给下一班。",
                "评审将当场核实的事项与待办分开，未兑现的部分留到下一次核对。",
                Array.Empty<CardDefinition>(), FinalIntent(), target: 390),
        };

        private static StoryDefinition FinalIntent() => new StoryDefinition("最后一次签字",
            "先确认要提交给经营评审的意向。", new[]
            {
                Option("守业，暂不出让股权", "保留表决权，由现有团队用小批量订单和实际回款安排下一季。",
                    "陈启把扩产一栏留空，请阿珍先按到账订单排一班。", flag: "hardware-keep"),
                Option("转型，引入少数股东", "拟引入四成持股。德海团队主管日常经营，扩产和回款目标分段复核。",
                    "小雨在计划上标出两次复核日期，阿珍把能试产的那批货圈了起来。", flag: "hardware-transform"),
                Option("出售控股权，谈清交割", "拟转让六成股份，把欠薪、在手订单与留岗安排写成条件。",
                    "陈启把钥匙留在桌上，先把交割条件逐项写进附件。", flag: "hardware-sell")
            });

        internal static (string Title, string Narrative) Ending(RunSession run)
        {
            if (run.EndingOutcome == RunEndingOutcome.BossDefeat)
                return ("交割暂缓",
                    "评审员把两张还差签字的回款单推回陈启面前。用来撑新产线的那笔钱今天拨不下来，交割也暂停。阿珍拆掉白板上刚排的扩产班，先问清手里哪两批货还能准时发走。\n\n" +
                    "散会后，小雨给晚到的供应商逐家打电话。陈启搬了把凳子到值班室，等夜班来对工资和检具。他把结算单放在钥匙旁边，下一回见面要核哪几笔，谁来了都能翻出来。");
            var grade = GradedScenarioEnding.PresentationGrade(run);
            var ending = grade switch
            {
                RunEndingGrade.S => ("下一班",
                    "第一笔回款按表进账，几项欠款也逐笔结清。阿珍的接班人站在门口等夜班，手里夹着一张已经签完名的首件检验单。陈启向他借了钥匙，开门进车间拿出二十年前留下的一叠工资欠条。名字还认得出来，最上面一张边角已经磨白。他把欠条送回档案柜，出来时把钥匙放回交班板。"),
                RunEndingGrade.A => ("先开一班",
                    "能回款的两条线照常开，新工位推迟到了下一季。阿珍重新排班，小雨把推迟的几笔货一一通知出去。陈启在新交班板上划掉一行，写明那批货哪天再答复，还在下面留出一格，让下一班把实际做到哪里填上去。"),
                RunEndingGrade.B => ("守住交货日",
                    "库房装出去一小车，剩的几批按清单改期、改做或退款。办公室只亮着靠门的一盏灯，老黄在旁边把还能用的检具逐个编号。陈启拿起电话打给要交货的那一家，对方问什么时候再问有准信。他翻了翻日历，给了一个自己那天一定在厂里的时候。"),
                _ => ("钥匙还在",
                    "车间暂停接单，墙上只留核对工资和退料的电话。有人回来取工具，也有人来拿没有寄出的样件。陈启在值班桌旁等到最后一个工友走，按约登记下次能来核账的时段。关灯前他把钥匙挂回去，钩子后面还压着父亲早年写的第一张检验签。"),
            };
            if (run.Phase == RunPhase.Lost)
                return ending;

            var intent = run.EncounterDecision?.StoryFlag;
            string plan = (intent, grade) switch
            {
                ("hardware-keep", RunEndingGrade.S) => "首批货稳定交付以后，股权仍留在原经营方，陈启把日常排班和验货签字正式交给阿珍。",
                ("hardware-keep", _) => "厂里暂不出让股权。原班组先把现有订单做完，扩产等到实际回款后再议。",
                ("hardware-transform", RunEndingGrade.S) => "少数股权办完首期交割。小雨与阿珍一同在产品计划上签了字，回款表旁边夹着退货记录。",
                ("hardware-transform", RunEndingGrade.A) => "小雨和阿珍先签一季试行计划，把第二笔投资留到下一次回款复核。",
                ("hardware-transform", _) => "双方先留下一份小批试单。小雨把规格和退换条件另抄一页，股权安排等试单核完再谈。",
                ("hardware-sell", RunEndingGrade.S) => "工资和在手订单的交割条件核齐后，陈启签下控股权转让文件，把钥匙交给按协议接管的新班组。",
                ("hardware-sell", RunEndingGrade.A) => "已经满足条件的设备和在手工单先办交接。余下事项都写上下一次核对日期。",
                ("hardware-sell", _) => "交割暂缓。阿珍领着原班组继续做手里的货，陈启回到车间把未结的工单再核一遍。",
                _ => string.Empty
            };
            string machine = run.HasStoryFlag("hardware-press") ? "老冲床停在安全的展示区，老黄把维修记录留给下一班。"
                : run.HasStoryFlag("hardware-plate") ? "那块写着1986的铭牌挂上交接墙，原机台的位置留给新一轮训练。"
                : run.HasStoryFlag("hardware-school") ? "职校的教师在旧冲床旁收好检验记录，约好下一堂课拿来讲首件。"
                : string.Empty;
            string transition = run.HasStoryFlag("hardware-training") ? "阿珍把昌叔交接时留下的尺寸页递给接班学徒，由他先验一件。" : string.Empty;
            string copy = ending.Item2;
            foreach (string paragraph in new[] { plan, machine, transition })
                if (paragraph.Length > 0)
                    copy += "\n\n" + paragraph;
            return (ending.Item1, copy);
        }
    }
}
