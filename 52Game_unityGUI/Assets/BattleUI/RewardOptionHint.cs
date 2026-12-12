using System.Collections.Generic;
using System.Linq;
using Game.Contracts;
using Game.Core;

namespace Game.UnityUI
{
    internal static class RewardOptionHint
    {
        private enum Subject
        {
            None,
            Deck,
            Recovery,
            Insight,
            Plan,
            Cost,
            Burden,
            Tradeoff
        }

        // 剧情重要性只决定显示。不要给这些选择补 CommitmentHint，那会改变方案领取方式。
        private static string ImportantText(StoryChoice choice)
        {
            if (choice == null)
                return null;
            if (!string.IsNullOrWhiteSpace(choice.CommitmentHint))
                return choice.CommitmentHint;
            if (choice.RemovedStoryFlag == "talent")
                return "交付组今天就能签人。往后再开长期课题，实验室得重新找人带学生。";

            return choice.StoryFlag switch
            {
                "bamboo-premium" => "姚姨指着预售单上最后一个空格。「这格填满了，熟人来问也得等下一批吧？」",
                "bamboo-fusion" => "以后同一个招牌下卖两种篮子，哪一步用了机器，得一直跟客人说清。",
                "bamboo-community" => "梁老师能借到教室。往后每开一晚课，工坊就得给带徒的师傅算一晚工钱。",
                "hardware-press" => "要留下父亲那台老机，搬运费得先付，新班组还得另找地方摆料。",
                "hardware-plate" => "老黄摸了摸铭牌。「车一开走，往后来试工的人，就只能从这块牌子认它了。」",
                "hardware-school" => "老师想连维修册和末件一起带走。以后学生上第一堂实训课，也能见到德海的老机。",
                "talent" => "把名字签在课题上，年轻人就有了自己做主的机会。往后带学生，也得由他们担起来。",
                "autonomous-chain" => "眼下得花钱改线、推迟交货。等几家厂都能接手，往后缺件才有地方补。",
                "public-support" => "医院能赶上这轮试用。以后设备停了，值班护士也得知道去哪里找备件。",
                "technology-outflow" => "这笔钱能还上试线的欠款。连工艺带记录交出去，往后缺件时，对方未必肯供货。",
                _ => null
            };
        }

        internal static (string Text, bool IsImportant) For(RunSession run, int index, bool revealed, RewardPackage package)
        {
            if (!string.IsNullOrWhiteSpace(package.CommitmentHint))
                return (package.CommitmentHint, true);
            if (ImportantText(package.StoryChoice) is string important)
                return (important, true);
            if (revealed)
                return default;

            return FromRewards(run, index, package.Items.Select(item => item.Kind switch
            {
                RewardItemKind.StarterDeck => Subject.Deck,
                RewardItemKind.Card => CardSubject(item.Card),
                RewardItemKind.ChooseCard when item.Candidates.Any(IsDeckReward) => Subject.Deck,
                RewardItemKind.RemoveCard when run.Deck?.Cards.Count > 1 => Subject.Deck,
                RewardItemKind.Health when item.Amount > 0 => Subject.Recovery,
                RewardItemKind.Health when item.Amount < 0 => Subject.Cost,
                RewardItemKind.Insight when item.Amount > 0 => Subject.Insight,
                RewardItemKind.Bonus or RewardItemKind.ClaimPlan => Subject.Plan,
                _ => Subject.None
            }));
        }

        internal static (string Text, bool IsImportant) For(RunSession run, int index, bool revealed, StoryChoice choice)
        {
            if (ImportantText(choice) is string important)
                return (important, true);
            if (revealed)
                return default;

            var plan = choice.Facility;
            bool canClaimPlan = plan != null && (run.UpgradesRepeatedBonuses || plan.Effect == FacilityEffect.None
                || run.GetFacilityLevel(plan.Id) == 0);
            // 与 RunSession.StoryPackage 的条目顺序一致，让两条显示路径抽到同一类别。
            return FromRewards(run, index, new[]
            {
                choice.FundsDelta < 0 ? Subject.Cost : choice.FundsDelta > 0 ? Subject.Recovery : Subject.None,
                choice.InsightGain > 0 ? Subject.Insight : Subject.None,
                CardSubject(choice.Card),
                canClaimPlan ? Subject.Plan : Subject.None
            });
        }

