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
                "2001 年秋，你回到浙北青溪镇，在发展办公室上班。青溪河从矿场和水泥厂边上流过去，到了下游，还有人拿它浇地、做饭。厂里想多招人，沿河的人家来问水。你刚回来，这些人你大多认得，手上的事还得一件件去问。",
                routeTitle: "青溪镇发展路线", battleTitle: "河湾的第一份记录", bossTitle: "青溪镇的下一步",
                victoryTitle: "青溪镇的新规划通过", defeatTitle: "青溪镇暂停规划",
                defeatDescription:
                    "镇里贴出停办的通知时，办公室还有几个人等回话。有人上周来过，今早特意少做半天工，以为终于能听到个准信。你把原先约好的几件事逐一说给他们听，哪些已经做完，哪些眼下喊不齐人、只能搁下来。一个住户问，先前交来的信还算不算数。你拿出那一叠来信给他看，他翻到自己写的那封，才把从家带来的那一份又折进口袋。\n" +
                    "周师傅是最后离开的一批人。他本来带了两位工友来，说请你听听他们怎么排班。事情停了，两个人也没留下来谈，出门还得赶下一班车。周师傅在门口站了一会儿，告诉你其中一个没领到前几天的工钱，请你把情况记下来，往后镇里再叫人来谈，别让他白跑一趟。你问他能不能代留个地址，他写完想了想，又添了那家白天只有老人，得等下工以后再去。\n" +
                    "第二天你把借来的用具送回去，路上经过河边。许婶在等人一起去看一处沟口，她手里提的篮子刚从集上带回来。看见你，她问这事往后还有谁管。你能找来的那几个人已经各回各处，给不了她日期。她听完把篮子往岸边一放，指给你看哪家一到下雨就得把门口垫高。你们一起走到那家，院门锁着，许婶知道做饭前人会回来，留下自己等。\n" +
                    "关灯以前，你在来信里找到一个地址，落款下面还有一行小字，说家里白天有人，随时可以上门。以前你只抄了问题，没抄这行。如今手上这轮事办不下去了，你把几个没人回过话的门牌抄在信封外。外头还有人踩着天黑前那点亮往家走，你排在最前面的是离办公室最近的那户。",
                victoryDescription:
                    "规划通过那天，散会已经很晚了。你以为门外的人都回去了，开门才看见周师傅还站在台阶上，身边有几个刚下工的人。他们来问开春的活。你把用工、培训和河岸养护的日期分开念给他们听。周师傅听到一半，问晚班回来还能不能赶上报名。管这件事的同事本来想答应，翻过班表才发现那晚没人值班，便当场和他另约了一天。\n" +
                    "第二天，办公室把说定的几件事贴到门口。许婶来得早，把养护那一栏抄下来，又指着一段没有写全的河岸问，这一头由谁来管？那一段在两个村中间，往年谁先看见堵了就谁去通。两村的人到午后才凑齐，等你陪他们沿河走过一趟，才定下平日谁看哪一段，水涨了又到哪家叫人。回程碰到个背着锄头的人，跟你们问明白日子，说这回他还能来搭半天手。\n" +
                    "桌上那份大项目的图还在。陈老板来取回去重算，说原先报的岗位不能全算数，你请他下次带上能兑现的那几项。茶叶还是有人压价，许婶不想在会上白应下一个卖价，回去找肯合送货的几户，把春茶头一趟的车先约了。新规划上写的事，有些得等来年才知道行不行。先能做的这几件，镇里给了钱，也有人肯照各自答应的时辰来。\n" +
                    "开春再到学校桥下，小满比你先来，正蹲在旧石阶上看水。负责巡查的人照约到了，跟他借了铅笔，在本上写下头一笔。他问隔几天来，小满说自己放学都从这里过，哪天水涨了，可以先到办公室说一声。说完他把铅笔要回去，书包一背就上学去了。",
                partialVictoryDescription:
                    "最后一轮会开完，十年定下的数还差一截。门口有人等着听开春有什么活，主持人翻到已经定下的那一页，把能开工的地方慢慢念了一遍。说到后头几个项目，他停住了，说明年第一笔钱要先用在照常巡河和手头还在做的工程上。余下几项得重算，一时开不了。有人低头在手里那张纸上划了一道，他本来打听好了哪天来做工，现在得先另找一段活。\n" +
                    "周师傅没有立刻走。他把已经定下的培训日期认了一遍，请你给工友另抄一份，免得回去一传，连那些真能开的班也说成停了。许婶问到河边那一段，知道年前只来得及清一处沟，便去叫住正在穿外套的村干部，两人约了个白天先带你去看。隔了几天你们到了那儿，旁边正有人提水。她听明白修到哪里为止，说明年再来谈的时候，也带她到这里站一站，平时哪里过不去，她能指给你看。\n" +
                    "回到办公室，管账的同事正在收墙上的图。他问过年还要不要这张，你请他先别卷。你们把明年已经有人接手的地方用铅笔圈起来，空着的仍留原样。有两项工程原想一并做，算到后来实在凑不齐，往后也要逐项拿出来讲。几个村各拿回一份小些的图。有人要走时特地问，村里的意见如果纸上写不清，还能不能自己来一趟。你和他定了办公室有人在的日子。\n" +
                    "年关前，小满来还一本书，顺道问桥下还有没有人量水。你把下一回去的日期告诉他。他说那天上午要上课，下午可以过去给来查的人指石阶。你们没有多站，天快黑了，下游还有一户等你送修沟的消息。"),
                healthName: "民意", bonusName: "方案");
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
                    outcome: "许婶先带你认了两家常去提水的人。涨水那会儿，水印留到了他们院墙上。有人愿意每天经过时看一眼，你们约好下回来时在哪儿等。许婶怕你从错的路下去，又折回去指了一遍。回去时你发现有家院门比别处低出一级。主人说下回涨水可以从他家先看，也得带上住在更里边的两家。"),
                new StoryChoice(choices[0].Name, choices[0].Description, 0,
                    outcome: "去得巧，夜班正要进岗。周师傅叫你先别往路当中站，等运料车掉过头才领你进去。几个人愿意把旧班表和设备本找出来，下回再讲哪道工序可以换，哪些班一停家里就少一份钱。回来时碰到早班的人刚下工，有人赶着去吃饭，还留下个名字，说夜里有空，几班的工钱下次能算给你听。")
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
                "报到那天，同事问你还认不认得去矿上的路。你说认得，他把矿上的用工名单递过来，又说河边也来了信，写信的人姓许。两摞纸都在你桌上，他要去开会，临出门说「你先去听听也好。他们来过几趟了，坐下谈得不多。」",
                "去采石场找周师傅。赶在交班的时候到，能见着两班的人。",
                "到下游找许婶。请她带你走一趟，看沿河几户平日从哪儿取水。"),
            Level(MapRoomKind.Event, "产业转型", "2001年冬", "山脚下的新矿场",
                "陈老板说，采石场要是能扩到镇北边，今年就能再招几十个人。周师傅问的是哪天招，他已经被几个邻居托着问过了。许婶把审批图拿到窗边才看清，山脚下画着一条细沟，画到图边就断了。她认得那条沟，再往下一段就是上游取水的地方。",
                "准许扩采，让矿上先招人。开工以后，照样得派人去查。",
                "把取水口上面的坡沟划进保护区，采面往回收，附近的水和扬尘以后还得查。"),
            Level(MapRoomKind.Battle, "生态治理", "2002年春", "河湾的第一份记录",
                "小满放学从桥下走，鞋都湿了，说同一条河，在上游看着清，到了学校这儿却发浑。他记不清自己是什么时候看见的，老师让他来问问。办公室就借到一套取样用具，得赶在下一场雨前把桥下和上游各看一遍。",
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
                "等选址和排水查过再进场，原图不合用就请企业重画。"),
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
                "周师傅以为这次是来谈矿上招不招人，陈老板带的却是一份设备预算。许婶坐下时茶农还托她带了一句，来年要是涨水，渠得有人修。这几件事谁也没法替别人当场答应，主任问能不能先订下一件，下回见面好有个着落。",
                "先定一两件大家都肯帮忙的事，请当事人各留个日期。",
                "分开听就业、改造和河岸的意见，牵涉到哪一户，再去问那一户。"),
            Level(MapRoomKind.Event, "产业转型", "2005年8月", "矿山到底要不要关？",
                "周师傅带了上月的工资单，晚上早一点下班，就能赶来开会。他五十多了，矿上还能干，外头招人的一听岁数往往就没下文。许婶带了两张采石坡的照片，早一张还能看见树。广播里刚讲过安吉余村关矿修山，镇上也有人说「绿水青山就是金山银山」。周师傅说他听懂了，接着问，这个月停下来的话，什么时候能有别的活。",
                "留着现有班次，等新活有了准信，再说哪些地方停。",
                "从污染重的采面停起，让先停班的工友能去学修复和导览。"),
            Level(MapRoomKind.Event, "产业转型", "2005年冬", "矿山之外，还能靠什么生活？",
                "陈老板带客商在山上走过一圈，想请他们建度假区。人家车还没开进来，地头上已有人问征不征地了。许婶托人带了样茶和两件竹器，说村里几家愿意一块做货，腾空屋接客也行。她拿不出能招多少人的数，答应先把愿意干的几户叫来。",
                "请度假区的客商先测地，尽快把用工和筹备做起来。",
                "约茶农、竹匠和民宿的几户坐一坐，从他们眼下能接的生意做起。"),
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
                "让酒店往离河更远的一侧退，给缓冲带留地，也让附近人家还有做生意的地方。"),
            Level(MapRoomKind.Battle, "生态治理", "2007年秋", "废弃矿山的新用途",
                "旧采面的车道看着平整，下过雨才知道哪处泥会淌过车轮。熟路的工友说，再往里有块石头还开得动，路和机器也都能用。修复队想先把裸坡稳住，等有安全的路，再让附近学校领学生进来看看。",
                "沿旧车道去看还有哪一块能采，估一估能留下多少活。",
                "先拿本地苗木固坡，再从路况稳的几段找一条能走的线。"),
            Level(MapRoomKind.Event, "民生协商", "2008年春", "茶园水源议事会",
                "天旱了半个月，茶农守着闸，说苗刚栽下去，多浇一会儿就走。下游的人跑上来找，说昨天等到天黑，自家的沟也没见水。许婶平日也种茶，她昨儿守到最晚，知道有几户现在还说不准自己几点该到。",
                "眼下先照旧开闸，谁轮到就谁来，过了这轮旱再议。",
                "让两边一起排开闸的时辰，把这一周的水位也贴出来。"),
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
                "先把大巴停车点开出来，多接一些客，请村里人帮忙看路。",
                "和车队商量错时进村，留出一班人指路和收垃圾。"),
            Level(MapRoomKind.Battle, "生态治理", "2009年秋", "一条徒步线的边界",
                "招待游客的人拿着一张旧地图来看新步道，图上最省事的一截，已经长了半人高的灌木。导览员昨天试过一脚，脚下是湿的，正好有民宿客人来问能不能去。他想先找个绕行的地方，再告诉人从哪儿上山。",
                "先指给游客已经走得稳的旧路，新线等查过再说。",
                "绕开这片灌木，让几个人先走一回，再去立路牌。"),
            Level(MapRoomKind.Reward, "民生协商", "2010年秋", "十年台账",
                "规划会前，办公室挨村收这十年留下的东西，水位表有的齐，有的只剩半年，搬了家的住户还托人送来一封信。照原样收进册不难，难的是问清明年谁还能管这些事。负责记账的人昨天打了六个电话，有两个得今天到家里去找。",
                "把草稿送回各村，请记过这些事的人找一找错漏。",
                "先去见负责养护的人，把空着的事问清再送去开会。"),
            Level(MapRoomKind.Boss, "产业转型", "2010年冬", "青溪镇的下一步",
                "开会前，你在学校桥上遇到小满，他已经比桥栏杆高出一大截了，还知道哪一级石阶能够着水。他跟你下去看了一会儿，问「这儿现在还有人来量么？」回到会场，周师傅打听明年招工的事，许婶来得晚些，说她在路上遇到收茶的人，多问了这一季的价。镇里有钱做一批工程，有人想抓紧建工业园和旅游区，也有人想把明年的河岸、山林和培训费先留下。主持人看了看门外等消息的人，把麦克风往桌子中间推了推。",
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
