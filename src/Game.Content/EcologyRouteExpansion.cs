using System.Collections.Generic;
using System.Linq;
using Game.Contracts;
using Game.Core;
using static Game.Core.MapRoomKind;
using static Game.Core.RouteStage;

namespace Game.Content
{
    internal static class EcologyRouteExpansion
    {
        internal static IEnumerable<(RunLevelDefinition Room, RouteStage Stages)> Rooms(RunDefinition previous)
        {
            CardDefinition Card(string id) => previous.CommonCards.Single(card => card.Id == "eco_" + id);
            FacilityDefinition Plan(string id) => previous.CommonFacilities.Single(plan => plan.Id == id);

            yield return Choice(Early, "民生协商", "第一班运料车",
                "矿场的头班运料车走的是学校门口那条路。守门的老师每天等车开过，再成群把孩子领到对面。周师傅说车上坡慢，晚出门半小时，装车的人也得陪着等。老师请你明早别先去厂里，就在校门口站一会儿。",
                new StoryChoice("把头车往前挪", "请矿场在学生到校前把第一批料运出去，跟司机定一下哪几辆先走。", 4,
                    outcome: "车过去后，老师头一回能按铃开门。中午周师傅过来，说几个装车的人住得远，今天在路上连早饭也没顾上吃。矿上愿意把这几个人先换到第二趟，周末得再跟他们对一遍班。下课时老师从门房出来，请你把分开了的两个时辰写给家长看。"),
                new StoryChoice("上学时绕开校门", "请司机走河堤外边那条远路，学校和村里各找一个人到岔口看几天。", -3, insightGain: 1, card: Card("joint_patrol"),
                    outcome: "头一天有辆空车照老路拐进来，周师傅在路口等着，把车叫住了。跑远路的司机嫌一趟多耗不少油，镇里答应等过一周再算。老师和村里的人每天碰一次头，这份「联合巡护」班表有一份留在学校，另一份由周师傅带去岗亭。"));

            yield return Choice(Early, "生态治理", "河湾的一张网",
                "河湾水浅，几个人靠放网捞点鱼补家用。这几天网里小鱼多，来买鱼的人挑了一回，船还没靠实就走了。有人说先少放几张，有人说索性等鱼大些再捞。在码头修网的人低着头算，他这周还差一笔买米的钱。",
                new StoryChoice("留两处照常下网", "先把网撤离小鱼集中的浅处，留两处给眼下还靠卖鱼的人。", 4,
                    outcome: "留下来的两张网挪到了外湾。有人多走一段路，还是捞到几条能卖的，修网那家总算把钱凑齐了。水浅的地方头两天没人下网，傍晚小鱼还在。也有人来找你，说照这个办法，他家下个月也该轮上一天。"),
                new StoryChoice("先歇一旬，沿湾查一趟", "请常在湾里的人暂时收网，和巡护员分头看看水和鱼群从哪里过。", -3, insightGain: 1, card: Card("river_samples"),
                    outcome: "有两家直到最后才肯收网，说少卖十天鱼也得想法过。巡护员随他们划了一圈，把网边和上游取的「溪流水样」分开做了标记。带路的人记得小鱼常在哪儿挨岸，过两天愿意再来，却也问你十天到了能不能让他们先下一张网。"));

            yield return Choice(Early, "生态治理", "晒谷场后面的沟",
                "晒谷场后头那条沟一堵，水就漫上晾粮的地。有人把水推回沟里，有人刚把衣服洗完，正要再倒一盆。几户人家说每回挖通就好，住在沟底的人却说，通了以后脏水全到自家门前，还是得问水从哪儿来。",
                new StoryChoice("先通沟，把粮挪出来", "请附近几户一起清出堵住的那一截，把今天晾的粮先移到干处。", 4,
                    outcome: "谷子傍晚都搬回去了，有一家还借了两张干席给邻居。沟顺了，低处那户马上就闻见洗衣水的味。他没有拦别人晒谷，第二天还是来找你，说以后挖沟可以叫他来，得另约一天从上面往下走。"),
                new StoryChoice("顺着院墙查洗衣水", "请倒水的几家一同走到沟底，把还能改道的地方找出来。", -2, insightGain: 1, card: Card("outlet_registry"),
                    outcome: "走到第三家，才知道好几户的水原来从同一道墙脚出去。一家肯改，另一家要等老人回来商量。巡护员把顺着院墙查到的几个口写进「排口清册」，也留了两处空白，还得找机会进院子从里面看。"));

            yield return RewardRoom(Early, "生态治理", "学校的自然角",
                "班上收了几个玻璃瓶，瓶上写着孩子们来学校路上经过的地方。老师想在走廊摆一张桌，让他们每隔几天从同一处再取一次水。家长有人肯带路，也有人怕孩子光顾着往岸边跑，已经来问了两回。",
                new[] { "river_samples", "outlet_registry", "bank_survey", "repeat_sampling", "publish_readings", "monitoring_rota", "joint_patrol", "wetland_care", "tea_soil" },
                ("跟孩子认回取水点", "请他们从自己的上学路说起，把不方便下去的点先挪到岸上能看见的位置。",
                    "有个孩子一直说自己在桥底下取的，领着大家一走才看见，他站的其实是桥东的石坎。老师请他在瓶上改了地名。家长后来也来看了一眼，说这处不用走下陡坡，他可以顺路陪人来。"),
                ("隔半天再看一瓶", "请老师找同一处不同时辰的两瓶水，问问学生为什么有时看起来不同。",
                    "几个孩子原以为那瓶浑水放一会儿就能变得和早上的一样。放到午后，底下果然有了泥，颜色却还不同。老师让他们先把下雨的时辰补在纸上，说过两天还想再做一回。"),
                ("把样瓶摆到走廊", "让班里把瓶上能确定的地点和日子写大一点，趁家长来接人时请他们认一认。",
                    "傍晚走廊里多站了几个人。一位家长才知道，孩子写的「小河」是自家后墙外那条沟。他说这几天正好能陪着再去一次，也能指给班里看，为什么同一处早晚的水会差那么多。"),
                ("约两位愿意带路的家长", "先谈每回从哪里走、谁在岸上等，把大人不能陪的时辰空出来。",
                    "有两家肯轮着来，一家只能星期六。老师说先把手边能做的排出来，其他时候就在桥上看，别领着孩子往下走。你拿到了试排的名单和走法，学校请给名单上的人各留一份。"));

            yield return Choice(Middle, "民生协商", "夜校的车钱",
                "镇里有一班转岗课开在晚上，村里最后一趟车却早半个钟头走。一个在采石场跑车的工友来了两次，第三次托人捎话说，回去要么步行，要么自己掏钱搭三轮。一问才知道，好几个没来的人也是为了这件事。",
                new StoryChoice("把课往前挪半个钟头", "让赶车的人照常来，来得迟的工友由师傅另约一次补做。", 4,
                    outcome: "课挪完，村里那几个工友又出现在靠门的一排。另有两个从晚班过来的只能赶上后半堂，师傅答应周六给他们再讲一遍。散课时有人回去赶车，走到门口还回头问，教室的扳手能不能先借一夜，第二天在家试试。"),
                new StoryChoice("给最远的两村凑一趟车", "按原来的时辰上课，请常跑镇上的司机顺路接送，先试一个月。", -3, card: Card("retraining"),
                    outcome: "头一晚车只坐了半满，镇里还得补司机那趟油钱。过几天，住得最远的人也来齐了，师傅索性把几次课的用具和练法写成「转岗课堂」讲义。司机把接人的地方添在最后，说今后还有别人来问，别让他们白等在老车站。"));

            yield return Choice(Middle, "产业转型", "旧仓库的租约",
                "闲了半年的仓库终于有人来问。木料商想整间租，租金愿意一次付。镇里两个做修理的人只想占一半，另一半让刚学手艺的工友来试做。房东两头都见过，账算到最后，说门窗要换，下个月不能再空着。",
                new StoryChoice("先把仓库整间租出", "请木料商按期付租修窗，也问问有没有人能来卸货、修工具。", 5,
                    outcome: "旧窗换掉那天，几位工友来做了半天搬运，木料商当晚就发了钱。两个做修理的人到门口看过，说地上都要堆木头，原来想放机床的地方留不住了。其中一个请你下次见到空门面再来跟他说，他手头还攒着几件没修完的活。"),
                new StoryChoice("留半间给修理和实训", "请商户只租存料的一边，另一边由修理师傅带人做，重新算租钱和工时。", -2, insightGain: 1, facility: Plan("eco_plan_workshop_rotation"),
                    outcome: "木料商少租一半，答应先用两个月，房东催着问另一半谁来付。修理师傅盘过手头的活，肯先垫一点，也想请学徒轮着来。「工段轮岗表」有了草稿，谁看台、谁教新人刚排到第二周，若要接着办，还得拿这张表去同房东算一次。"));

            yield return Choice(Middle, "生态治理", "给苗圃让一畦地",
                "要给裸坡补些本地苗，附近的苗圃育得不够。今年许婶自家茶地边有一畦空着，两个村的人都觉得那里水近，想拿来育一季。帮她管地的侄女却已经买了菜籽，打算卖菜攒钱。去县里订苗也行，育苗的人说得先看看买来的能不能在咱们的坡上长。",
                new StoryChoice("先从县里订苗", "把本地的空地留给原先打算种菜的人，先挑几种县里能送到的苗来试。", 4,
                    outcome: "这畦菜没耽误，许婶的侄女照原来的日子下了种。县里把头一批苗送来，有几棵放到坡上连扎根的土都没有，工友留下活得住的，另外几棵要拿回去问。苗圃那边想再等一场雨，他不肯叫人把剩下的全订了。"),
                new StoryChoice("在本地试半畦", "把菜地和育苗地各留一半，问清谁平日浇水，苗若不成怎么补种菜耽搁的钱。", 0, insightGain: 1, card: Card("native_nursery"),
                    outcome: "许婶的侄女照样种了菜，只比原来少了半畦。她说自己来地里时也可以看一眼苗，叫育苗的人别老往远处跑。师傅用木牌把两边分开，把试下的几种苗记在「青溪乡土苗圃」里。领苗时要不要从这半畦再扩大，等这一季过了再同她谈。"));

            yield return RewardRoom(Middle, "产业转型", "修理铺借半张台",
                "镇西修理铺把几件旧家伙摆到了门口。师傅想腾半张台让人练手，只怕好用的扳手借走就没了。有位做过机修的工友来了两趟，第一次只站在门口看，今天把自己修过的一只泵带来了。",
                new[] { "factory_inspection", "retraining", "temporary_bench", "staged_relocation", "dust_control", "site_review", "mine_drainage", "joint_patrol", "borrowed_pump" },
                ("看一只旧泵怎么修回来", "请工友从发现坏的地方说起，师傅在旁边看看有什么步骤值得教给别人。",
                    "工友最早以为泵得换件，拆到一半才发现是旧的地方松了。他试给店里的人看，师傅点头，说这笔修理钱可以省下。那只泵在台上试响两回以后，附近来借过泵的人还想问，家里的坏机器能不能也带来看看。"),
                ("看看哪些工具能借", "和师傅分清哪些得留在店里用，哪些拿回家也能练，借走了怎么找得到人。",
                    "师傅留下了最常用的几样，另拿一套旧的放在门边。有工友写下自己的名字和回家的时辰，说着急用就来敲门。第二天果然有人来找，他把两把扳手一道借出去，等还回来才知道，修好的是村口那家的自行车。"),
                ("请一个新人上手", "找一件坏了也不心疼的东西，请师傅带着做一遍，让来学的人自己再做一遍。",
                    "新人第一回把两样零件摆反了，师傅没抢过去，叫他拿着拆前画的小图再摆一回。第二回摆好了，他问下工以后还能不能来。师傅说这张台在收铺前都空着，图留在抽屉里就行。"),
                ("商量轮流管工作台", "同工友和店里定一下开台、收工具的时间，看看每班有没有人肯守到最后。",
                    "店里肯把台子留到傍晚，几个工友约好谁最后走，谁把工具点一遍。周末还有一班没人能来，排好的部分先写成草案。师傅拿了个旧盒子盛零件，等人真来开台再把钥匙交给他。"));

            yield return Choice(Late, "生态治理", "滩地的租约",
                "河边一段地好几年都租给人种菜。小水来了能过去，水一大，菜地的矮埂会把水往村路那边赶。租地的两家今年种子已经买了，希望再种一季。住在路边的人说，上回进水自己光换门板就花了小半个月工钱。",
                new StoryChoice("让他们收完这一季", "把最挡水的几道埂先撤下来，同两家说清秋收以后再谈下一年的租。", 4,
                    outcome: "租地的人留住了已经下种的菜，答应靠路那一边不再垒高。住户看着他们铲去一段埂，愿意先等这季收完。春雨来的几次水没有过门槛，但村里也没人敢说大雨一定进不来，等菜收了还得原处再量一趟。"),
                new StoryChoice("退租，把地留给河水", "同两家算种子和已做的工，问能不能把滩地连起来，让水涨时有地方去。", -3, facility: Plan("foundation"),
                    outcome: "两家最后同意退出最洼的那几畦，有一家还在等补偿到账。水利员踩着旧菜埂走了一回，把能留草、能过水的地方画进「河岸缓冲带」草案。他问你要是有人接这个方案，先回头跟租地的两家见上一面，别等动工了他们才知道。"));

            yield return Choice(Late, "产业转型", "民宿的洗衣水",
                "周末民宿满了，周一一早，几家一起洗床单。顺路去打水的人发现墙脚的沟浮了一层泡。开民宿的说床单拖到周二也得有人等，拿去镇上的公用洗衣店，一趟来回又要车钱。店里刚好问村里能不能固定凑一车送去。",
                new StoryChoice("先把床单凑一车送镇上", "请接客最多的几家先拼一趟车，把费用按这回各家送的件数算。", 4,
                    outcome: "店里下午把第一车床单送回来，有一家临时添了两件，村里重新算了车钱。原来在院里洗的几户省下半天工，愿意再试一个周末。住在沟下的那家也来说，这天没看见泡沫了，等客人再多的时候还想过来瞧一眼。"),
                new StoryChoice("先查清各家往哪里排", "请几家把要洗的床单先搁一搁，带巡护员沿后墙一户户认下水口。", -2, insightGain: 1, card: Card("monitoring_rota"),
                    outcome: "有家下午要迎客，急得托邻居多送了一趟床单；还有家索性先把住客的到店时辰往后改。巡护员找到了墙根下两道连在一起的水口，把后续谁何时去看写进「轮值监测」。开店的人说，下次看到泡沫也来叫他，他想知道是哪户先洗的。"));

            yield return Choice(Late, "生态治理", "夜里的蛙声",
                "湿地晚上能听见一阵一阵蛙叫，住宿的客人听说了，有人想举着灯去找。导览员说只带到栈道边，十来分钟就回来。养护员守过几夜，知道有个水浅的地方一听见脚步就突然安静，他问再过几周带人来看行不行。",
                new StoryChoice("少带几个人，站在栈道上听", "同导览员把人数和停留的地方说定，孩子也跟大人一起在木板路上等。", 3,
                    outcome: "第一回一共去了六个人，都在木板路上停住。有个孩子等得不耐烦，拉着爸爸的手说想往下去。爸爸叫他再听一会儿，等到大家都不说话，水边慢慢又响起来。导览员把能停的位置说给开民宿的人，周末人多了还得照这个数排。"),
                new StoryChoice("这几周先改在白天走", "请导览员换一段白天能看的路线，夜里先让养护员记下最常听见的几处。", -2, card: Card("wetland_care"),
                    outcome: "有两家客人听说晚上不去了，退了原订的讲解；白天有几家看了新路就跟着走。养护员连着守了三晚，在「湿地养护」本上标出哪一段入夜才响，哪条小路还是有人经过。他请你先把这几处留在图上，到蛙声稀了再回来说夜路怎么走。"));

            yield return RewardRoom(Late, "民生协商", "河边的借伞棚",
                "雨来得急，河边那间原本只歇脚的小棚里，常有走不动的人等家里来接。附近店家干脆放了几把伞，第二天还能在这里还。伞多了，棚下开始漏，落下的东西也没人知道是谁的。管这段路的人过来问，愿不愿意一起把这处收拾一下。",
                new[] { "joint_patrol", "temporary_bench", "village_cleanup", "collection_point", "monitoring_rota", "flood_patrol", "flood_dispatch", "wetland_care", "bank_survey" },
                ("把漏的一侧修上", "问常来歇脚的人那场雨从哪里飘进来，带师傅沿棚顶看一圈。",
                    "一位老人坐回原来的地方，说下雨只要朝里挪一点，便看不见来接他的人。师傅把滴水的一边补了，凳子也往门边挪了些。下一个雨天，老人经过时又试着坐下，抬起头就能看见拐角。"),
                ("替店家理一回借伞的账", "找平日经过棚子的人对一对，哪些伞是大家留的，哪些是游客忘的。",
                    "有人认回了孩子的那把伞，拿回去又带来一把旧的，说可以留给别人用。店家把借用和失物分了两个位置。小棚关门前，放在最外面的伞还剩两把，你把这回用上的办法抄给巡路的人。"),
                ("看看雨大时从哪儿走", "问等人来接的住户平日往哪个路口走，跟巡路的人试一段能避开低处的路。",
                    "从棚子到村口还有一截路不能躲雨，路上另有条窄巷，水大时比河边好走。试路的人在巷口停了一会儿，记下有哪家开门早。后来有人来问，他们能说清往哪儿走、路上有哪些地方能等。"),
                ("请附近各家轮流照看", "跟几家邻居数一数平时要做的事，先排上大家能抽出空的时辰。",
                    "卖茶的早上能来，开饭馆的只答应打烊以后。有家愿意雨后帮着扫一扫，却不常见到人。你拿到的草案按他们各自能做的来排，等再下场雨，先看关门前还缺哪一班。"));
        }