        internal static (string Text, bool IsImportant) For(RunSession run, int index, bool revealed, RunReward reward)
        {
            if (revealed)
                return default;

            bool affectsDeck = IsDeckReward(reward.Card) || reward.CardChoices.Any(IsDeckReward)
                || (reward.RemovesCard && run.Deck?.Cards.Count > 1);
            var subject = affectsDeck ? Subject.Deck : reward.Facility != null ? Subject.Plan : CardSubject(reward.Card);
            return FromRewards(run, index, new[] { subject });
        }

        private static bool IsDeckReward(CardDefinition card) => card != null && !card.HasKeyword(CardKeyword.Curse);

        private static Subject CardSubject(CardDefinition card) => card == null ? Subject.None
            : card.HasKeyword(CardKeyword.Curse) ? Subject.Burden : Subject.Deck;

        private static (string Text, bool IsImportant) FromRewards(RunSession run, int index, IEnumerable<Subject> rewards)
        {
            var subjects = rewards.Where(subject => subject != Subject.None).Distinct().ToArray();
            if (subjects.Length == 0)
                return default;

            // 有代价时仍保留一条收益线索。回血伴随诅咒的选项有专门的双面文案。
            long roomSeed = unchecked(run.Seed + 2_100_071L * run.CurrentRoom.Id);
            if (subjects.Contains(Subject.Burden) && subjects.Contains(Subject.Recovery))
                return (DrawLine(run.Scenario.Id, Subject.Tradeoff, roomSeed, index), false);

            var gains = subjects.Where(s => s != Subject.Cost && s != Subject.Burden).ToArray();
            var cost = subjects.Contains(Subject.Burden) ? Subject.Burden : Subject.Cost;
            string text = gains.Length < subjects.Length ? DrawLine(run.Scenario.Id, cost, roomSeed, index) : null;
            if (gains.Length > 0)
            {
                var picker = new RunRandom(unchecked(roomSeed + 104_729L * index));
                string gain = DrawLine(run.Scenario.Id, gains[picker.Next(gains.Length)], roomSeed, index);
                text = text == null ? gain : text + gain;
            }
            return (text, false);
        }

        private static string DrawLine(string scenario, Subject subject, long roomSeed, int index)
        {
            if (!BlueLines.TryGetValue((scenario, subject), out var lines))
                return null;

            // 同房间同类型共用一份洗牌顺序。用原始选项索引取句，预览、重绘和读档时保持一致。
            var shuffled = lines.ToArray();
            new RunRandom(unchecked(roomSeed + 65_537L * (int)subject)).Shuffle(shuffled);
            return shuffled[index % shuffled.Length];
        }

