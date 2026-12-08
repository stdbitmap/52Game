using System.Collections.Generic;
using System.Linq;
using Game.Contracts;
using Game.Core;
using static Game.Core.MapRoomKind;
using static Game.Core.RouteStage;

namespace Game.Content
{
    internal static class PhasedRouteContent
    {
        internal static RunRouteDefinition Ecology(IReadOnlyList<RunLevelDefinition> previous, bool withPlans = false)
        {
            const string turn = "2005–2007 · 转型和修复";
            const string review = "2008–2010 · 巩固和验收";
            const string recurring = "青溪镇 · 日常巡护";
            var rooms = new List<(RunLevelDefinition, RouteStage)>();
            Add(1, Early);
            Add(11, Middle);
            Add(25, Late);

            Add(2, Early);
            Add(3, Early);
            Add(4, Early | Middle);
            Add(5, Early | Middle);
            Add(6, Early);
            Add(7, Early);
            Add(8, Early | Middle);
            Add(9, Early);
            Add(10, Early | Middle);

            Add(12, Middle);
            Add(13, Middle);
            Add(14, Middle | Late);
            Add(15, Middle | Late);
            Add(16, Middle);
            Add(17, Middle | Late);

            Add(18, Middle | Late);
            Add(19, Late);
            Add(20, Middle | Late);
            Add(21, Late);
            Add(22, Late);
            Add(23, Late);
            Add(24, Late);

            AddWork(Battle, All, recurring, "生态治理", "支沟里的异常水色",
                "巡护员在村边走了多年，很少看不清这条小沟的沟底。今天水一浑，取水的人就跑来看。有说是刚下过雨，有说上游早几天就这样了。等它流进大河再追就难了，巡护员问你能不能陪他往上走。",
                "几条沟都走过了，两处的水色确实不一样。巡护员也不急着说是哪儿来的，隔一天还要回来看。",
                ("汇总支流读数", "把几处取样的时辰一并排出来，找那段最早变浑的水。",
                    "另一条沟来的大半是昨夜的雨。巡护员回家翻出前一次记的水位，跟这回比，确实得分开看。他把自己原先只写了一个「浑」字的那页补了几句。这回说清了哪一股水先到，住在沟下的人知道明天该去哪里等。"),
                ("请巡护员示范取样", "从汇水口往上走，拿瓶子跟着巡护员取一回，看看他在哪里停。",
                    "到岔沟才发现，瓶上两个地点写反了。巡护员换了个记法，下次沿沟走的时候也能按编号找。第二次他不用回头查标签就能认出哪一瓶先取。带路的住户看会了这一处，下次也能先在岔口记个时辰。"),
                ("登记后续复核点", "请常在沟边走的人带路，找几处说法不一的沟口。",
                    "有人领你从石桥底下过去，才找见晴天不出水的那个口。得等一场雨再来。这几天晴，带路的人说先别拿空沟来下结论。他把自己从哪边看得见出水也讲了，下回雨不大时愿意再领一趟。"),
                ("约定支沟巡护", "各村管各村熟的路，发现水变了，先议好去叫谁。",
                    "住得最近的一家肯留人，另外一段还没有。巡护员先试排一回，等有人接这件事，再去两头问。最近的一家只有下午有人，两村便把当天哪一趟先查也定了。没人能顾的那段，先留给接班的人再去敲门。"));
            AddWork(Battle, Late, review, "生态治理", "湿地养护验收",
                "一场雨过后，湿地的水退了，村道上还积着一大片。养护员说那块地得留给水，住户说这条路每天都要走。你们从水位桩挨个看过去，有几处苗也没长住。这次验收完，剩下的活得有人回来接。",
                "住户和养护员一起看过了。蓄得住水的几处先护着，村道边还要再查一次，等下雨了才看得准。",
                ("对照雨季水线", "沿水位桩走，请走村道的人指出哪一段平日就湿，哪一段这回才淹。",
                    "水退了，住户还记得昨天鞋是从哪儿湿的。明天从哪里再量，跟着他们走一遍就有数了。下一回有住户跟着带了把尺，连路边原来最深的地方也量了。养护队照这个数才好问，修哪一段能让人照常过去。"),
                ("请养护队列出工序", "让养护队从坏的桩讲起，什么能先修，什么得等淤泥再退一点。",
                    "师傅原想补苗，走到沟里才发现堵了。他把清沟挪到前头，说先叫补苗的人缓一天来。等沟通了，湿地边一处原以为得挪的桩还能留。补苗的人第二天来试，从师傅先挑出来那片地开始。"),
                ("查阅植被记录", "拿雨前记下的苗地去找一遍。没长住的地方，再看一眼水淹过多高。",
                    "靠下的一排几乎全没站住，往上两步的却活着。那一排重种时得往上挪一点。育苗的人又问湿地另一边能不能照着做。养护员没叫他们急着改，请他雨后去看一趟，那里退水比这一边快。"),
                ("议定养护分工", "问常走村道的人能帮忙看哪段，请养护队把大雨过后的活认下来。",
                    "住户早上能顺路看看村道，补桩的还得叫养护队。两边先分一回，下次要改班还能再说。有几段路两村的人都走过，都觉得该别人先查。你请他们各站一趟从自己村来的路，等试过再定这截算哪一班。"));
            rooms.Add((new RunLevelDefinition(Event, "民生协商", recurring,
                new StoryDefinition("村口公示栏",
                    "巡护员缺个人替班，过来找你。村口木板上纸倒贴满了，平常来看的老人也找不到今天那张。有些是水位，有些是车从几点开始走，还有昨天才送来的取水时辰。他们帮你摁住被风吹起来的角，问这几张是不是都还要看。", new[]
                    {
                        new StoryChoice("帮巡护员接一天班",
                            "照公示栏的路走一天，有住户来报新情况就记下来，傍晚和巡护员碰头。", 5,
                            outcome: "巡护员总算能走一趟另一边的河。你贴回当天的表时，有人在下面等着，想先看早上说的那一处有没有写上。他认过那一处才肯走，赶着去田里之前又问，明天空下的这一格能不能由他来填。巡护员回来才知道，有人愿意替下一班。"),
                        new StoryChoice("把村民留下的记录分门别类",
                            "请常看榜的人辨认地名，把水位、车次、取水时间分开。旧纸上的事也别随手揭了就扔。", 0, insightGain: 2,
                            outcome: "有两个地名，问到老人那儿才知道说的是同一个弯。你把两头都写上，以后拿旧说法来报，也能找着是哪儿。一份少登记的涨水也找回来了。常过桥的人说这两天还看得出水从哪边退，可以领你再走一趟。")
                    })), All));
            rooms.Add((new RunLevelDefinition(Event, "产业转型", review,
                new StoryDefinition("合作社轮值",
                    "合作社接了个急单，收茶那边叫人赶着装包。有人问能不能把今天下地看虫的也叫回来，那两家已经走到茶园了。等结款的人盼着早些发货，轮值的人说前几日才在一垄茶上看见虫，今天也得去。", new[]
                    {
                        new StoryChoice("协助分派茶叶订单",
                            "先把称、包和送货分给各家，能回来的赶这一单，田里的活另约一次补上。", 5,
                            outcome: "赶车前总算称完最后一袋。那几户问到了大概哪天结款。田里的活耽搁了一班，得等第二天再补。装车的人留下来扫完茶末，问下一回来这么多货能不能早一天告诉他。轮值的人得明天再补走一趟，先查虫多的那几垄。"),
                        new StoryChoice("保留轮值并汇编田间记录",
                            "轮值的照常下地，其余几户分批送货。等人回来，再问问他们在哪垄看见虫。", 0, insightGain: 2,
                            outcome: "茶分两回送，有一户跑了两趟。轮值的人又在先前那几垄见到虫，收完工就去提醒了挨着种的两家。有家当天没收到原以为能结的茶钱，收货的人和他另约了看账的日子；田里的几户则约好明早都到那一垄来。")
                    })), Late));
            AddWork(Reward, All, recurring, "生态治理", "巡护器材交接",
                "巡护站清柜子清了半天，找出两把好好的水尺，也有几件当年坏了就没来得及扔的。管钥匙的人认识每一件，来借的人未必知道。他说想带去河边就先挑一挑，别临出门才发现缺了个零件。",
                "能借的归一处，还要修的归一处，柜门上那张旧清单也揭了下来。",
                ("查阅河岸器材簿", "找借还簿看一看上回谁拿过。遇见坏的也问问，别再照样放回去。",
                    "有一件写着还没还，柜子里却放着。问过才知道，有人送回来忘了签名。管钥匙的这才把那行划掉。借的人说上次柜子锁着，他是托邻居还回来的。管钥匙的这才留了个能代签的人，平时下班晚也不必再把东西晾门口。"),
                ("请队员演示检查流程", "出门以前请巡护员试一遍器材，平时不大动的地方，也让他看一下。",
                    "巡护员一扳就发现有个扣松了，找来一个好的换上。他说这一趟能用了，下回出发也要扳一扳。头一次借的人照着做，才知道自己刚进门拿的是那件没修的。两件一齐摆了一会儿，他们把要修的挪到靠里的柜子。"),
                ("抄录巡护手记", "翻翻队里以前怎么记水，趁写的人还在屋里，有看不懂的正好问。",
                    "有一页旁边写着「看过两次」。老巡护说，第一次是早上，第二次等到水退才走。这句没写全，他让你连解释一起抄。队里有个新人原只抄了读数，他听完又回去补写了两处下雨的时辰。老巡护看见纸上能分开两次涨水，说明天可以照它去走。"),
                ("商定器材共用", "碰上大雨大家都想借同几件东西。先议定谁管借还，急用到哪儿去拿。",
                    "几组从最常借的家伙谈起。看柜子的人肯记账，真遇到都要用的时候，再一起试试先给哪一队。有一组提出早上借、傍晚还，好让夜里的人也能用。管柜子的人先留了这一班的空，下一场雨还得看看实际来得几个。"));
            AddWork(Reward, All, recurring, "民生协商", "村务档案开放日",
                "以前到档案室找老照片，要等管柜子的人开门。今天干脆请村民来认他们自己留下的东西。一张照片递过几双手，有人说拍的是桥头，有人说桥早换过，得拿门口那棵树来认。",
                "档案员添了几个地名，也留了几处空着。过阵子再有人来看，还可以补。",
                ("对照村民来信", "找写到同一条沟、同一条巷的信，请当初写的人说说那天到底出了什么事。",
                    "两封信都说路过不去，却隔了三年。写信人认得其中一回是才铺路的那年，档案员在信封上添了日期。两封信放回原处前，写信的人请不要把另一个村的事也并进来。档案员把两家的地名分开，下一回找就不必再拆开信猜。"),
                ("整理协作名册", "问问名册里的人如今还做不做这份活。有搬走的，问一下原来的邻居。",
                    "有户已经搬到镇西，邻居还知道怎么找。只有一户没问到，档案员说再去村里问，不急着划名。名册上有人不再出工，还肯帮着带路。问完的人没把他们写成同一类，下次来找时，也就知道哪一句该先开口。"),
                ("请记录人解释旧照片", "最难认的照片先拿出来，请之前到过的人从路口和房子认。",
                    "一位老人认的是树。他说树还细的时候，他抱着孩子在下头站过。档案员把地方和年月问清了才写。照片里那家人已经搬走了，老人说孩子也早不认得这张。档案员留了一份给他带回去，过年说不定还能问出那天是哪一家在桥上。"),
                ("约定档案共享", "哪几份可以抄，哪几份借出去怕找不回来，请各村记录的人先议一议。",
                    "几村都想把原件放在本村，索引拿出来给人查。先试一次，有不妥的再改。第一次去借，来的人就在索引上少抄了一个地名。档案员领他找到本村那一份，回来说以后得把村名也写在最前头。"));
            AddWork(Reward, Middle | Late, "2005–2010 · 青溪镇", "产业转型", "小作坊互助会",
                "几个作坊在村里拼了张桌子。茶农拎来两包去年的样茶，竹匠带了还没收边的筐，有位工友说他照着学了一晚上，做的两只筐放下来还是不平。大家凑空看看，有没有什么活能教人，下一次接到多的单能不能匀给别人。",
                "有人肯借工具，有人能带着做几件，先把能找到人的时辰互相留了下来。",
                ("查阅试做样品", "拿起桌上的样品来看看，从还没做完的地方问，哪一步最费事。",
                    "竹匠让你掂掂两个筐，重的那个返过工。两件都留下来，往后来学的人能比较着看。有个新手拿走几根废下来的竹篾，回去照重的那只试。他第二天来时，师傅请他先看看轻的那一个，少绕的一圈正好省了力。"),
                ("记录转岗工序", "让师傅慢一点演示，工友从自己会的地方接上，看还缺哪一步得单独学。",
                    "有一道大家以为工友不会，他拿旧工具做了一遍，师傅反倒学了他的办法。难学的那一步，请他过两天再来。工友出门前把自己以前做活的人也报给师傅，说要再教几个人，有谁正好找得来。两边约了试课，还没答应带满一桌。"),
                ("听茶农谈订货", "问凑过一车货的人，约好哪天走以后，谁赶不上了该跟谁说。",
                    "有回货都上车了，还有一家要等半天。茶农说早一顿饭收到话，大家也能给他留位置。以后要耽搁就早点说。几家约好以后谁先有变动就给跑车的说。做末尾一单的人还担心来不及，听过这趟的事，答应先把能交的那半批发出来。"),
                ("拟定互助排班", "挑各家忙得过来的时候，先试一班教手艺，再留一班互相帮着送货。",
                    "几个师傅愿意把不赶货的下午让出来。哪天出货还会变，他们只先排两回，试过看哪家接得住。没领到能去的班的两户也留了话，忙过地里再来。你先把他们记在后边，第一班做完总得有人再去敲那两家的门。"));

            return new RunRouteDefinition(rooms, EcologyTarget);

            void Add(int formerFloor, RouteStage stages)
            {
                var old = previous[formerFloor - 1];
                string period = stages switch
                {
                    Early => "2001–2004 · 调查和治理",
                    Middle => turn,
                    Late => review,
                    _ => "2001–2010 · 青溪镇"
                };
                var story = withPlans ? EcologyPlans.WithPlans(formerFloor, old.Story) : old.Story;
                rooms.Add((new RunLevelDefinition(old.Kind, old.Topic, period, story,
                    old.Aftermath, old.RewardActionNames, old.PreferredRewardCards,
                    benefitTarget: old.Kind == Boss ? old.BenefitTarget : null,
                    rewardActionDetails: old.RewardActionDetails), stages));
            }

            void AddWork(MapRoomKind kind, RouteStage stages, string period, string topic, string name, string description,
                string aftermath, params (string Name, string Description, string Outcome)[] actions)
            {
                rooms.Add((EcologyRouteExpansion.WorkRoom(kind, period, topic, name, description, aftermath, null, actions), stages));
            }
        }

