using System.Linq;
using Game.Contracts;
using Game.Core;

namespace Game.Content
{
    /// <summary>青溪镇从 2001 至 2010 年的剧情配置与历史版本。</summary>
    internal static class EcologyScenarioContent
    {
        internal static ScenarioDefinition Create(ScenarioDefinition previous)
        {
            var terms = new ScenarioTerms("ecology", "生态", "生态点", "保护区", new ScenarioText(
                "2001年秋，你回到浙北青溪镇，在发展办公室报到。采石场打算再招几十个人，山脚下那条排水沟却一直通到村里的取水口。往后十年，找活的、用水的，都会来敲你这扇门。",
                routeTitle: "青溪镇发展路线", battleTitle: "河湾的第一份记录", bossTitle: "青溪镇的下一步",
                victoryTitle: "青溪镇的新规划通过", defeatTitle: "青溪镇暂停规划",
                defeatDescription:
                    "镇里贴出停办的通知时，办公室还有几个人等回话。有人上周来过，今早特意少做半天工，以为终于能听到个准信。你把原先约好的几件事逐一说给他们听，哪些已经做完，哪些眼下喊不齐人、只能搁下来。一个住户问，先前交来的信还算不算数。你拿出那一叠来信给他看，他翻到自己写的那封，才把从家带来的那一份又折进口袋。\n" +
                    "周师傅是最后离开的一批人。他本来带了两位工友来，说请你听听他们怎么排班。事情停了，两个人也没留下来谈，出门还得赶下一班车。周师傅在门口站了一会儿，告诉你其中一个没领到前几天的工钱，请你把情况记下来，往后镇里再叫人来谈，别让他白跑一趟。你问他能不能代留个地址，他写完想了想，又添了那家白天只有老人，得等下工以后再去。\n" +
                    "第二天你把借来的用具送回去，路上经过河边。许婶在等人一起去看一处沟口，她手里提的篮子刚从集上带回来。看见你，她问这事往后还有谁管。你能找来的那几个人已经各回各处，给不了她日期。她听完把篮子往岸边一放，指给你看哪家一到下雨就得把门口垫高。你们一起走到那家，院门锁着，许婶知道做饭前人会回来，留下自己等。\n" +
                    "关灯以前，你在来信里找到一个地址，落款下面还有一行小字，说家里白天有人，随时可以上门。以前你只抄了问题，没抄这行。如今手上这轮事办不下去了，你把几个没人回过话的门牌抄在信封外。外头还有人踩着天黑前那点亮往家走，你排在最前面的是离办公室最近的那户。",
                victoryDescription:
                    "规划通过，散会时天已经黑了。门一开，周师傅带着几个工友围上来。你念到开春的招工和培训日期，他插了一句。「下晚班再来，赶得上报名吗？」同事翻过值班表，找了支笔，把自己的名字添在那天晚上。\n\n" +
                    "第二天，许婶来抄河岸养护的告示，抄到两村交界处，笔停了。「这一截算谁的？」那段河沟往年谁先看见堵了，谁就下去通。午后，两村各来了几个人，沿河走到天擦黑。回来的时候，许婶那张纸上多了两户人家，涨水时敲哪家的门也写清了。\n\n" +
                    "陈老板把工业园的图带回去重算。开春能招的人比他头一回说的少了些，来报名的工友倒是头一次在告示上看见了每班的工钱。\n\n" +
                    "开春，你赶到学校桥下，小满已经蹲在那级石阶上了。巡河的人向他借了支铅笔，记下水位，随口问他几点到的。\n\n「七点一刻。」小满说，「我看过钟的。」",
                partialVictoryDescription:
                    "散会前，主持人又把明年的开工名单念了一遍。十年定下的目标还差一截，拨下来的钱只够照常巡河，把手头几处工程做完。门口一个工友听到最后，划掉了纸上记着的开工日。\n\n" +
                    "周师傅留下来，请你把还能开的培训班抄一份。「回去一传，怕是连这几班也传没了。」许婶听说年前只来得及清一处沟，赶紧叫住正穿外套的村干部，约好明早带你去看。\n\n" +
                    "办公室里，同事正要卷起墙上的图。你请他等一等，把明年有钱、有人接手的河段一一圈出来。两道铅笔线之间，还空着好长一截。\n\n" +
                    "年关前，小满来还书，问桥下还有没有人量水。你翻开值班表，报了个日子。「上午我有课，下午能去。」他把书往你手里一塞，「我给他们指那级石阶。」"),
                healthName: previous.Terms.HealthName, bonusName: "方案");
            var commonBonuses = new[]
            {
                new FacilityDefinition("foundation", "河岸缓冲带"),
                new FacilityDefinition("support_center", "工人转岗培训"),
                new FacilityDefinition("cooperation_center", "村庄整治协作")
            };
            var rareBonuses = new[]
            {
                new FacilityDefinition("advanced_center", "清洁生产改造"),
                new FacilityDefinition("flagship", "绿色茶叶合作社"),
                new FacilityDefinition("integrated_center", "生态产业共建")
            };

            // 回放旧档时沿用原有套牌和奖励顺序，新开局使用这次的生态牌库。
            var previousBattle = BattleDemoContent.CreateChallenge(terms);
            var previousRoute = RunDemoContent.CreateRun(previousBattle, stories: null, levels: Levels,
                contentRevision: 1, commonBonuses: commonBonuses, rareBonuses: rareBonuses);
            var previousCards = RunDemoContent.CreateRun(terms, EcologyCards.StarterSets, EcologyCards.All, commonBonuses,
                rareBonuses, stories: null, levels: Levels, contentRevision: 2);
            var previousEffects = RunDemoContent.CreateRun(terms, EcologyCards.StarterSets, EcologyCards.All, new[]
            {
                WithEffect(commonBonuses[0], FacilityEffect.OpeningBenefit, 5),
                WithEffect(commonBonuses[1], FacilityEffect.OpeningDraw, 1),
                WithEffect(commonBonuses[2], FacilityEffect.VictoryRecovery, 4)
            }, new[]
            {
                WithEffect(rareBonuses[0], FacilityEffect.QueueCapacity, 1),
                WithEffect(rareBonuses[1], FacilityEffect.TurnBenefit, 4),
                WithEffect(rareBonuses[2], FacilityEffect.LossProtection, 10)
            }, stories: null, levels: Levels.Select(EcologyEventEffects.Configure), contentRevision: 3);
            var choices = Levels[0].Story.Choices;
            var opening = new[]
            {
                new StoryChoice(choices[1].Name, choices[1].Description, 0,
                    outcome: "许婶在桥头朝你招手。沿河走了两户，她停在一扇矮门前。门框上有三道水印，最上面那道齐着门闩。\n\n「下回涨水，从我家看起。」屋主说完，探出半个身子往巷里指，「里头还有两家，门槛比我这儿还低。」你把两家都添在许婶画的路上，约好再来。"),
                new StoryChoice(choices[0].Name, choices[0].Description, 0,
                    outcome: "周师傅一把拉住你，等运料车掉过头才领你过马路。交班铃一响，他把两班的工友都叫住了。\n\n有人回去拿设备本，有人摊开旧班表。一个赶回家吃饭的工友在纸角留了名字。「你晚上来。我给你算算，少开一班机，我家一个月少多少钱。」")
            };
            var previousProgression = RunDemoContent.WithProgression(previousEffects, EcologyCards.InnateOpeners,
                previousEffects.Levels.Select((level, index) =>
                    index == 4 ? NightShiftReport(level) : EcologyEventEffects.WithAftermath(level, index)),
                opening);
            var previousVaried = RunDemoContent.WithVariedChallenges(previousProgression);
            var previousGrouped = RunDemoContent.WithVariedChallenges(previousVaried, groupRewardOptions: true);
            var adjustedCards = previousGrouped.CommonCards.Concat(previousGrouped.RareCards)
                .ToDictionary(card => card.Id, EcologyCards.WithCombos);
            CardDefinition AdjustCard(CardDefinition card) => adjustedCards[card.Id];
            var previousBalance = RunDemoContent.WithEncounterPressure(previousGrouped,
                previousGrouped.Levels.Select((level, index) => EcologyEventEffects.WithBalance(level, index, AdjustCard)),
                AdjustCard, EcologyEventEffects.BalanceBonus);
            var previousLean = RunDemoContent.WithLeanStarters(previousBalance, "走访便笺",
                RunReward.RemoveCard("请联席会撤下一项旧案", "有一项旧安排挂了太久，没人能分出手来做。请各村商量撤掉哪一项。",
                    outcome: "几边都同意撤一项。记事员把笔递过来，等你指出是哪一项再划。还有人舍不得做过一半的那项活，说前些年为这事真有人来搭过手。大家说好了留原来的记录。要是往后还有人肯重做，至少知道到了哪一步。"),
                previousBalance.StarterSets.Select(set => set.Cards[0]).ToArray(),
                levels: previousBalance.Levels.Select(EcologyEventEffects.WithCurses),
                basicCardArtworkAddress: EcologyCards.ArtworkAddress("ecology_starter_notes"));
            var previousLateBalance = previousLean.WithRevisedLevels(previousLean.Levels.Select(WithLateBattleTarget));
            var previousPackages = previousLateBalance.WithRewardPackages();
            var previousPhased = previousPackages.WithPhasedRoute(PhasedRouteContent.Ecology(previousPackages.Levels));
            var previousManual = previousPhased.WithManualPlans(EcologyPlans.AddCommon(previousPhased.CommonFacilities),
                EcologyPlans.AddRare(previousPhased.RareFacilities), PhasedRouteContent.Ecology(previousPackages.Levels, withPlans: true));
            var previousEvents = previousManual.WithPhasedRoute(PhasedRouteContent.WithEcologyEvents(previousManual));
            var previousPileRules = EcologyCards.WithPileRules(previousEvents);
            var run = previousPileRules.WithPhasedRoute(PhasedRouteContent.WithExpandedEcology(previousPileRules));
            var battle = new ChallengeDefinition(terms, 3, 60, 5, run.StarterSets[0].Cards);
            return new ScenarioDefinition(run, battle, previousPileRules, previousEvents, previousManual, previousPhased, previousPackages, previousLateBalance, previousLean, previousBalance, previousGrouped, previousVaried, previousProgression, previousEffects, previousCards,
                previousRoute, previous.FindRun(0));
        }

