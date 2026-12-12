using System.Linq;
using Game.Core;

namespace Game.Content
{
    internal static partial class EconomyNarrativeEdition
    {
        internal static (string Title, string Narrative) Ending(RunSession run)
        {
            var outcome = run.EndingOutcome;
            var opening = outcome switch
            {
                RunEndingOutcome.Perfect => ("下一班",
                    "评审后的第一笔货款按时到了。会计翻箱子找旧账，翻出陈启接厂那年的一叠工资联。复写纸上的蓝字淡得快看不见了，朝窗户一举，笔尖压下去的那一道道印子还在。陈启从头念了几个名字。"),
                RunEndingOutcome.Standard => ("先开一班",
                    "评审只批了一个班。新工位等下季再谈，已经核清的订单可以开工。小雨把客户名单抄成两列，一列写哪天交货，一列写哪天能给准信。她从第二列开始打电话。"),
                RunEndingOutcome.BossDefeat => ("还要回一个电话",
                    "散会时，两笔货款还是没核清。评审员退回签字页，添设备和交接的事都得往后推。阿珍回车间擦掉临时加的夜班。陈启把椅子拉到电话旁，翻开值班簿。还有一通电话，得他自己打。"),
                _ => (string.Empty, string.Empty)
            };
            if (outcome == RunEndingOutcome.None)
                return opening;

            var intent = run.EncounterDecision?.StoryFlag;
            string resolution = (outcome, intent) switch
            {
                (RunEndingOutcome.Perfect, "hardware-keep") =>
                    "德海的股份没动。陈启把排班和首件放行交给了阿珍。她接的头一笔是小单，货款够付下一批料。\n\n夜班来领料，工人照旧朝办公室喊陈厂长。陈启走到门口，阿珍已经把单子签好了。他从钥匙环上解下最短的那把，挂到交班板上。第二天到点，外头没人喊他，库门准时开了。",
                (RunEndingOutcome.Perfect, "hardware-transform") =>
                    "沈明远入股四成。阿珍管排产和放行，小雨管产品和销路。下一笔设备款，等双方看过这一季的进账再定。\n\n司机照旧把提货联递给陈启。陈启手上沾着灰，朝检验桌指了指。阿珍让新来的小伙子把量过的地方指给司机看。车一走，小伙子从交班板上摘下系白线的钥匙，赶去给夜班开门。",
                (RunEndingOutcome.Perfect, "hardware-sell") =>
                    "工钱结清，手头的订单和留岗名单逐一签过字，沈明远接下了六成股份。新班组接手发货，原班组留下几个人做复验。\n\n陈启把钥匙递给新负责人。对方接过去，先问夜班几点来领料。二十年前父亲躺在病床上问起夜班，他一句也答不上来。这回他看了看表。「还有十分钟。走，我领你去。」",
                (RunEndingOutcome.Standard, "hardware-keep") =>
                    "厂还是原来几位股东的。阿珍把能独自验货的人排进头一班，接过库门钥匙。陈启去催两笔还没到账的货款。\n\n出门前，他习惯性地拍了拍裤袋，走回来两步。隔着窗，阿珍举起那把系着白线的钥匙，朝他晃了晃。",
                (RunEndingOutcome.Standard, "hardware-transform") =>
                    "沈明远答应先试一季。四成股份还没交割，要等下一笔货款到账再议。阿珍定下这班能试做的数量，小雨把每笔补寄的邮费写回原单。\n\n头一批货出门，阿珍和小雨在同一张工单上签了名。会计来收单时，投资协议还原封不动地夹在账本里。",
                (RunEndingOutcome.Standard, "hardware-sell") =>
                    "能交接的只有核过的设备和工单，六成股份还没转手。沈明远派来的人跟了一个班。阿珍照旧发货，带他认了欠款和在途货物各该找谁。\n\n晚班来领钥匙，那人伸了伸手，又让开了。陈启把登记簿摊在两人面前。「今天你跟着他，先签在他下边。」",
                (RunEndingOutcome.BossDefeat, "hardware-keep") =>
                    "厂还得自己管。阿珍挑出能做的两批，给添工位留的地方先空着。陈启拨通钢材商的电话。对方问，这回又是下星期五？\n\n陈启看了看那两张没核清的回款联。「我明早带账过去。能先结多少，咱们当面算。」",
                (RunEndingOutcome.BossDefeat, "hardware-transform") =>
                    "四成股份的事搁下了。沈明远留了张试单，等这一小批货卖完，连退换一起算清，再谈入股。小雨拿着规格单去库房，回来时摇了摇头。\n\n陈启拨通沈明远的电话。「样件得等两天。你要得急，我先把手边有的几种报给你听。」",
                (RunEndingOutcome.BossDefeat, "hardware-sell") =>
                    "六成股份没能交割。沈明远带走一份账单副本，路上那批货仍归德海管。陈启把钥匙收回兜里，照着小雨贴在值班簿上的号码拨过去。\n\n客户头一句就问，以后少了配件该找谁。陈启报了自己的名字，又把厂里的电话慢慢念了一遍。",
                _ => string.Empty
            };
            string machine = run.HasStoryFlag("hardware-press")
                ? "旧冲床停在厂内的展示位。老黄把维修册页角压平，指给接班人看出厂年和最后一次停机的日期。"
                : run.HasStoryFlag("hardware-plate")
                    ? "夜班从交班墙下经过，那块一九八六年的铭牌刚擦过。试岗台正摆在旧冲床原来的位置。"
                    : run.HasStoryFlag("hardware-school")
                        ? "职校老师照着维修原册给老黄打过一次电话。下一堂课要讲首件，他打算让学生先各量一遍，再翻老黄记的读数。"
                        : string.Empty;
            string training = run.HasStoryFlag("hardware-training")
                ? "新班来领检具，阿珍翻出昌叔留下的那页纸。徒弟看了一眼，便把图翻到背面。右边那个孔，昌叔的铅笔印还在。"
                : string.Empty;

            return (opening.Item1, string.Join("\n\n",
                new[] { opening.Item2, resolution, machine, training }.Where(paragraph => paragraph.Length > 0)));
        }
    }
}