        internal static RunRouteDefinition WithEcologyEvents(RunDefinition previous)
        {
            CardDefinition Card(string id) => previous.CommonCards.Single(card => card.Id == id);
            var pumpPlan = previous.CommonFacilities.Single(plan => plan.Id == "eco_plan_pump_maintenance");
            var added = new (RunLevelDefinition, RouteStage)[]
            {
                (new RunLevelDefinition(Event, "生态治理", "2001–2004 · 调查和治理",
                    new StoryDefinition("谁家还有井水",
                        "河边几户人家张罗了一早上，还是不敢拿今天的河水做饭。西头有口一直用着的老井，下坡挑水不难，上来那几十级台阶，腿脚不便的人走不了。许婶家的三轮车能送几趟，隔壁村倒有台闲着的泵，借来得有人照看。", new[]
                        {
                            new StoryChoice("用三轮车先送几趟", "先送给走不了台阶的几家。其他住户愿意搭把手，就请他们帮着运。", 5,
                                outcome: "天还没黑，许婶往那段路上跑了三趟。平时最少出门的一户送回来一只空桶，托人说，明早他儿子能接着送。傍晚有人把矮凳搬到坡口，装好水的桶可以先放上头。许婶提醒最里一家的门口三轮进不去，明天得有人端到门前。"),
                            new StoryChoice("借一台泵送井水", "从隔壁村借泵，请两个人先来照看，叫住户到上面来接。", -3,
                                card: Card("eco_borrowed_pump"), outcome: "开泵比约的迟，有人在坡上等了半天，回家时还是提到了水。隔壁村说这台「借来的水泵」眼下用不着，可以留在你们这边应急。有人拿到水也没散，留下来问怎么轮着看泵。隔壁师傅把自己的上工时辰告诉他们，明天开泵以前先到门口找他一趟。")
                        })), Early),
                (new RunLevelDefinition(Event, "产业转型", "2005–2007 · 转型和修复",
                    new StoryDefinition("这一单竹篮",
                        "有人到镇上订一批竹篮，说赶在圩日之前交，就能再谈下一单。竹匠算过，几家一起做倒来得及，只是新搭手的人还没学会收口。一个工友拿来昨天编的篮子，让师傅捏捏看，问这回能不能也算他一份工。", new[]
                        {
                            new StoryChoice("接下整批订单", "先让熟手出货，给新来的工友分几道已经会做的活。", 5,
                                outcome: "篮子赶在开市前送出了，拆伙前几家分了头一笔工钱。新来的工友这回只削了篾，散工时还在问下次能不能学着收口。一个师傅叫他挑只边口不好的篮子，带回去拆一点看看。买家又来问下一批的数，师傅说下回先给他留几只，从头做到尾。"),
                            new StoryChoice("先谈半单试做", "请买家先拿半批，给还不熟手的人匀出一些时间，让师傅带着做。", -2, insightGain: 2,
                                card: Card("eco_temporary_bench"), outcome: "买家先带走半批，剩下的没给准话。有位师傅把自家闲着的「村口临时工作台」腾出来，说工友下班后来练，凳子就在门后。工友后来真去了一趟。头一个做好的篮子还歪，师傅没扔，挂在台边让他下回来接着编。")
                        })), Middle),
                (new RunLevelDefinition(Event, "民生协商", "2008–2010 · 巩固和验收",
                    new StoryDefinition("泵房的钥匙",
                        "看泵的师傅来请假，妻子要去县里复诊，他给她约的是明早头一个号。平时他住得近，谁家地里进水，半夜也是去叫他。现在钥匙在办公室，两个村都用这座泵，各说自己的人手已经排满了。", new[]
                        {
                            new StoryChoice("先找人替这一班", "请会开泵的人顶一晚，让师傅放心去县里，回来再找两个村商量。", 5,
                                outcome: "有位退休工人肯来，看泵的师傅赶上了早班车。第二天他回来取钥匙，顺便带了两只包子，一只说是给昨晚替班的人。下午有人还照旧到师傅家去叫他。替班的人说这回他能来，真要年年守泵，也该有个人知道钥匙平时挂哪儿。"),
                            new StoryChoice("请两个村轮流接班", "让两村各出值班的人，说清出了故障找谁、修理的钱怎么分。", 0, insightGain: 1,
                                facility: pumpPlan, outcome: "两村先对了一遍过去几次开泵的日期，发现有一村跑得勤得多。下周谁来已经有了名字，往后的费用还要谈。「泵站代管协议」有了草稿，你可以带回去继续办。一个村想按用过的次数出钱，另一个说水涨了谁也说不准。两边约好先记一个月，到真要接这份方案时，再把新记的数拿来比。")
                        })), Late)
            };
            return new RunRouteDefinition(previous.Route.Rooms.Concat(added), EcologyTarget);
        }

