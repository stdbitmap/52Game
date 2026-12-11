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
    internal static class BambooScenario
    {
        private static readonly CardDefinition Basic = Card("basic", "工坊工序", new[] { Gain(4) });
        private static readonly CardDefinition Knife = Card("knife", "老竹刀", new[] { Gain(10), Gain(5, FirstCard) });
        private static readonly CardDefinition Ledger = Card("ledger", "卷边订单簿", new[] { Gain(9), Later(2) });
        private static readonly CardDefinition Photo = Card("photo", "工坊老照片", new[] { Gain(9), DrawCards(1), PerDraw(2) });
        private static readonly CardDefinition Basket = Card("basket", "起底样篮", new[] { Gain(9), Earlier(2) });
        private static readonly CardDefinition Review = Card("review", "师徒复验", new[] { Gain(8), CardEffect.MoveCards(DiscardPile, DrawPileTop, 1, Basket), CardEffect.NextTurn(DrawCards(1), PreviousEffectMovedCards) });
        private static readonly CardDefinition Prep = Card("prep", "备料顺序", new[] { Gain(8), DrawCards(1, FirstCard), Gain(4, PreviousEffectDrewCards) });
        private static readonly CardDefinition Market = Card("market", "赶集备货", new[] { Gain(8), Later(2) });
        private static readonly CardDefinition Tag = Card("tag", "样品价牌", new[] { Gain(10), Gain(6, LastCard) });
        private static readonly CardDefinition Split = Card("split", "分批交付", new[] { Gain(9), CardEffect.NextTurn(DrawCards(1)), Gain(4, FullQueue) });
        private static readonly CardDefinition Oral = Card("oral", "口述记录", new[] { Gain(8), DrawCards(1), PerDraw(2) });
        private static readonly CardDefinition Sign = Card("sign", "展签草稿", new[] { Gain(8), PerDraw(3), Gain(4, LastCard) });
        private static readonly CardDefinition Book = Card("book", "工序本", new[] { Gain(8), CardEffect.MoveCards(DrawPile, DrawPileTop, 1, Basket), DrawCards(1, PreviousEffectMovedCards) });
        private static readonly CardDefinition Schedule = Card("schedule", "工位排班", new[] { Gain(10), CardEffect.NextTurn(CardEffect.ChangeQueueCapacity(1), FirstCard) });
        private static readonly CardDefinition Steps = Card("steps", "工序卡", new[] { Gain(8), CardEffect.PushToQueue(DrawPile, Basket), Gain(4, PreviousEffectPushedCard) });
        private static readonly CardDefinition Check = Card("check", "发货复核", new[] { Gain(9), Earlier(2), Gain(4, LastCard) });
        private static readonly CardDefinition Sample = Card("sample", "返工样件", new[] { Gain(9), CardEffect.ChooseDiscardCard(DrawPileTop), Gain(4, PreviousEffectMovedCards) });
        private static readonly CardDefinition Archive = Card("archive", "手作留档", new[] { Gain(10), DrawCards(1, LastCard), CardEffect.NextTurn(Gain(4), LastCard) });
        private static readonly CardDefinition Batch = Card("batch", "竹料批次", new[] { Gain(8), CardEffect.MoveCards(DrawPile, DrawPileBottom, 1, Basic), DrawCards(1, PreviousEffectMovedCards) });
        private static readonly CardDefinition Feedback = Card("feedback", "客户回访", new[] { Gain(9), Gain(5, FullQueue), CardEffect.NextTurn(Gain(3), FullQueue) });
        private static readonly CardDefinition Repair = Card("repair", "篮沿复修", new[] { Gain(13), Earlier(3) }, keywords: CardKeyword.Emergency);
        private static readonly CardDefinition Backlog = Card("backlog", "返工欠单", Array.Empty<CardEffect>(), keywords: CardKeyword.Curse);
        private static readonly CardDefinition Preorder = Card("preorder", "限量预售", new[] { Gain(13), Later(3), CardEffect.NextTurn(DrawCards(1), FirstCard) }, CardRarity.Rare);
        private static readonly CardDefinition Standard = Card("standard", "工序分段规程", new[] { Gain(14), CardEffect.ChangeQueueCapacity(1), CardEffect.PushToQueue(DrawPile, Basket), Gain(5, PreviousEffectPushedCard) }, CardRarity.Rare);
        private static readonly CardDefinition SharedSchedule = Card("shared_schedule", "社区共用排班", new[] { Gain(14), CardEffect.NextTurn(DrawCards(2)), CardEffect.NextTurn(CardEffect.ChangeQueueCapacity(1)) }, CardRarity.Rare);
        private static readonly CardDefinition Teach = Card("teach", "学徒独立验活", new[] { Gain(12), Earlier(3), Gain(5, LastCard) }, CardRarity.Rare);
        private static readonly CardDefinition MasterBasket = Card("master_basket", "留样茶篮", new[] { Gain(16), Gain(9, FullQueue) }, CardRarity.Rare);
        private static readonly CardDefinition Workshop = Card("workshop", "开放工坊", new[] { Gain(13), DrawCards(2), PerDraw(2) }, CardRarity.Rare);
        private static readonly CardDefinition PublicRegister = Card("public_register", "公开交付表", new[] { Gain(14), Gain(7, FirstCard), CardEffect.NextTurn(Gain(6), FirstCard) }, CardRarity.Rare);
        private static readonly CardDefinition Cooperate = Card("cooperate", "手作与辅工", new[] { Gain(12), CardEffect.PushToQueue(DrawPileTop), Gain(5, PreviousEffectPushedCard) }, CardRarity.Rare);
        private static readonly CardDefinition SecondBench = Card("second_bench", "共用试工桌", new[] { Gain(13), CardEffect.ChooseDiscardCard(DrawPileTop), CardEffect.NextTurn(DrawCards(2), PreviousEffectMovedCards) }, CardRarity.Rare);

        private static readonly FacilityDefinition LimitedOrders = new FacilityDefinition("culture_limited_orders", "限量预售安排",
            FacilityEffect.LossProtection, 7, FacilityEffect.FirstTurnHealthCost, 1);
        private static readonly FacilityDefinition AuxiliaryStandard = new FacilityDefinition("culture_auxiliary_standard", "辅助工序标准",
            FacilityEffect.TurnBenefit, 5, FacilityEffect.OpeningDraw, 1);
        private static readonly FacilityDefinition CommunityShift = new FacilityDefinition("culture_community_shift", "社区轮值",
            FacilityEffect.LaterTurnDraw, 1, FacilityEffect.FirstTurnHealthCost, 2);
        private static readonly FacilityDefinition TrialBench = new FacilityDefinition("culture_trial_bench", "试工桌",
            FacilityEffect.OpeningBenefit, 7, FacilityEffect.FirstTurnHealthCost, 1);
        private static readonly FacilityDefinition OldCustomers = new FacilityDefinition("culture_old_customers", "老客复约",
            FacilityEffect.VictoryRecovery, 6);

        private static CardDefinition Card(string id, string name, CardEffect[] effects,
            CardRarity rarity = CardRarity.Common, CardKeyword keywords = CardKeyword.None)
        {
            string subject = id switch
            {
                "knife" => "knife",
                "ledger" or "book" or "schedule" or "feedback" or "preorder" or "shared_schedule"
                    or "public_register" => "ledger",
                "photo" or "oral" or "sign" or "archive" => "photo",
                "basket" or "sample" or "master_basket" => "basket",
                "review" or "repair" or "teach" or "workshop" or "second_bench" => "weave",
                "prep" or "batch" or "standard" or "cooperate" => "materials",
                "market" or "tag" or "split" or "check" => "shipment",
                "backlog" => "backlog",
                _ => "workbench"
            };
            return new CardDefinition("culture_" + id, name, effects, keywords,
                artworkAddress: $"CardArt/culture/{subject}", rarity: rarity);
        }

        internal static ScenarioDefinition Create(ScenarioDefinition previous)
        {
            var terms = new ScenarioTerms("culture", "青岚竹编", "文化点", "方案", new ScenarioText(
                "你回到青岚镇接手爷爷的竹编工坊。在旧订单、网络爆单和学徒传承之间安排工期，带着能兑现的方案走上工坊开放日的答辩桌。",
                routeTitle: "青岚竹编", battleTitle: "工坊挑战", bossTitle: "工坊发展方案答辩",
                defeatTitle: "暂停接单", defeatDescription: "墙上的接单纸被翻过来，只留了一行联系电话。还愿意上门的客户可以来核退款，工坊暂时腾不出人排新活。你把这批尚未交接的样件分开贴签，小岑在其中一张补上自己的名字。爷爷把未收口的小篮收到没有受潮的柜子里，出门前指着半掩的窗，叫你记得回来时先开它。"),
                healthName: "工坊信誉", bonusName: "方案");
            return LocalBusinessContent.Create(previous, terms, Basic, new[] { Knife, Ledger, Photo },
                new[] { Knife, Ledger, Photo, Basket, Review, Prep, Market, Tag, Split, Oral, Sign, Book, Schedule, Steps, Check, Sample, Archive, Batch, Feedback, Repair },
                new[] { Preorder, Standard, SharedSchedule, Teach, MasterBasket, Workshop, PublicRegister, Cooperate, SecondBench },
                new[] { LimitedOrders, AuxiliaryStandard, CommunityShift, TrialBench, OldCustomers }, Rooms(), ChapterIntro,
                RunReward.RemoveCard("复核并撤下一条旧承诺", "按实际订单和样件撤销已经作废的一项做法。",
                    outcome: "档案员划去作废的一项，在现行记录里留出一行。"));
        }

        private static string ChapterIntro(RouteStage stage) => stage switch
        {
            Middle => "短视频把外地的询价带进了青岚镇。小岑把问得最多的几种尺寸抄上白板，写到最下面，才发现姚姨的茶篮和外地来客的新单挤在同一周。",
            Late => "到2025年，镇里邀工坊办一次开放日，社区、采购方和学徒会来。工坊要拿出可以试行一季的发展方案，还得准备一件能当场拆看、过秤、查到制作者的成品。",
            _ => null
        };

        private static (RunLevelDefinition, RouteStage)[] Rooms() => new[]
        {
            Story(Start, Early, "回镇接棒", "接手工坊", "门槛上的租约",
                "1998年，爷爷递来一根削好的竹篾，叫你看它弯到哪里会起白痕。你没看清，他便把竹篾夹进一只还没收口的小篮。多年后你推门回来，小篮还压在账本上。爷爷把它挪开，问的是房租几号交。\n\n沈守竹去复诊前，把旧工坊钥匙放到桌上。房东只给一周答复，姚姨那十只竹篮也没定交期。里屋压着旧物的竹篮还敞着口，你得先决定从哪里下手。",
                Option("从竹刀学起", "修刀，按爷爷示范的手势试起底。",
                    "你先修好旧竹刀，请爷爷在旁边看你起第一道底。他没替你收尾，只让你把松开的三根篾拆掉重来。"),
                Option("先把交货日写清", "按尺寸整理姚姨的交货单。",
                    "你和姚姨按尺寸重抄订单，把能分两次交的先划出来。她收起原先那张字都磨浅了的纸，留下自己的电话。"),
                Option("先把老工坊的来历问清", "带着照片去文化站查访旧工友。",
                    "你带着老照片去找梁老师。她借出一只档案箱，给了你几个还认得照片里工友的地址。")),
            Story(Event, Early, "回镇接棒", "订单", "赶集卖货",
                "周末集市有人掂着篮沿问价，隔壁塑料筐已经卖掉半车。姚姨问，要是她带着尺寸回来，能不能留到下周取。",
                Option("坚持原价", "保留原来的标价，给来客看承重。",
                    "价牌没改，竹篮卖得慢。下集时有人带来一个旧篮，请你对着篮沿讲这两种收法有什么差别。", insight: 2),
                Option("降价卖", "先把现货卖出去，腾出备料的钱。",
                    "篮子很快出手。回去一算，留下的钱只够买下一批竹料，学徒试工得另找时间。", funds: 10),
                Option("只接定制", "量清口径再报工期。",
                    "摊上只摆样品。姚姨把茶篓口径写给你，两人当场谈清了加宽篮底要多等几天。", card: Tag)),
            Story(Event, Early, "回镇接棒", "手艺", "邻村机器仿品",
                "邻村进了机器，仿竹编样子，价格只有一半。爷爷看了一眼成品，手上劈竹的节奏没有变。",
                Option("不理", "照现有工序继续做货。",
                    "仿品继续在邻村卖，工坊按老工序做，来问价的人少了，回头客还在。", funds: 5),
                Option("买机器试试", "只拿机器试粗裁，留下样件。",
                    "你借机器试做粗裁，下料快了，试着压出的篮底却在承重时松开。爷爷把那个篮底留下，叫下一班先看它哪里散了。", funds: -4, card: Sample),
                Option("做对比展示", "拿手工篮与仿品做承重对照。",
                    "两种篮子并排过秤，围观的人终于知道捏篮沿看什么。姚姨把对比样寄存在摊位，让下次来的人自己试。", card: Basket, insight: 1)),
            Story(Event, Early, "回镇接棒", "手艺", "爷爷的旧伤",
                "爷爷手腕疼，劈竹时停了好几次。老毛病没有声张，竹刀落在砧板上时轻了一瞬。",
                Option("帮爷爷劈竹", "自己试着劈，让爷爷纠正。",
                    "接过劈刀，爷爷坐在旁边指点，手腕暂歇，工序在两人手里接上。", card: Prep),
                Option("劝爷爷休息", "腾出半天让爷爷养手。",
                    "热水和膏药摆上桌，爷爷嘴上嫌麻烦，还是停了半天。", funds: 9),
                Option("把手势画下来", "把每次落刀前的动作画进本子。",
                    "你坐在刀落不到的那一侧，把他下刀前扶竹的手势画进工序本。爷爷拿笔改了一根箭头，约你等他歇好再试。", card: Book, insight: 1)),
            Story(Event, Early, "回镇接棒", "订单", "姚姨的十只茶篮",
                "姚姨来订十只装茶的竹篮。采茶的日子近了，她说先把两只运到茶场就够用。爷爷让你在订单边写清自己能答应什么。",
                Option("接", "留两只先交，其余同规格备料。",
                    "你接下十只，眼下两只先做，后八只按同一尺寸备料。排进日历后，两次试工都得绕开交货日。", funds: 9, card: Backlog, flag: "bamboo-customer-date"),
                Option("不接", "把这一批的采购时间还给姚姨。",
                    "你说明今年接不了，姚姨去邻镇补货，把她自己用惯的样篮留给你，答应下次再议。", insight: 2, card: Basket),
                Option("接但拉长工期", "先交两件，余货验样后另约。",
                    "姚姨同意只把前两只写死日期。余下八只晚一点做，等她试过承重再定最后一批的尺寸。", funds: -2, card: Split, flag: "bamboo-customer-date")),
            Story(Event, Early, "回镇接棒", "传承", "谁来带第一批徒弟",
                "招徒告示还没贴。沈守竹能坐着看人起底，连着纠正几双手就会手疼。梁老师可以借一间教室，想先知道谁来上课、谁来验活。",
                Option("家族师徒", "请爷爷一次带一个人。",
                    "爷爷在旧桌边留一个工位，从认竹开始带。能教得细，下一批报名的人得往后等。", card: Review),
                Option("开放工坊学徒制", "工坊开放报名，留下试工记录。",
                    "招学徒的告示贴出去，年轻人来了又走，有人拍照打卡，也有人留下练起底。", funds: -2, card: Schedule),
                Option("社区合作", "和文化站约场地，把体验与试工分开。",
                    "梁老师借出活动室，排上固定体验课。体验结束后另开试工时段，来体验的人要从头过一遍工序。", insight: 2, flag: "bamboo-shared-shift"),
                Option("双轨协作", "两边先签一张轮值表。",
                    "家里的人负责验手艺，社区帮着排课和备料。第一张排班表很快写满，赶货和带徒的冲突得当面调。", funds: -5, plan: CommunityShift, flag: "bamboo-shared-shift", commitment: "选定后执行社区轮值。")),
            Story(Event, Early, "回镇接棒", "接手工坊", "医院的复诊电话",
                "爷爷住院检查，隔天还要做复诊。房东约的是同一下午，工坊电话里又有人问交货日期。邻居在门外等你回话。",
                Option("陪爷爷去复诊", "暂停半天营业，自己去医院。",
                    "你先去医院，当日工坊暂停接待。房东改约了一次，姚姨等到傍晚才收到你的延期电话。", insight: 2),
                Option("请邻居陪诊，自己留守", "请邻居带病历，自己先签短租。",
                    "邻居带着病历去医院，你签了短租并接完电话。晚上两人对过检查结果，你把下一次陪诊写在排班表上。", funds: 8),
                Option("请老客户帮忙改期", "向老客户逐单说明时间冲突。",
                    "你逐个说明情况。姚姨愿意把取货往后挪，还帮你联系到能代买竹料的人。", card: Feedback, flag: "bamboo-customer-date")),
            Story(Event, Early, "回镇接棒", "档案", "非遗申报通知",
                "文化站请工坊整理工序、传承谱系和影像。爷爷把老箱子搬出来，指着一张合照说其中两个人早已搬走，姓名要再问。",
                Option("认真整理", "分别编号，留出需要走访的空位。",
                    "你按工序把照片和口述分开编号。认不准的名字先空着，梁老师把能帮忙辨认的地址留在档案袋上。", card: Oral),
                Option("先交可核实的材料", "先送去能确认的页。",
                    "你只交已经核实的部分，把缺件和补交日期写在末页。申报先登记，接下来的走访还要留出时间。", funds: 5, insight: 1),
                Option("拉老客户帮忙", "请姚姨带来旧单和照片。",
                    "姚姨送来旧照片和两张带日期的订单。名单上有个称呼仍没人能确认，资料员帮你加了一条待访记录。", card: Photo, insight: 1)),
            Story(Event, Early, "回镇接棒", "档案", "老同学聚会",
                "大学同学聚会，有人问现在做什么。有人说回来做竹编可惜了，桌上的杯子停了一瞬。",
                Option("笑笑不解释", "让大家继续聊自己的近况。",
                    "聚会继续，话题转走，工坊的事没有被展开。", funds: 5),
                Option("认真讲工坊", "听听同学会怎样改排验货。",
                    "你把一周工单摊给同学看。做流程管理的同学替你指出了两次重复验货，你回镇后打算拿小单先试。", card: Steps),
                Option("带竹编展示", "让同学带回样篮试一试。",
                    "你让大家摸同一只篮的底和沿。做设计的同学问能否先拿一个样篮测试尺寸，答应把体验写回来。", card: Feedback)),
            Challenge(Battle, Early, "回镇接棒", "订单", "春节前的订单",
                "三份小单都要在春节前交货，尺寸各不相同。沈守竹翻到旧订单背面，对着上回返工的位置画了一个圈。",
                "出货件逐只过秤并登记，留在墙边的半成品另约日期。姚姨交出耐用尺寸记录或补送一份老客订单。", "几只篮子还没通过承重复核。姚姨先带走合格件，剩下的工期重新约。",
                new[] { Ledger, Split }),
            Challenge(Battle, Early, "回镇接棒", "订单", "赶集前的备货",
                "院里还有一排半成品。你得在集市开门前分清哪几只可以挂牌，哪几只只能带去当样品。",
                "帮忙守摊的人把实际售出的数量抄回来。", "部分货仍只能作样品，备料钱要等下一次集市。",
                new[] { Market, Tag }),
            Challenge(Battle, Early, "回镇接棒", "订单", "租金与订单周转",
                "新租金贴在门边，竹料商也来结上月账。两批货哪一批能先回款，要先对过工序才知道。",
                "账本补上收款和交货日期，留给下一班接着核对。", "回款仍晚于租金，账本在下一次交货旁多了一道待确认的线。",
                new[] { Ledger, Split }),
            Challenge(Battle, Early, "回镇接棒", "传承", "学徒试工",
                "小岑拿自己的练习件来，起底松了一处，拆开后仍想再编。你得拿出一张空桌，把送货和试工分开。",
                "沈守竹留下他批过的练习件。", "试工件还不能交给客户，小岑把松掉的底留下，约下一班再验。",
                new[] { Basket, Review }),
            RewardRoom(Reward, Early, "回镇接棒", "手艺", "旧工具上架",
                "修理铺把校过的工具送回。爷爷在磨刀石旁放了一件只做到一半的篮底。",
                ("领回校过的竹刀", "校验竹刀和新手用料的顺序。", "修理师傅在刀把系了一段布，让新手认得这把是试工用的。",
                    new[] { Knife, Prep }),
                ("带走未收口的样篮", "和爷爷一起看白线标出的松底处。", "沈守竹把容易散开的地方系上白线。",
                    new[] { Basket, Review })),
            RewardRoom(Reward, Early, "回镇接棒", "档案", "文化站的旧档案箱",
                "文化站借来一间小屋，老照片、手写订单和口述登记摊在同一张桌上。",
                ("核对老照片", "请梁老师逐一核对人物和日期。", "梁老师帮你补上能够确认的名字和日期。",
                    new[] { Photo, Oral }),
                ("带走能公开的口述", "只取已经得到授权的文字。", "档案员把同意写进展签的部分另抄一份。",
                    new[] { Sign, Book })),

            Story(Event, Middle, "爆单与两难", "交付", "置顶视频拍什么",
                "上一条短片被转发后，账号有了第一批新关注。小岑准备置顶一条能让新客看懂工坊的视频，请你定镜头先对哪里。",
                Option("拍“爷爷的手”", "拍沈守竹同意示范的动作。",
                    "镜头跟着爷爷的手转到桌边，视频只拍到他点头同意展示的动作。评论里第一次有人问，为什么要把起错的底全拆开。", card: Archive),
                Option("拍“新设计”", "连试制时间一起写进置顶说明。",
                    "新样式先出镜。有人想买同款，小岑把打样时间补进说明，免得别人以为都有现货。", card: Sample),
                Option("拍工坊全景", "先告知能进工坊的时段。",
                    "小岑领新客看过竹料和工位，在视频末尾加了实际能参观的时段。", funds: 6, insight: 1)),
            Story(Event, Middle, "爆单与两难", "订单", "排期先留给谁",
                "外地有一笔大单等你回复，姚姨和几位老客户来问原先的交期。墙上还空着的格子只够排一拨货。",
                Option("先接老客户小单", "先给老客户一份能兑现的日历。",
                    "姚姨拿到确认日期，大单客户转去问别家。你省下临时扩班的钱，短期回款也少了一笔。", card: Feedback, flag: "bamboo-customer-date"),
                Option("先接新客户大单", "只签首批件数，与买方确定验收。",
                    "你争取分批发货，买方同意先看小批样件。两笔老单要重新约期，解释的电话得你自己打。", funds: 10, card: Backlog),
                Option("按顺序来", "公开订单确认日期。",
                    "你贴出按确认时间排的队列。两笔尺寸还没敲定的单子被事主拿来问，下一版得加上确认日期。", card: Schedule, insight: 1)),
            Story(Event, Middle, "爆单与两难", "交付", "产能见顶",
                "手工产能见顶，排期表已经写到三个月后。竹料、半成品和包装挤在工坊各处。",
                Option("先盘库存", "清点木架上各批可交件。",
                    "竹料、半成品、包装先盘清，能交的先交。", funds: 7, card: Batch),
                Option("先排工期", "重排工位，不让两段活都等一张桌。",
                    "工序拆开重排，手工段和辅助段分开走。", card: Schedule),
                Option("请临时工做辅助工序", "让临时工接手分料与包装。",
                    "临时工接手分料和包装，起底与收口仍由能独立验活的人负责。一位老师傅得挪出半天带他们认材料。", funds: -3, card: Steps)),
            Story(Event, Middle, "爆单与两难", "订单", "姚姨问篮子为什么变色",
                "姚姨拍了两只篮子并排的照片，说新篮颜色比旧篮浅。你翻出两份竹料记录，发现两只篮子的深浅确实来自不同批次。",
                Option("解释工艺批次差异", "附材料批次和使用后的色变记录。",
                    "你把竹料批次和使用后的色变一项项写给她。她愿意照常试用，问下一批可否提前让她见样。", card: Batch, insight: 1),
                Option("送小样补偿", "补寄小样，预约第二次验收。",
                    "小样和补偿先寄出，老客户愿意再看一批。", funds: -4, card: Feedback),
                Option("不回复", "把时间留给当前要出货的一批。",
                    "姚姨把这单收下，此后没有续订。小岑把那条留言抄进客户簿，等你改完说明再回访。", funds: -5, insight: 2)),
            Story(Event, Middle, "爆单与两难", "交付", "平台大促邀请",
                "平台邀请参加大促，要求备货量是平时的五倍。活动页的流量和工坊的产能摆在一起。",
                Option("参加", "按活动要求先排满白班与夜班。",
                    "备货量被平台要求抬高，工坊连夜排产，核心工序被挤压。", funds: 12, card: Backlog),
                Option("不参加", "把备货时间留给已接单。",
                    "活动页没有工坊名字，老客户订单照旧慢慢做。", funds: 5),
                Option("只做展示和预约", "只开放看样和候补日期。",
                    "你只申请用活动页展示样品和候补日期。平台给的展位靠后，当天进店的人仍先看到真实交期。", card: Tag, insight: 1)),
            Story(Event, Middle, "爆单与两难", "档案", "工坊招牌",
                "老匾褪色，有人建议换成更国潮的招牌。爷爷说字是老的，看的人得是新的。旧匾靠在门边，新字样摊在桌上。",
                Option("保留旧字", "请爷爷看过旧匾再擦。",
                    "老匾擦净，旧字留在门上，褪色也被保留。", insight: 2),
                Option("重新设计", "换上新样式。",
                    "新招牌、新字体挂上去，路过的人先看见新样子。", funds: -3, card: Sign),
                Option("旧字新框", "保留老字，重做保护框。",
                    "旧字嵌进新框，老匾换了边，字仍是旧的。", funds: -2, card: Archive)),
            Story(Event, Middle, "爆单与两难", "交付", "排满的交付表",
                "一笔外地订单要求同一周发齐。即使没参加平台大促，工坊也已经接不下眼前的询价。小岑在排期表上圈出三处可能拖延的工序，沈守竹把一只拆开的篮底放到圈旁。",
                Option("保留工序，缩减首批", "先拆批并通知接受退款。",
                    "你先打电话申请拆成两批，并开放退款。几位客户等得起，还有人取消，账面立刻少了一笔。", funds: -5, plan: LimitedOrders, commitment: "选定后执行限量预售安排。"),
                Option("把备料与包装分出去", "外协只备料、包装，进场重新验料。",
                    "外协先做裁料和包装，工坊自己做起底、编织、收口。第一批裁料仍有偏差，你扣下两箱重验。", funds: -4, plan: AuxiliaryStandard, commitment: "选定后执行辅助工序标准。"),
                Option("赶交期，先试简化款", "把简化款规格单独发给买方。",
                    "买方愿意收一小批简化样件，你另开规格写明变化。试用时仍有两件松底，老工坊的同款承诺得重新核对。", funds: 10, card: Backlog)),
            Story(Event, Middle, "爆单与两难", "订单", "给等货的人回信",
                "客服簿里有问交期的，也有已经把货退回来的。小岑准备了延期说明和一张补偿表，桌上还有一只专门拆开给客户看的样件。",
                Option("先发真实进度和可公开工序", "拿实物讲清哪一步要重做。",
                    "你拿样件解释哪一步要重做，把承诺改成能逐批核对的日期。几位客户愿意多等一周。", card: Archive, insight: 1),
                Option("先逐单改期或退款", "逐笔核对新日期与退款。",
                    "姚姨帮你核过几位老客的电话。愿意等的人留下新日期，另一些人当晚就收到退款。", funds: -3, card: Feedback, flag: "bamboo-customer-date"),
                Option("分人并行", "公告与逐单联系由不同的人处理。",
                    "小岑负责发说明，你和师傅分头回电话。当天多办了一批，试工却要挪到明晚。", card: Split)),
            Challenge(Battle, Middle, "爆单与两难", "交付", "爆单交付",
                "值班电话响个不停，排期表同一周压了三批货。先清点能经得起检查的件数，再决定能发多少。",
                "打包人按批次签字，未发件逐笔补上可承诺日期。", "未发件挪回待验架，小岑逐批通知改期。",
                new[] { Split, Schedule }),
            Challenge(Battle, Middle, "爆单与两难", "交付", "履约预演",
                "小岑模拟三张同时进来的订单，工友顺着备料、客服、包装一圈走，才发现有一张单打了两次标签。",
                "你们把出错的位置留在白板上，给下一次排班照着试。", "重打的标签先撤下来，值班人在白板上重排备料和包装顺序。",
                new[] { Steps, Check }),
            Challenge(Battle, Middle, "爆单与两难", "手艺", "退货与样件复核",
                "退回的竹器里既有运输损坏，也有篮底松动。工坊备了几件同批样品，准备逐只对尺寸和包装。",
                "小岑登记了可返修和须重做的件数。", "松底与包装破损还没全分开，返修件继续留在复核桌。",
                new[] { Sample, Archive }),
            Challenge(Battle, Middle, "爆单与两难", "手艺", "原料批次核对",
                "新来的竹料外观接近，上手一弯软硬就分开了。仓库只留出半条通道，换班前要把能混用的与待复验的分清。",
                "备料人把两批料的验收卡扎在各自料架上。", "两批料暂不混用，工坊只安排已验的一架。",
                new[] { Batch, Prep }),
            RewardRoom(RareReward, Middle, "爆单与两难", "交付", "贴上第一张交付公示",
                "值班人拿来能上墙的工序表、样件标签和接单簿。有人这一周退过货，也有人一直按期发货。梁老师请大家当场写明哪些能接、谁复核、消息失准时谁负责改。",
                ("把真实交期贴出来", "让买家能查到交期和改期人。", "姚姨帮你逐个过日期，小岑把改期人和通知办法写在末行。",
                    new[] { Preorder, PublicRegister }),
                ("交接手作与辅助工序", "和辅助工序合作方核对验收边界。", "沈守竹把须由师傅验过的环节逐项圈出，外协方在材料验收栏签字。",
                    new[] { Standard, Cooperate }),
                ("约工坊与社区的共用时段", "分开体验、练习与独立工位。", "梁老师拿出空教室时段，小岑区分体验、练习和可独立操作三张名单。",
                    new[] { SharedSchedule, SecondBench })),
            RewardRoom(Reward, Middle, "爆单与两难", "手艺", "收件与返工台",
                "退回件和主动寄来的老篮一起到铺。姚姨让你把用了几年的老篮拆开看，再和本周样品对照。",
                ("留下两批对照样品", "对比破损部位和材料批次。", "姚姨同意留下旧篮一周，供师傅和学徒重测。",
                    new[] { Sample, Batch }),
                ("整理可查的交付记录", "把能对外解释的改期原因归档。", "小岑把客户同意留档的页码抄出来，附上改期原因。",
                    new[] { Check, Archive })),

            Story(Event, Late, "守艺与续作", "档案", "工序本与屏幕",
                "爷爷把旧工序本翻到一页手写尺寸，小岑拿来按批次整理的反馈。纸上是怎么做，屏幕上是人们实际怎么用，两边有一处尺寸对不上。",
                Option("先聊工序本", "把旧尺寸放回相同的使用场景里量。",
                    "爷爷找出最早的样篮，叫你按它重新量过。那页旧尺寸旁多了一行适用范围。", card: Book),
                Option("先聊用户反馈", "把同样的反馈分组再约复测。",
                    "你把相似的使用问题归到一起，小岑约了两位客户带实物回来核对。", card: Feedback),
                Option("两样都摊开", "让纸面尺寸和实物一起过一遍。",
                    "三个人对过纸页、反馈和样件，把要试的改动记在副本，原页签字留存。", funds: -3, card: Check, insight: 1)),
            Story(Event, Late, "守艺与续作", "手艺", "哪些步骤要标在货上",
                "工坊会议要把手作与辅助工序写进商品说明。爷爷要求认料、破篾、起底和收口由师傅检查，合作方想先统一外箱和材料规格。",
                Option("用“手作编号”", "从制作者和批次开始标记。",
                    "每件手作标出制作者和批次。一个旧清单没记全工号，那批要回桌逐件对。", card: Archive, flag: "bamboo-signed-process"),
                Option("用“工序卡”", "把两个工序的职责分开。",
                    "工序卡分手工与辅助两栏。临时工第一晚就看懂了，但单件还得靠值班人补签。", card: Steps),
                Option("两套都用", "出货前核对编号和验活签名。",
                    "编号和工序卡同时启用。小岑能从一个编号查到验活人，出货前也多了一次合并核对。", funds: -4, card: Check, flag: "bamboo-signed-process")),
            Story(Event, Late, "守艺与续作", "传承", "小岑要留在哪张桌",
                "小岑问，这个月能不能少拍两条视频，好把一只篮从起底做到收口。可开放日的讲解只有他排过一遍。",
                Option("给他一段完整练习时间", "替小岑顶一次讲解。",
                    "你替他顶一次讲解。周五小岑明白了自己哪一段总会拉松，把返工的篮底留下等爷爷看。", card: Review),
                Option("请他先把讲解带成", "找另一位学员协助演示。",
                    "小岑把镜头交给另一位学员，自己把完整工序讲了一遍。练习仍约在下周，时间写进了排班。", insight: 2, card: Sign),
                Option("给工位和镜头各留一个固定班", "把代班人一起写上墙。",
                    "小岑拿到两个固定时段。下个订单加急时，谁替他守工位得提前在墙上写清。", funds: -3, card: Schedule)),
            Story(Event, Late, "守艺与续作", "交付", "合作方来访",
                "合作方拿着一只样篮问，能不能按同样尺寸连续交三批。工坊眼下只有两个熟手有空验活。",
                Option("带看核心工序", "请来客看一遍最耗工时的工序。",
                    "他看完起底和收口，同意先试小批，带走了实测时间和抽检要求。", card: Basket),
                Option("只谈方案", "先把三批的工序和责任人列出。",
                    "你先拿出分批排程，把各方负责的工序划在纸面。对方愿意谈价格，还要另约一天看样。", funds: 6, card: Split),
                Option("请爷爷和学徒一起验样", "让小岑当场拆松边并复收。",
                    "爷爷说明哪里能改，小岑当场拆一处松边再收好。合作方把复样日期写进试单。", card: Review, insight: 1)),
            Story(Event, Late, "守艺与续作", "传承", "开放日先请谁入场",
                "院子只够同时搭一个体验桌和一排展架，梁老师问第一场先给谁。旧照片、体验材料和青年夜校的报名册都在手边。",
                Option("青年夜校", "先约能在晚上练习的学员。",
                    "第一场留给下班来的青年，小岑加了一次入门指导。档案展陈要到第二天才摆得齐。", card: Review, insight: 1),
                Option("社区体验日", "体验名单与试工名单分开。",
                    "社区先来摸材料和样件，梁老师登记愿意长期回访的人。想试工的几位另约时间。", insight: 2, flag: "bamboo-shared-shift"),
                Option("守艺三十年", "核实照片人物再揭开展签。",
                    "旧物先展，沈守竹认出照片里早年同工的两个人。小岑征得同意，把名字补在展签上。", card: Oral)),
            Story(Event, Late, "守艺与续作", "答辩", "把哪份方案带上桌",
                "开放日前一周，旧桌上有几份可以各试一季的账。沈守竹请你把谁负责验活、哪些单能接、教人占几个班写进同一页。",
                Option("精品守艺", "以当前可验收的件数接受预约。",
                    "采用限量预售和透明交期，姚姨愿意先订一小批试单。工坊要给候补客户明确答复，接单窗口会缩短。", card: Tag, flag: "bamboo-premium"),
                Option("融合创新", "给两款产品各留一个复核人。",
                    "设经典手作与标准辅工两套产品标识，合作方愿按小批打样签字。两套批次都要有人复核。", card: Steps, flag: "bamboo-fusion"),
                Option("社区活态", "将讲师和课时纳入工坊的账。",
                    "开青年夜校，安排档案与工坊共用，梁老师能借场地。教学占用的工时和讲师报酬写进每月账。", card: Oral, flag: "bamboo-community"),
                Option("双轨协作", "两边拿出一张试行轮班表。",
                    "师徒验活，社区负责组织与备料。两边同意先走一个月，再按实际工时决定能否扩班。", card: Schedule, flag: "bamboo-dual", commitment: "记录双轨试行方案，答辩后按实际工时安排。")),
            Challenge(Battle, Late, "守艺与续作", "手艺", "标准落到工位",
                "工序卡拟好了，第一批货开工前得有人按卡做一遍，看看新手会在哪一步停下来问。",
                "工位实测后改了两处写法，师傅在须手检的项目上签字。", "有一段写法还得由老师傅口头补充，先撤掉那张卡，等实测后再贴。",
                new[] { Steps, Archive }),
            Challenge(Battle, Late, "守艺与续作", "传承", "开放日筹备",
                "来访名单里既有想试编的孩子，也有要摸样篮受力的老客。体验区和展台只隔一条过道，搬货和排队不能撞在一起。",
                "梁老师登记轮值，小岑按体验和看样两条顺序走了一遍。", "体验桌先减少一张，搬货过道和来客分开。",
                new[] { Sign, Schedule }),
            Challenge(Battle, Late, "守艺与续作", "交付", "合作方验收预演",
                "抽来的第三件样品比标签上写的宽了半指。验收队想看是记录抄错还是同批样品都有偏差。",
                "你们追到原工单，分开标记合格批和待复验批。", "未能核对的批次贴上待验标，合作方只带走经确认的样件。",
                new[] { Check, Review }),
            Challenge(Battle, Late, "守艺与续作", "传承", "下一班自己验活",
                "沈守竹今天坐到靠门的位置，只让小岑拿起底样篮给新来的学员看。两人须独立认出一处松底，再把处理办法抄上卡。",
                "小岑把这一回完整做过的工序封进样袋，请爷爷等收工后再签。", "学徒认出了松底，还没能独立收好。师徒留一只篮底给下一班重验。",
                new[] { Basket, Review }),
            RewardRoom(Reward, Late, "守艺与续作", "传承", "开放日的共用桌",
                "文化站把一张可以折起的桌子送进院子，旁边放着展签夹和练习材料。",
                ("把旧物的来历写进展签", "只使用同意公开的口述和照片。", "梁老师带来已经确认可以公开的姓名和照片。",
                    new[] { Sign, Oral }),
                ("把下一季练习约下来", "先确认谁能签下来带班。", "小岑请每位能来带班的人自己在日期后签字。",
                    new[] { Schedule, Review })),
            Challenge(Boss, Late, "守艺与续作", "答辩", "工坊发展方案答辩",
                "开放日最后一场，姚姨把新竹篮拎上桌，放进平时买茶用的砝码。合作方翻到量产那页，问超出工位能力的订单怎么回绝。小岑摆出自己的练习篮和师傅签过的成品，问明年他能不能带第一个来试工的人。沈守竹坐到最后一排，今天没有替谁回答。\n\n手作品质、辅助工序、延期通知和下个月的接班，都得在同一张桌上说清。若还没定案，就先按现场的交期与人手提交一份小批试行稿。",
                "姚姨称过茶篮，梁老师把能试行的日期和负责人写在答辩回执上。",
                "还有几项交付条件未核实。工坊先确认能试行的范围，把其余问题登记到下一次复核。",
                Array.Empty<CardDefinition>(), target: 350),
        };

        internal static (string Title, string Narrative) Ending(RunSession run)
        {
            if (run.EndingOutcome == RunEndingOutcome.BossDefeat)
                return ("撤下预售单",
                    "答辩没拿到联合订单。送检的两批茶篮交期和做法对不上，评审只同意收下样件。你和小岑到门口撤下预售日期，把已经交了订金的人一个个叫回来，先办退款。\n\n" +
                    "姚姨取走自己那只样篮时，指给师徒看哪段篮沿容易松。沈守竹把这句写进工序本，问小岑愿不愿意留下来做一批能按时交的小单。两人把用得上的那张桌擦干净了。");
            var ending = GradedScenarioEnding.PresentationGrade(run) switch
            {
                RunEndingGrade.S => ("下一双手",
                    "答辩后一个月，工坊第一次照公示的日期发齐两批货。姚姨来取茶篮，看见一只小篮还没收口，问是不是爷爷原先留着的那只。小岑说这是他的练习件，给下午来试工的人看。他把爷爷那只挪到旁边，让两只篮口朝上。沈守竹从门边找来一只凳子，坐下之前问小岑今天教什么。小岑指着手边的竹料说，先教人看它弯到哪里会起白痕。"),
                RunEndingGrade.A => ("门照常开",
                    "来年工坊先试做一季小单。姚姨的茶篮照约取走，合作方带走一只复测件，隔月才能回来谈下一批。夜校只排得出两次，梁老师把余下的日期留空。小岑在关门前把自己收得不够紧的篮沿拆了半圈，问爷爷明天哪一班有空来看。爷爷拿铅笔替他圈了一个时段，那一栏旁边还有工钱，清清楚楚。"),
                RunEndingGrade.B => ("留一张工位",
                    "答辩只谈成一份短单，工坊只够留一张熟手能用的桌。来不及做的单办理退款，能出货的几只篮重新核过制作者和工序。小岑把旧工序本上还缺的几步夹了纸条，跟你算下月哪两晚能抽出空。姚姨取走最后一只茶篮，经过门口时问，旧篮松了还能不能拿来修。你翻开本子，给她写下下周的开门时间。"),
                _ => ("暂停接单",
                    "墙上的接单纸被翻过来，只留了一行联系电话。还愿意上门的客户可以来核退款，工坊暂时腾不出人排新活。你把这批尚未交接的样件分开贴签，小岑在其中一张补上自己的名字。爷爷把未收口的小篮收到没有受潮的柜子里，出门前指着半掩的窗，叫你记得回来时先开它。"),
            };
            if (run.Phase == RunPhase.Lost)
                return ending;

            string options = run.HasStoryFlag("bamboo-premium") ? "姚姨帮你核完首批件数，工坊贴出了下一批预售日期。"
                : run.HasStoryFlag("bamboo-fusion") ? "小岑给经典手作和辅工款各开了一页，待复验的货先留在桌上。"
                : run.HasStoryFlag("bamboo-community") ? "夜校先锁定一晚，梁老师把开班日期写进值班簿。"
                : run.HasStoryFlag("bamboo-dual") ? "师傅和文化站各自在一张轮班表上签字，先按能到的人开班。"
                : "试行稿先收一批小单，确认交期后再开下一格。";
            string echo = run.HasStoryFlag("bamboo-customer-date") ? "姚姨带来用过一季的茶篮，在旧工位上又过了一次秤。"
                : run.HasStoryFlag("bamboo-signed-process") ? "有人循着手作编号找到小岑，问松底该从哪根竹篾拆起。"
                : run.HasStoryFlag("bamboo-shared-shift") ? "梁老师把下一次上课的钥匙交给了当班学徒。"
                : string.Empty;
            return (ending.Item1, ending.Item2 + "\n\n" + options + (echo.Length == 0 ? "" : "\n\n" + echo));
        }
    }
}