        private static readonly Dictionary<(string Scenario, Subject Kind), string[]> BlueLines =
            new Dictionary<(string Scenario, Subject Kind), string[]>
            {
                [("ecology", Subject.Cost)] = new[]
                {
                    "乡亲们未必都肯点头。",
                    "眼下得挨几句埋怨。",
                    "有人会觉得镇里偏了心。",
                    "少不了几户人家来讨说法。",
                    "镇里得先担些怨气。",
                    "要让大伙信服还得费些口舌。",
                    "总有几户人家不大乐意。",
                    "这回恐怕有人要失望了。",
                },
                [("ecology", Subject.Burden)] = new[]
                {
                    "今天没弄清的事，以后还会找上门。",
                    "这桩旧事，会一直夹在往后的走访记录里。",
                    "下回沿河走访，恐怕又得为这事跑一趟。",
                    "这件事搁在案头，往后办别的也得分心。",
                    "今天绕过去的难处，往后还会挡路。",
                    "这页账还翻不过去，隔些日子就得再看。",
                    "等下回开会，这桩事怕是还得摆上桌。",
                    "手头又要多一件一时办不完的差事。",
                },
                [("ecology", Subject.Tradeoff)] = new[]
                {
                    "开工能赢得乡亲们的支持，但排水的麻烦会留到以后。",
                    "眼前能让等活的人安心，没查清的水路却要反复追查。",
                    "镇里能先赢得几分信任，排水问题却会牵扯后续的精力。",
                    "乡亲们有活干，怨言会少些，但那条沟的事还得再办。",
                    "这回能稳住民心，没解决的排水问题却会拖累后面的工程。",
                    "开工能让等工钱的人松口气，往后却要为水路的事多跑几趟。",
                    "眼前能给乡亲们一个交代，留下的水患却得花更多工夫处理。",
                    "支持开工的人会多些，排水的争议却没那么快平息。",
                },
                [("technology", Subject.Cost)] = new[]
                {
                    "试制组得先垫一笔钱。",
                    "下轮试验的预算会紧些。",
                    "这一步得动用些经费。",
                    "实验室要多担一笔开销。",
                    "手头的经费得再挤一挤。",
                    "留给后续试制的钱会少些。",
                    "这次得从项目账上先支一笔。",
                    "试验费得从别处匀一些。",
                },
                [("technology", Subject.Burden)] = new[]
                {
                    "这一项还会反复出现在往后的待办单上。",
                    "这回留下的缺口，下一班也得接着补。",
                    "今天没解决的麻烦，往后还会拖住进度。",
                    "试制组以后还得为这件事腾出工夫。",
                    "下回翻开工作簿，这一项多半还在。",
                    "这笔旧账会跟着团队走上好几轮。",
                    "这件事还得挂在排期里，想甩开没那么容易。",
                    "下一次赶进度时，它恐怕又会碍事。",
                },
                [("technology", Subject.Tradeoff)] = new[]
                {
                    "赶上交付就能收回货款，没买齐的零件却会拖住后续生产。",
                    "这批货能换回一笔经费，往后补件仍要看供货商的脸色。",
                    "回款能解眼下的急，采购单上的缺口却要留到下一轮。",
                    "赶上这笔回款，账上就能宽裕些，后续采购却还受制于人。",
                    "眼前的试验费有了着落，积压的采购单却还得花工夫去追。",
                    "交了货就有钱接着试，下次缺件还得接着等。",
                    "现货虽贵，交货后还能余下些钱，后面却有几样零件难买。",
                    "这笔货款够实验室撑一阵，缺件的麻烦却没那么快过去。",
                },
                [("culture", Subject.Cost)] = new[]
                {
                    "工坊得先赔些不是。",
                    "老招牌难免受点影响。",
                    "这回怕有人要说闲话。",
                    "工坊得先担几句埋怨。",
                    "老客未必都能谅解。",
                    "眼下的口碑难免吃点亏。",
                    "街坊听了怕要摇头。",
                    "招牌的分量怕要轻些。",
                },
                [("culture", Subject.Burden)] = new[]
                {
                    "留下的活，往后还得抽空返工。",
                    "这件事会压在工序本里，时不时翻出来。",
                    "下批活上桌时，这一笔欠账恐怕还没了结。",
                    "今天省下的工夫，往后还得补。",
                    "工坊又得留个位置给没收尾的活。",
                    "下次赶货，这桩旧事还会来占工夫。",
                    "这笔欠单，往后怕要催上好几回。",
                    "手上多一件没做完的活，后头的排期就难了。",
                },
                [("culture", Subject.Tradeoff)] = new[]
                {
                    "眼下能保住工坊的口碑，赶出来的活却可能要返工。",
                    "客人会更信任工坊，没做扎实的地方以后还得补。",
                    "这次能给客人一个交代，后续的返工却会挤占工期。",
                    "工坊能先赢得好评，但积下的活会拖慢下一批交货。",
                    "这回能留住客人，往后却得腾时间重做。",
                    "眼前的信誉能稳住，赶工留下的问题却会跟到下一批。",
                    "工坊能多赢几分信任，代价是往后得为返工留出人手。",
                    "答应下来有助于保住招牌，没收好尾的活却会越积越多。",
                },
                [("economy", Subject.Cost)] = new[]
                {
                    "厂里得先垫一笔。",
                    "这几天手头得紧些。",
                    "账上的活钱得少一截。",
                    "眼下要多一笔开销。",
                    "厂里得先动些周转款。",
                    "月底的账得算得紧些。",
                    "这回得德海先掏钱。",
                    "厂里能挪用的钱又少了些。",
                },
                [("economy", Subject.Burden)] = new[]
                {
                    "交期一压紧，往后每班都得为它让路。",
                    "这张工单会一直挤在后头的班表里。",
                    "眼前应下的活，下一班还得接着赶。",
                    "这笔旧单没清，往后排新活就不自在。",
                    "下次赶着装车，这张单子还会来占工夫。",
                    "交货的日子定死了，后头再想挪班就难了。",
                    "这摞工单里又要添一张难收尾的。",
                    "今天签下的交期，往后几班都得惦记。",
                },
                [("economy", Subject.Tradeoff)] = new[]
                {
                    "这笔订单能缓解资金压力，但赶工的负担会留到后面。",
                    "接下这单能让厂里周转开，后面的班次却会更难排。",
                    "眼下的开销有了着落，紧迫的交期却会拖累后续生产。",
                    "这笔生意能补上眼前的缺口，代价是往后几班都得赶工。",
                    "厂里手头会宽裕些，下一批货却要给这单让出工时。",
                    "这批货能帮德海渡过眼前的难关，但会挤占后续工期。",
                    "货款能给厂里解急，赶工留下的压力却没那么快消退。",
                    "这笔订单能稳住眼前的周转，后面再接新活就难腾出空班了。",
                },
                [("ecology", Subject.Deck)] = new[]
                {
                    "这次走访能给下回办事添个办法。",
                    "沿河办事时，手里能多一种应对的办法。",
                    "这回学到的做法，换到邻村也能试试。",
                    "整理好这趟经验，下次巡查就多一手准备。",
                    "往后再遇到难处，能多一个办法可选。",
                    "乡亲们的经验能补上巡护队缺的一招。",
                    "这次能为今后的治理工作攒下实用的做法。",
                    "这趟见闻能帮你改进手头的办事方法。",
                },
                [("ecology", Subject.Recovery)] = new[]
                {
                    "这件事办妥，乡亲们对镇里能多几分信任。",
                    "这回能让等消息的人安心，对镇里的怨气也会少些。",
                    "替乡亲们省下几趟路，镇里也能赢些好口碑。",
                    "乡亲们看在眼里，往后也更肯听你说话。",
                    "这回能让几户人家把心放回肚里。",
                    "下回再敲门，乡亲们兴许更愿意坐下来谈。",
                    "解了眼前的难处，乡亲们会更支持镇里的安排。",
                    "这趟要是办妥，镇上能少几声抱怨。",
                },
                [("ecology", Subject.Insight)] = new[]
                {
                    "几户人家的说法放在一起，兴许能听出点门道。",
                    "多问一句，也许就知道上回漏了什么。",
                    "把前后几天的事连起来，能看出些端倪。",
                    "乡亲们随口提的一件小事，值得往下追。",
                    "把几家的说法对一对，下回拿主意就更有把握。",
                    "这一趟能把心里的疑问解开一两个。",
                    "听办过这事的人讲讲，下次就知道该留心什么。",
                    "再碰上两头说法不一，你就知道先问谁了。",
                },
                [("ecology", Subject.Plan)] = new[]
                {
                    "要是大伙都点头，这事往后就有个章程了。",
                    "这回说定的分工，下一季兴许还能照着排。",
                    "村里想把这套办法留下来，往后轮着做。",
                    "趁人都在，能把下回谁来接手也商量好。",
                    "这件事若能定下来，以后就不用回回临时找人了。",
                    "几户人家肯一起做，兴许就能办得长久。",
                    "镇上正缺这么一份能照着办的约定。",
                    "这回谈出的办法，换一拨人也能接着办。",
                },
                [("technology", Subject.Deck)] = new[]
                {
                    "这次能为下一轮攻关添一种办法。",
                    "下回碰到技术难题，手里能多一招。",
                    "试制组有机会补上手里缺的一项技术。",
                    "从这次的经验里，能挑出几步带回试验台。",
                    "下回卡在同一处，车间还有别的办法可试。",
                    "这次能学到一手试制时用得上的本事。",
                    "试验台上常用的办法有机会换一换了。",
                    "等下一台样机送来，手里能多一招。",
                },
                [("technology", Subject.Recovery)] = new[]
                {
                    "下一轮试验的开销有了着落。",
                    "试制组手头能宽裕些。",
                    "这回能给后续试制多留一笔钱。",
                    "手头宽裕一点，车间就不用处处赶工了。",
                    "实验室能缓过眼下经费最紧的几天。",
                    "账上能多留些钱，下批材料就好办了。",
                    "眼下这几笔开销，能少愁一笔。",
                    "试验台还能多开几天，暂时不用为钱发愁。",
                },
                [("technology", Subject.Insight)] = new[]
                {
                    "两份记录里没对上的地方，值得细看。",
                    "多留一份原始记录，下次就知道从哪儿查起。",
                    "追问一句当时的条件，也许能解开疑点。",
                    "把过程从头捋一遍，能发现先前漏掉的细节。",
                    "多听一组人的判断，下次试验就知道该查什么。",
                    "这次弄清的缘由，能让下一轮少走弯路。",
                    "有些差别，要把前后两次的情况放在一起才看得出。",
                    "把疑点记下来，下次验证就有了方向。",
                },
                [("technology", Subject.Plan)] = new[]
                {
                    "这次定下的办法，往后几轮试验都能沿用。",
                    "如果双方愿意，临时协作也能变成长期分工。",
                    "车间和实验室有机会约定一套共同的做法。",
                    "这份安排值得写进往后的排班表。",
                    "下一组接手时，也能照同一套规矩办。",
                    "把各组的责任谈清，往后就有人接着做了。",
                    "这回若能谈拢，后续项目也有例可循。",
                    "试制组或许能把这套办法一直用下去。",
                },
                [("culture", Subject.Deck)] = new[]
                {
                    "工坊能添一手下次接活用得上的本事。",
                    "这次的经验能帮你改进手头的做法。",
                    "下批活上桌时，师徒俩能多一种做法。",
                    "这回能学到一招，往后接活时用得上。",
                    "下次遇到相似的难处，工坊会多一手准备。",
                    "手里的老办法有机会换一换了。",
                    "这次能给工坊攒下一手实用的经验。",
                    "往后再接活，可以试试这回学到的做法。",
                },
                [("culture", Subject.Recovery)] = new[]
                {
                    "这桩事办妥，工坊的老招牌就更叫人放心了。",
                    "给等回话的人一个交代，工坊就能多赢几分信任。",
                    "工坊守住一次约定，下回就多一分信任。",
                    "这桩事办得周到，能替工坊挣些好口碑。",
                    "街坊们会记得，这回工坊说话算数。",
                    "让客人少催一回，招牌也就更让人信得过。",
                    "这一步走稳了，熟客也愿意再来。",
                    "好口碑就是这样一回回攒起来的。",
                },
                [("culture", Subject.Insight)] = new[]
                {
                    "把客人随口说的话记下来，回头也许能想通一件事。",
                    "同样一只篮子，换个人看就能看出别的门道。",
                    "多问一句来由，兴许能补上工序本里没写的那一步。",
                    "这回看仔细了，下次心里就有数了。",
                    "弄懂这道工序的来由，下回就能看出症结。",
                    "今天多留个心眼，下回就知道该从哪儿看起。",
                    "把几次碰到的难处一对，或许能找到缘由。",
                    "坐下来听一听，能弄懂平时没顾上问的事。",
                },
                [("culture", Subject.Plan)] = new[]
                {
                    "把这回的分工写下来，下批赶货时也用得上。",
                    "工坊有机会把这套办法定成惯例。",
                    "排好这一轮，往后带徒和接活就有了章程。",
                    "这份安排要是定了，换人守工坊也能照办。",
                    "把谁做、谁验说清，下一批就不必从头商量。",
                    "师徒俩能把这次的做法留给后来人。",
                    "这次若谈妥，往后几批活都能照着排。",
                    "工坊的班表上，也许能添一项长久的安排。",
                },
                [("economy", Subject.Deck)] = new[]
                {
                    "车间能多一套下次接单用得上的做法。",
                    "下一班再遇到这事，手里能多一招。",
                    "这次的经验能补上车间缺的一手本事。",
                    "回车间后，有机会改进手头的做法。",
                    "下一批活来了，班组能多一种应对办法。",
                    "等下一张工单来了，不妨试试今天这招。",
                    "厂里惯用的那几套做法，有机会换一换了。",
                    "把这回管用的几步记下，下批货也能照着办。",
                },
                [("economy", Subject.Recovery)] = new[]
                {
                    "厂里周转能松一口气。",
                    "眼前几天的开销，兴许有着落了。",
                    "这一关过去，德海手里能多留点余钱。",
                    "账上能宽一些，下个班就好排了。",
                    "有了这点余地，厂里能多撑几天。",
                    "月底那几笔应付，能少愁一笔。",
                    "这回若办妥，接下来的开销就没那么紧了。",
                    "厂里能留些周转款，应付下一单。",
                },
                [("economy", Subject.Insight)] = new[]
                {
                    "把前后两张单子一对，也许就知道差在哪儿了。",
                    "有些账，得听当班的人讲过才算得明白。",
                    "弄懂这笔买卖的难处，下次谈价就更有把握。",
                    "沿着经手的人往回问，能找出先前漏掉的细节。",
                    "把事情从头过一遍，下次就知道该盯哪一步。",
                    "有个容易看走眼的地方，这回能弄明白。",
                    "听听车间的说法，账面上的疑问或许能解开。",
                    "趁人还记得当时的情形，能多问出点门道。",
                },
                [("economy", Subject.Plan)] = new[]
                {
                    "这回若能定下来，往后交班就有规矩可循。",
                    "把做法写进厂里的交接簿，下一班也能照着办。",
                    "这套安排，德海往后接单还能用。",
                    "趁两班都在，能把以后谁接手也谈清。",
                    "这次谈妥的分工，往后几批货都能沿用。",
                    "厂里缺的正是一套换了人也能照办的规矩。",
                    "今天把责任分清，下一单就不必再临时抓人了。",
                    "车间里也许能留下一份长期管用的安排。",
                },
            };
    }
}