        internal static RunRouteDefinition WithExpandedEcology(RunDefinition previous) =>
            new RunRouteDefinition(previous.Route.Rooms.Concat(EcologyRouteExpansion.Rooms(previous)), EcologyTarget);

        private static long? EcologyTarget(int floor, int turns) =>
            floor <= 10 ? null : (floor <= 20 ? 30 + 2 * (floor - 10) : 50 + floor - 20) * turns;

        internal static RunRouteDefinition Standard(RunDefinition previous)
        {
            var terms = previous.Scenario;
            var (topic, scenes) = terms.Id switch
            {
                "technology" => ("研发", new[]
                {
                    ("原型首次联调", "借用测试台", "整理试验原始记录", "研发组刚把各模块组装到一起，要尽快找出误差最大的环节。"),
                    ("中试产线联验", "排定共用台架", "对照中试参数", "原型已经送到中试线，研发组同产线工程师核对长时间运行的数据。"),
                    ("现场可靠性复测", "交接维护权限", "审阅验收前报告", "设备已经进入试用，使用方带回现场故障单，请研发组核实复现条件。")
                }),
                "culture" => ("策展", new[]
                {
                    ("首批藏品核对", "走访捐赠者", "移交村镇照片", "筹展组开始清理旧档，把能确认出处的藏品和待核的材料分别登记。"),
                    ("展陈动线试走", "协商借展时段", "交换馆际编目记录", "展陈清单已有雏形，合作馆和本地居民带来补充材料，筹展组重新安排展区。"),
                    ("开幕前陈列复核", "分配口述讲解场次", "收存展后档案", "借展件陆续到场，馆方确认陈列、讲解和归档各有交接人。")
                }),
                _ => ("经营", new[]
                {
                    ("首批订单试运转", "核实供应商交货日", "整理首批交货单", "项目刚接到第一批订单，团队要检验供货、交付和售后能否按约衔接。"),
                    ("仓配扩量检验", "商议共同仓储", "核对扩量报表", "订单数量开始上升，项目组和合作方需要检查库存调拨和回款周期。"),
                    ("合作项目复盘", "确认续约条件", "归档本期经营底稿", "合作方陆续交齐经营数据，团队为期末评审整理履约和回款情况。")
                })
            };
            var rooms = new List<(RunLevelDefinition, RouteStage)>
            {
                (Work(Start, "前期", topic, "出发准备", terms.Text.Briefing), Early),
                (Work(RareReward, "中期", topic, "阶段交接", "各组把阶段成果交到同一张桌上，商量哪些办法值得带进下一阶段。",
                    "查阅交接记录", "听现场小组复盘", "核对后续材料", "议定后续协作"), Middle),
                (Work(Boss, "后期", topic, terms.Text.BossTitle, $"主审方已到场，团队要提交完整的{topic}成果和后续安排。",
                    "整理现场问答", "留存评审记录", "听取使用方反馈", "安排成果交接"), Late),
                (new RunLevelDefinition(Event, topic, "阶段间走访", previous.Stories[0]), All),
                (new RunLevelDefinition(Event, topic, "协作走访", previous.Stories[1]), Middle | Late),
                (Work(Battle, "日常复核", topic, "现场偏差复核", "现场小组收到几份彼此不一致的记录，请你完成抽查并交付可以采用的结果。",
                    "汇总抽查记录", "请现场组说明经过", "抄录复核细节", "议定定期复核"), All),
                (Work(Reward, "日常交接", topic, "共享台账", "各组把近期用过的材料放进共享柜，来访人员可以带走适用于后续工作的条目。",
                    "对照原始台账", "阅读现场便笺", "询问记录人", "商议共享办法"), All)
            };
            for (int index = 0; index < scenes.Length; index++)
            {
                var scene = scenes[index];
                var stage = (RouteStage)(1 << index);
                string period = index == 0 ? "前期" : index == 1 ? "中期" : "后期";
                rooms.Add((Work(Battle, period, topic, scene.Item1, scene.Item4, "核对分组结果", "查看处置记录", "整理执行要点", "约定阶段分工"), stage));
                rooms.Add((Choice(period, topic, scene.Item2, scene.Item4, "到现场协助交接", "先补齐双方记录"), stage));
                rooms.Add((Work(Reward, period, topic, scene.Item3, scene.Item4, "抄录材料索引", "与负责人员核对", "整理后续步骤", "商定经验共享"), stage));
            }
            return new RunRouteDefinition(rooms);
        }

        private static RunLevelDefinition Choice(string period, string topic, string name, string description,
            string support, string record) => new RunLevelDefinition(Event, topic, period,
            new StoryDefinition(name, description, new[]
            {
                new StoryChoice(support, "按现场需求协助完成手头的工作。", 5,
                    outcome: "现场的事情交接顺利，参与的几方愿意为下一步安排提供支持。"),
                new StoryChoice(record, "把各方的原始记录整理后交回。", 0, insightGain: 2,
                    outcome: "几份记录可以相互对照，办公室多了判断后续安排的依据。")
            }));

        private static RunLevelDefinition Work(MapRoomKind kind, string period, string topic, string name,
            string description, params string[] actions) => new RunLevelDefinition(kind, topic, period,
            new StoryDefinition(name, description, new[] { new StoryChoice("查看安排", "按本关任务推进。", 0) }),
            aftermath: "参与各方核对了结果，把可以继续使用的做法留在本次记录里。", rewardActionNames: actions);
    }
}