        private static RunLevelDefinition WithLateBattleTarget(RunLevelDefinition level, int index)
        {
            // 各关的目标按实际回合数校准。两回合的牌序波动比长关卡更明显。
            int target = (index + 1) switch
            {
                14 => 44,
                17 => 222,
                19 => 116,
                20 => 170,
                23 => 117,
                25 => 328,
                _ => 0
            };
            return target == 0 ? level : new RunLevelDefinition(level.Kind, level.Topic, level.Period, level.Story,
                level.Aftermath, level.RewardActionNames, level.PreferredRewardCards, benefitTarget: target,
                rewardActionDetails: level.RewardActionDetails);
        }

        private static RunLevelDefinition NightShiftReport(RunLevelDefinition level) =>
            new RunLevelDefinition(level.Kind, level.Topic, level.Period,
                StoryDefinition.WithFixedCard(level.Name,
                    level.Story.Description, EcologyCards.DustControl,
                    outcome: "散会时周师傅叫住你，递来夜班用的喷淋操作单。他说早开这么一会儿，换衣服的时候脸上就没那么多灰了。这张「夜间抑尘」他还抄了一份给下一班，你手上的是原件。散会时一个住户还站在屋檐下等。周师傅告诉她工友什么时候试过，请她那几天再看看窗台，有灰随时来叫他。"));