        private static (RunLevelDefinition, RouteStage) Choice(RouteStage stage, string topic, string name,
            string description, params StoryChoice[] choices) =>
            (new RunLevelDefinition(Event, topic, Period(stage), new StoryDefinition(name, description, choices)), stage);

        private static (RunLevelDefinition, RouteStage) RewardRoom(RouteStage stage, string topic, string name,
            string description, string[] cardNames, params (string Name, string Description, string Outcome)[] actions) =>
            (WorkRoom(Reward, Period(stage), topic, name, description, null,
                cardNames.Select(card => "eco_" + card), actions), stage);

        internal static RunLevelDefinition WorkRoom(MapRoomKind kind, string period, string topic, string name,
            string description, string aftermath, IEnumerable<string> preferredRewardCards,
            params (string Name, string Description, string Outcome)[] actions) =>
            new RunLevelDefinition(kind, topic, period,
                new StoryDefinition(name, description, new[] { new StoryChoice("查看安排", description, 0) }), aftermath,
                actions.Select(action => action.Name), preferredRewardCards,
                rewardActionDetails: actions.Select(action => (action.Description, action.Outcome)));

        private static string Period(RouteStage stage) => stage switch
        {
            Early => "2001–2004 · 调查和治理",
            Middle => "2005–2007 · 转型和修复",
            _ => "2008–2010 · 巩固和验收"
        };
    }
}