        private static FacilityDefinition WithEffect(FacilityDefinition bonus, FacilityEffect effect, int amount) =>
            new FacilityDefinition(bonus.Id, bonus.Name, effect, amount);

        // 原稿的选择关口按时间排列，补充过渡事件填满路线。第 1、11、25 层保留固定房间。
        private static readonly RunLevelDefinition[] Levels =
        {
            Level(MapRoomKind.Start, "民生协商", "2001年秋", "回乡报到",
                "「去矿上的路，还认得吧？」\n\n同事递来一张用工名单。头一个名字你就认得，周师傅，以前常捎你一程。名单底下压着封信，许婶从下游捎来的，信纸背面还画了条去河边的小路。\n\n「周师傅一会儿交班。许婶说你要是去，她在桥头等。」",
                "去采石场找周师傅。赶在交班的时候到，能见着两班的人。",
                "到下游找许婶。请她带你走一趟，看沿河几户平日从哪儿取水。"),
            Level(MapRoomKind.Event, "产业转型", "2001年冬", "山脚下的新矿场",
                "陈老板在图上圈出镇北那片坡地。采石场能往这边扩，今年就能再招几十个人。周师傅替邻居问，几号来报名？\n\n许婶把图举到窗前。「这条沟呢？」细细的一条蓝线，画到纸边就断了。她用指头往窗外一指。再往下走，就是村里的取水口。",
                "镇北坡地划给采石场，开工后每季都得抽人巡检。",
                "采石场得往回退，头一批能招的人也要少些。"),
            Level(MapRoomKind.Battle, "生态治理", "2002年春", "河湾的第一份记录",
                "小满拎着两只玻璃瓶来找你，裤脚还是湿的。一瓶清，一瓶浑。「这瓶在上游灌的，这瓶在学校桥下。同一条河呀。」\n\n你问他两瓶水隔了多久取的，他挠挠头。办公室只借到一套取样用具。下一场雨来之前，得沿着他走过的路再取一回，把地点和时辰都记上。",
                "先取学校桥下和村口的样，告诉附近住户当天查到了什么。",
                "再往厂里走一段，把排口和上游也取上，回来一起比。"),
            Level(MapRoomKind.Battle, "生态治理", "2002年夏", "排进河里的污水",
                "河沟里的水从水泥厂出来，到桥边已经发黑，走过去的人都闻得到。陈老板找过装设备的人，拿到报价单以后在厂里算了一夜，说真动工大概得停一阵。周师傅等他说完，问了一句「停几天你先说个数，我回去也好跟人讲。」",
                "先让车间照常排班，和厂方说定分几次改、每次哪天做完。",
                "请厂里先装处理设备，查过再复产。镇里帮着问改造的钱从哪儿出。"),
            Level(MapRoomKind.Event, "民生协商", "2002年冬", "夜班里的烟尘",
                "靠厂墙住的一家人吃过晚饭就关窗，第二天窗台上还是有灰。周师傅说他们下夜班也得洗两遍头，有人试过早一点开喷淋，灰确实少些。碰头会特意约在晚上，白天来过的住户回去吃口饭，还要再来一趟。",
                "请两边把记下的时辰和工序对一对，再到厂里核实。",
                "同厂方定一个夜里检查的日子，把消息先告诉住户。"),
            Level(MapRoomKind.Event, "产业转型", "2003年秋", "先开工，还是先评估？",
                "外地来的加工厂想趁晴天平地，连谁来开挖机都叫好了。照刚施行的环评法，厂址要先评估，等做完这几天的活多半得另约。村里还有个问题没问到人，图上压在厂界下面的那条沟，夏天照旧要给地里送水。",
                "让工友先进场平地，排水和手续稍后再补。",
                "请勘查员沿沟走一趟。厂址若要改，工友得另等开工日。"),
            Level(MapRoomKind.Reward, "民生协商", "2003年冬", "村庄应该先改变什么？",
                "村里借「千村示范、万村整治」工程报上去几件事，批来的钱得分着花。有人画好了新广场，从路上经过就能看见文化墙。也有人说，自家后窗还是对着一条臭沟，天一热连饭都不想在家吃。村干部带你去看，两处隔了一条巷。",
                "把头一笔钱用在广场、文化墙和村口的路上。",
                "先修厕所、设垃圾收集点，把住户天天挨着的沟清出来。"),
            Level(MapRoomKind.Battle, "生态治理", "2004年春", "竹林边的防护带",
                "货车过矿道那个弯，后轮常压到沟沿。有个司机下车指给你看，前面窄，装满了只能这么转。竹林里倒不缺沟，缺的是能拦住泥的地方，一场急雨过后，最下面那几根竹子脚边全是泥。",
                "沿原车道把弯口和边沟修好，先让运料车照常走。",
                "另找一条能掉头的路，贴着竹林和河的那段留出防护带。"),
            Level(MapRoomKind.Battle, "生态治理", "2004年夏", "河里的鱼不见了",
                "小满说河滩上死了鱼，起先办公室还当只有两三条，到了岸边才看见捞不上来的都卡在草里。陈老板担心外头只听说是厂里干的，想等来源查清再放消息。许婶拦着几个正要下去打水的人，问你今天总得先让他们知道什么。",
                "先清理死鱼，查清来源再公布调查情况。",
                "暂停有嫌疑的排污工序，先告诉沿河人家已经查到的情况。"),
            Level(MapRoomKind.Reward, "生态治理", "2004年秋", "排污口清册",
                "巡护员回来问，你说的三号排口，是不是湾里那根没有盖的管？图上还真找不着。厂里的底图比村里的新一点，农户管同一段沟却有两个叫法。要想以后报得明白，还得把各家手里的图拿到岸边认。",
                "从厂里认得清的排口编起，余下的边查边补。",
                "请各村找熟路的人带你走一趟，先把漏掉的排口找出来。"),
            Level(MapRoomKind.RareReward, "民生协商", "2005年春", "山林与工厂圆桌",
                "周师傅头一个到，以为能听到矿上招工的日子。陈老板摊开预算，才听明白这笔钱只够换设备。许婶替几户茶农带了话，雨季前那条渠总得有人修。\n\n「修渠要几个人？」周师傅问。陈老板把预算往旁边挪了挪。主任翻开台历，让大家把能抽身的日子先圈出来。",
                "先定一两件大家都肯帮忙的事，请当事人各留个日期。",
                "分开听就业、改造和河岸的意见，牵涉到哪一户，再去问那一户。"),
            Level(MapRoomKind.Event, "产业转型", "2005年8月", "矿山到底要不要关？",
                "周师傅带了上月的工资单，晚上早一点下班，就能赶来开会。他五十多了，矿上还能干，外头招人的一听岁数往往就没下文。许婶带了两张采石坡的照片，早一张还能看见树。广播里刚讲过安吉余村关矿修山，镇上也有人说「绿水青山就是金山银山」。周师傅说他听懂了，接着问，这个月停下来的话，什么时候能有别的活。",
                "工友先照常上班，等别的活有了着落，再谈哪一片停采。",
                "安排停班的工友学修山、带游客。等到试岗，中间会少几天工钱。"),
            Level(MapRoomKind.Event, "产业转型", "2005年冬", "矿山之外，还能靠什么生活？",
                "陈老板带客商在山上走过一圈，想请他们建度假区。人家车还没开进来，地头上已有人问征不征地了。许婶托人带了样茶和两件竹器，说村里几家愿意一块做货，腾空屋接客也行。她拿不出能招多少人的数，答应先把愿意干的几户叫来。",
                "测绘和施工能雇些人，地里的庄稼能不能赶上收成还难说。",
                "几家先合用货架、拼车送货，看看一趟能卖出多少。"),
            Level(MapRoomKind.Battle, "生态治理", "2006年春", "一条河流的两种命运",
                "工程队说，照他们的图砌水泥岸，入汛前能赶完，村里也好招上几天工。水利员没在办公室争，带你下到滩上，指着树杈间一团发白的水草。去年水到过这儿，他问你，滩地一封，这么多水还往哪儿去。",
                "先做硬护岸，保住眼下受冲刷的河段，按短工期排人。",
                "留几段滩地和湿地给涨水用，沿河住户的污水也分段处理。"),
            Level(MapRoomKind.Reward, "民生协商", "2006年秋", "转岗教室",
                "旧仓库下午才扫完，晚上有人下工就来问课。听说要讲几个月，有个工友又站住了，他只能隔一天来，主要想知道学完有没有活接。村里的修复队和开民宿的人肯来教，暂时还各有各的时间。",
                "先开短训班，给轮班的人挑能赶得上的几个晚上。",
                "请修复队和做接待的人来带课，给学员一点到现场试手的时间。"),
            Level(MapRoomKind.Event, "产业转型", "2007年春", "河边的酒店项目",
                "酒店的图挂在办公室，门口一直有人问招不招人。夜里下起雨，许婶带住在低处的两家人来，说那一片现在下雨就积水，客房再多，排水往哪儿去？酒店方说要是把楼往里挪，能盖的房间少了，原先报的岗位也得往下减。",
                "先让酒店照现有图筹建，排水问题和低处住户接着谈。",
                "把河边的地留出来。客房要少盖几间，能招多少人也得重算。"),
            Level(MapRoomKind.Battle, "生态治理", "2007年秋", "废弃矿山的新用途",
                "旧采面的车道看着平整，下过雨才知道哪处泥会淌过车轮。熟路的工友说，再往里有块石头还开得动，路和机器也都能用。修复队想先把裸坡稳住，等有安全的路，再让附近学校领学生进来看看。",
                "沿旧车道去看还有哪一块能采，估一估能留下多少活。",
                "先拿本地苗木固坡，再从路况稳的几段找一条能走的线。"),
            Level(MapRoomKind.Event, "民生协商", "2008年春", "茶园水源议事会",
                "天旱了半个月，茶农守着闸，说苗刚栽下去，多浇一会儿就走。下游的人跑上来找，说昨天等到天黑，自家的沟也没见水。许婶平日也种茶，她昨儿守到最晚，知道有几户现在还说不准自己几点该到。",
                "茶农照常浇新苗，下游轮到时，水可能又不够了。",
                "两边一起定开闸时间，把这一周每天的水位贴在渠口。"),
            Level(MapRoomKind.Battle, "产业转型", "2008年夏", "一份新的投资合同",
                "新厂拿来的合同里，开多少工资、要招几个人都有数，废水怎么处理只写了几行。水污染防治法刚修订过，管排水的人想把回用和试产检查写进去。企业负责人拿着笔把那一页折了个角，问能不能少上一套设备，别的镇还在等他回信。",
                "先签下合同把企业留下，处理设备等下一次谈。",
                "把清洁工艺、回用水和排放检查补进合同，照条款查过再投产。"),
            Level(MapRoomKind.Battle, "民生协商", "2008年秋", "一场突如其来的暴雨",
                "雨连着下，半夜有人来叫门，说堂屋里已经进水了。人先安顿下，工程队才来看，觉得能先筑一道墙挡几家。水利员想把经常进水的地段和能蓄水的地方一起画出来。住低处的人也在听，有人问得很实在，真要搬，补多少、能搬到哪里。",
                "给受淹最急的一段先筑防洪墙，把进出和日常生产恢复起来。",
                "留出湿地和蓄洪地，同危险地段的住户谈补偿和安置。"),
            Level(MapRoomKind.Reward, "产业转型", "2009年春", "茶叶还能卖出好价钱吗？",
                "来收茶的人这回压了价，许婶问是炒得不好，还是外头好茶太多，人家只说明天再来。农技员劝几户试着少下点肥和药，一块做一回样，让买家挑。做过两季茶生意的都知道，样做得再好，也得先撑过这季的成本。",
                "照旧照料茶园，先把定下来的订单交齐。",
                "凑几户一块做样，记下施肥、防虫和出茶的差别，再送去评。"),
            Level(MapRoomKind.Event, "民生协商", "2009年夏", "游客越来越多，是好事吗？",
                "看茶园的人多了，上周末两辆大巴在村口谁都让不开。许婶那天卖茶卖得好，收摊回来又从沟里夹出好几个饭盒。开民宿的说，车停远了客人要自己找路。住在路口的人请他周日来家里看上一眼，孩子要出门都得从车缝里走。",
                "摊上能多做几笔生意，村里得腾人看路、收拾饭盒。",
                "给村民留出通行的空当，没赶上客车的摊主可能少卖些茶。"),
            Level(MapRoomKind.Battle, "生态治理", "2009年秋", "一条徒步线的边界",
                "招待游客的人拿着一张旧地图来看新步道，图上最省事的一截，已经长了半人高的灌木。导览员昨天试过一脚，脚下是湿的，正好有民宿客人来问能不能去。他想先找个绕行的地方，再告诉人从哪儿上山。",
                "先指给游客已经走得稳的旧路，新线等查过再说。",
                "绕开这片灌木，让几个人先走一回，再去立路牌。"),
            Level(MapRoomKind.Reward, "民生协商", "2010年秋", "十年台账",
                "规划会前，办公室挨村收这十年留下的东西，水位表有的齐，有的只剩半年，搬了家的住户还托人送来一封信。照原样收进册不难，难的是问清明年谁还能管这些事。负责记账的人昨天打了六个电话，有两个得今天到家里去找。",
                "把草稿送回各村，请记过这些事的人找一找错漏。",
                "先去见负责养护的人，把空着的事问清再送去开会。"),
            Level(MapRoomKind.Boss, "产业转型", "2010年冬", "青溪镇的下一步",
                "去开规划会的路上，你在学校桥头碰见小满。他比桥栏杆高出一大截，走下石阶，还是一眼就找到了能伸手够到水的那一级。「这儿现在还有人来量么？」\n\n会场门口，周师傅带着几个刚下工的人等消息。许婶刚跟茶商谈完价，进来时把凳子往里挪了挪，给你留了个位。\n\n明年的钱摆在桌上。工业园和旅游区等着开工，河岸得有人养护，转岗的工友也在等开班。主持人把话筒推到你面前。",
                "让工业园和旅游开发先上，尽快把项目和岗位落下来。",
                "留一部分钱做河岸养护、企业改造、培训和本地产业。"),
        };

        private static RunLevelDefinition Level(MapRoomKind kind, string topic, string period, string title,
            string description, string optionA, string optionB)
        {
            var story = new StoryDefinition(title, description, new[]
            {
                new StoryChoice("方案 A", optionA, 0),
                new StoryChoice("方案 B", optionB, 0)
            });
            return new RunLevelDefinition(kind, topic, period, story);
        }
    }
}
