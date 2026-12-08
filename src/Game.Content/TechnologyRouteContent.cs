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
    internal static class TechnologyRouteContent
    {
        internal static StoryDefinition Opening { get; } = new StoryDefinition("百废待兴",
            "港口仓门在清晨被拉开，旧流水线带着铁锈重新转动。账房把最后几页预算摊在桌上，窗外的招工告示被风吹得翻卷；每一笔钱都只能投向一个方向。",
            new[]
            {
                Option("接下代工订单，让机器先转起来",
                    "先让旧产线按订单复工，腾出周转空间。",
                    "港口仓门连夜打开，旧流水线重新轰鸣；账面先有了周转余量，采购单却越来越像一张长期借据。", 0, storyFlag: "path-dependence"),
                Option("把预算压向基础科研",
                    "把现有预算留给实验室和长期课题。",
                    "实验楼在冬季限电，黑板上的公式被反复擦写；街面上抱怨菜价，实验室仍把最后一笔钱投进看不见产出的仪器。", 0, storyFlag: "foundation"),
                Option("代工养科研，两条腿走路",
                    "让一部分厂房接单，另一部分用来试制。",
                    "一半厂房接单，一半厂房改造；进度慢得让人焦躁，却让每次投入都保留转向余地。", 0)
            });

        internal static RunRouteDefinition Create(Func<int, int, long?> ordinaryTarget) =>
            new RunRouteDefinition(EarlyRooms().Concat(MiddleRooms()).Concat(LateRooms()), ordinaryTarget);

        private static IEnumerable<(RunLevelDefinition, RouteStage)> EarlyRooms()
        {
            yield return (new RunLevelDefinition(Start, "工业起步", Period(Early), Opening), Early);

            yield return Choice(Early, "科研人才", "人才出走",
                "机场大厅的电子屏反复刷新航班，实验室门口堆着没拆封的纸箱。名单上几个名字被红笔圈过，又被轻轻划掉；留下的人把钥匙串放回桌面，等一个没有把握的答复。",
                Option("用外汇高薪留人",
                    "给关键课题组开出新的薪酬条件。",
                    "银行窗口排起长队，实验室的灯先亮起来；财政账本被翻得发白，后面的每一步都更紧。", -5, card: PeerReview),
                Option("靠自主权与情怀挽留",
                    "让研究员自行决定课题和实验安排。",
                    "没有加薪文件，只有一张张课题自主表；有人留下，也有人把行李寄存在车站。", 0, insightGain: 1, storyFlag: "talent"),
                Option("放行，等待回流",
                    "办完离职手续，给将来回来的同事保留联络渠道。",
                    "登机口合拢，名单空出几行；旧实验室把门牌擦净，等一个不确定的归期。", 4));

            yield return Choice(Early, "工业生产", "第一次封锁",
                "海关的封条贴上机床木箱，码头的吊臂停在半空。采购员把第三国报价单折进口袋，工程师蹲在拆了一半的设备旁，用粉笔在地上重画传动图。",
                Option("拆开图纸，自己试制",
                    "把现有设备拆解测量，给车间腾出试制工位。",
                    "车间腾出一角，废件堆成小山；精度总差一点，但每一轮返工都把问题钉得更清楚。", -3, card: TrialComponent),
                Option("从第三国高价转手",
                    "让采购员启用手里那份转口报价。",
                    "货轮绕了远路，箱子里的铭牌被磨掉；机器重新转起来，账上却多了一笔不能见光的依赖。", -2, card: ContractLedger, storyFlag: "import-dependence"),
                Option("公开抗议，寻求仲裁",
                    "整理采购和封存记录，递交仲裁材料。",
                    "新闻稿发出去，会场里有人点头；封条没有松动，会议室的灯却亮到很晚。", 0, insightGain: 2));

            yield return Choice(Early, "工业生产", "代工订单的账期",
                "仓库里堆着贴好外文标签的成品，财务把到账日期一推再推。工人等着发薪，采购单上却写着“暂缓”；接单的机器不能停，停一天就少一天周转。",
                Option("压价接单，先保现金流",
                    "接受新的合同报价，尽快安排下一批货。",
                    "新合同签得很薄，利润被压到纸边；机器继续转，议价空间却越来越小。", 6),
                Option("联合小厂，共同议价",
                    "邀请几家同做代工的小厂一起核算报价。",
                    "几家小厂把订单摊在一张桌上，第一次试着统一报价；对方没有立刻答复，但码头不再只有一种声音。", 0, card: ContractLedger),
                Option("抽出一条线，改做自有产品",
                    "留出部分设备，先试做能挂自己标牌的产品。",
                    "旧产线被拆成两段，试制品堆在角落；良品率不好看，却第一次贴上自己的标牌。", -3, card: PrototypeLine));

            yield return Choice(Early, "科研人才", "夜校里的图纸",
                "旧礼堂改成的夜校里，黑板上画着齿轮和电路。白天在流水线上干活的青年把油污手套塞进口袋，借最后一排的灯抄图；窗外是卸货的号子，窗内是铅笔划过纸面的沙沙声。",
                Option("请退休工程师来带班",
                    "请老师傅带上报废件，把图纸和零件摆在一起讲。",
                    "讲台上摆着磨旧的量具，老工程师把报废件拆开逐层讲；学生围得很紧，笔记写满纸背。", 0, card: WorkshopBlueprint),
                Option("把夜校和工厂试制连起来",
                    "让夜校学员用车间设备试做课上的图纸。",
                    "课堂搬到车间，图纸直接上机床；废件多，争论也多，但改图的速度快了一截。", -2, card: TrialComponent, insightGain: 1),
                Option("先扩大招生，保住火种",
                    "先把愿意来学的工人登记下来。",
                    "报名表从走廊排到门口，教材却不够分；灯一盏盏亮起来，合格率仍要慢慢熬。", 3, insightGain: 1));

            yield return Choice(Early, "工业生产", "港口仓库的旧机床",
                "仓库角落的旧机床蒙着油布，铭牌已经模糊。管理员翻出半本维修册，缺页处夹着手写草图；通电那一刻，电机发出低沉的嗡鸣，像在试探还能不能转。",
                Option("拆件测绘，留一套图纸",
                    "借来量具，补上旧维修册里缺失的尺寸。",
                    "零件一件件摆开，尺寸被重新量过；装配时多了几处自制件，机器转得慢，却不再完全受制于人。", -1, card: WorkshopBlueprint),
                Option("整机翻新，先恢复产能",
                    "让维修班先修主轴，把机床调回能接活的状态。",
                    "油污被擦净，旧轴重新车过；第一批活件下线时，车间里有人轻轻敲了敲机身。", 5),
                Option("拆成教学样机",
                    "把机床搬进夜校，让学生自己试着拆装。",
                    "机器被推进夜校，学生围着它拆装；产能少了一台，能看懂它的人多了一批。", 0, insightGain: 2));

            yield return Challenge(Battle, Early, "工业生产", "空转的流水线",
                "夜班汽笛响过三遍，传送带只送出半成品。仓库堆着等不到的零件，工头把排班表揉成一团；保住产线，得先熬过这场空转。",
                "工头把能接续的工序重新排在一起，半成品挪到旁线，留待下一班处理。",
                preferredRewardCards: new[] { ContractLedger, TrialComponent });

            yield return Challenge(Battle, Early, "科研人才", "挖角风暴",
                "招聘展台摆到研究所门口，外文合同压着高薪数字。走廊里有人收拾纸箱，也有人把门锁重新拧紧；名单每少一个名字，剩下的课题就多一分重量。",
                "研究所按仍能接续的课题重排分工，有人把实验本递给刚接班的同事。",
                preferredRewardCards: new[] { WorkshopBlueprint, PeerReview });

            yield return Challenge(Battle, Early, "工业生产", "黑市精密件",
                "码头后巷的仓库只开半扇门，木箱里垫着防潮纸。买家用手电照铭牌，卖家催着快签；远处传来巡港的脚步声，箱盖还没完全合上。",
                "检验员把核过的零件单独放好，暂时不能确认来路和尺寸的木箱仍放在原处。",
                preferredRewardCards: new[] { TrialComponent, WorkshopBlueprint });

            yield return Challenge(Battle, Early, "工业生产", "断供前夜",
                "采购清单上的最后一批零件被红笔划掉，值班室电话一个接一个。生产线还在等料，替代方案摊满桌面；天亮前必须决定哪条线先停、哪条线先试。",
                "新排程已交给值班室，替代件送往检验台，采购员继续核对到货日期。",
                preferredRewardCards: new[] { ContractLedger, PrototypeLine });

            yield return RewardRoom(Reward, Early, "工业生产", "试制车间的领料桌",
                "换班前，管理员把几件留给试制组的旧工具和工序记录摆到领料桌上。练过一遍的学员还在，谁要带走图纸，可以请他指一指哪处尺寸没定。",
                new[] { ContractLedger, WorkshopBlueprint, TrialComponent, PrototypeLine },
                ("对照排班和领料册", "问管理员怎样在不耽误代工的时段借用设备。",
                    "管理员在领料册上标出了换班空档，请你把它和排班一起交给下一组。"),
                ("翻看机床测绘稿", "和学员一起找出图纸上还要复测的尺寸。",
                    "学员把与实物量过的几处签了名，没把握的仍留在页边。"),
                ("领走合格的试制样品", "让检验员说明哪些样品已经上机试过。",
                    "检验员挑出经得起再试的样品，把装配时遇到的问题也写进了交接单。"),
                ("约定共用工位", "问清设备停机和换班时，学员能到哪张台子练习。",
                    "工头留下了能腾出的工位，让第一班使用的人试过再报缺什么。"));
        }

        private static IEnumerable<(RunLevelDefinition, RouteStage)> MiddleRooms()
        {
            yield return Choice(Middle, "基础研究", "基础学科之问",
                "学术委员会的报告很薄，附着的预算表却很厚。有人指着长期无产出的公式，有人翻出车间里等不起的订单；窗外的实验楼空着半层，风从走廊尽头灌进来。",
                Option("全力支持长线理论",
                    "恢复理论课和实验排期，给长线课题留下人手。",
                    "实验楼重新排课，年轻研究员把铺盖搬进值班室；短期报表不好看，黑板上的推导却一天天连成线。", -5, card: PeerReview, storyFlag: "foundation"),
                Option("转向应用技术，先解近渴",
                    "先处理车间和实验室眼下都能交付的课题。",
                    "课题被拆成可交付的小块，车间和实验室开始对表；产出快了，最难的那部分被暂时搁在书架上。", 5, card: ContractLedger),
                Option("小规模试点，留一条根",
                    "留出实验室和课题组，继续做小范围试验。",
                    "只腾出一间实验室、一组人；规模不大，却让长线问题没有在预算表里彻底消失。", -1, insightGain: 1, storyFlag: "foundation-partial"));

            yield return Choice(Middle, "产业链建设", "产业链短板暴露",
                "一枚关键芯片断供，装配线停在半成品。采购员把替代型号铺满桌面，工程师摇头；车间主任盯着停转的传送带，等一个能立刻执行的决定。",
                Option("举国建厂，全链自主",
                    "从关键部件做起，把分散的试制和生产接起来。",
                    "旧厂房被重新划线，设备清单从螺丝排到光刻；短期只见投入，链条却开始一节节咬合。", -5, card: PrototypeLine, storyFlag: "autonomous-chain"),
                Option("继续寻找替代进口",
                    "让采购先寻找能接上现有装配线的进口件。",
                    "货代电话打个不停，仓库先保住不停线；每次换型号都像在别人的地基上改门。", 5),
                Option("承认差距，先学后追",
                    "安排技术组去看同行的产线，带着问题学工序。",
                    "技术组被派出去跟线学习，回来把笔记贴满墙；进度不快，但少走了几段弯路。", 0, card: TrialComponent, insightGain: 1));

            yield return Choice(Middle, "国际标准", "通信标准之争",
                "国际会议的会场里，标准草案一版接一版。东陆代表把提案放在桌角，阿斯特兰的现成方案已经印好；走廊上，几个新兴国家的代表低声交换名片。",
                Option("大力投入，力争提案入选",
                    "拿着东陆的草案和演示设备，争取把提案送进表决。",
                    "代表团连夜改稿，演示设备在会场外反复调试；声音不大，但每一页参数都自己算过。", -4, card: StandardsDraft),
                Option("跟随现成标准，先保互通",
                    "把设备先接入市场正在采用的网络。",
                    "设备很快接入现有网络，市场不再等；标准文本上的署名栏，却始终空着。", 5, storyFlag: "follower"),
                Option("联合新兴国家另起炉灶",
                    "邀有意另拟方案的代表共同起草和试验。",
                    "几国代表在一间小会议室里摊开联合草案；方案还不成熟，但桌上第一次不只一种口音。", 0, insightGain: 2, storyFlag: "allies"));

            yield return Choice(Middle, "科研人才", "人才回流潮",
                "机场到达口挤着接人的车，海外归来的学者推着贴满托运条的箱子。实验室钥匙、住房表格、孩子入学通知叠在一起；有人先问设备，有人先问能带几个学生。",
                Option("建实验室，给自主权",
                    "先交实验室钥匙，请归国者自行组队。",
                    "新实验室还带着装修味，课题组名单先贴上门；设备没到齐，讨论会已经开到深夜。", -4, card: PeerReview, storyFlag: "talent"),
                Option("按原体系安置，先稳秩序",
                    "由现有课题组安排岗位和工作交接。",
                    "编制和职称表排得很长，归国者被分进现有课题组；秩序稳住了，一些方向却要重新磨合。", 5),
                Option("重金引入少数领军者",
                    "把眼下能调动的设备和岗位交给几个领军团队。",
                    "欢迎横幅挂在研究所门口，几个团队先拿到资源；其他人还在等，走廊里的箱子没有全拆。", -3, insightGain: 2, storyFlag: "talent-partial"));

            yield return Choice(Middle, "应用方向", "民用与军用的取舍",
                "一项突破性技术同时出现在两份申请里：一份写着公共医疗，一份写着安全装备。样机只有一台，评审室的白板上，两条路线各占一半。",
                Option("优先民用，先惠及百姓",
                    "请社区医院先试用样机，留下使用者的反馈。",
                    "试用点排进社区医院，工程师背着样机跑基层；指标不算漂亮，使用者的话却记得很细。", 4, storyFlag: "public-support"),
                Option("优先军用，先保安全",
                    "将样机交给封闭试验场，优先完成安全方向验证。",
                    "样机被送进封闭试验场，参数反复加密；外界看不到进展，压力却一点没少。", 0, insightGain: 2),
                Option("二者并重，分线推进",
                    "将图纸和班组分开，两边分别安排试验。",
                    "一套图纸拆成两版，人手被拉得很紧；两条线都慢，却都不肯先停。", -2, card: PeerReview));

            yield return Choice(Middle, "国际合作", "外部联合施压",
                "几封措辞相近的照会同时送到，出口许可、学术签证、设备维保被列进同一张清单。会议室里有人主张硬顶，有人翻出中间商名单，窗外的货轮正在改港。",
                Option("强硬反制，公开立场",
                    "公开回应照会，把港口和生产安排稳住。",
                    "声明在晚间发出，港口照常亮灯；对方没有退，但国内的声音先齐了。", 5),
                Option("分化瓦解，逐个突破",
                    "按国家和项目分别沟通，争取还能继续的合作。",
                    "中间人连夜飞了几个国家，合同一页页拆开谈；封锁圈没有全松，却出现了几道缝。", 0, insightGain: 2),
                Option("隐忍蛰伏，埋头发展",
                    "把能腾出来的时间和人手调给试制。",
                    "公开回应很短，实验室的灯照常亮；不争一时口舌，把时间压进试制排期。", -2, card: TrialComponent));

            yield return Challenge(Battle, Middle, "产业链建设", "断供停摆",
                "仓库的货架一层层空下去，装配线从三班并成一班。替代件堆在检验台，合格章迟迟落不下；停线损失按小时算，试制队还在等最后一次测试。",
                "车间对着检验结果逐条登记能重启的工序，试制队把还有偏差的几批零件留下复查。",
                preferredRewardCards: new[] { TrialComponent, PrototypeLine });

            yield return Challenge(Battle, Middle, "国际标准", "标准会议拉锯",
                "会场外的走廊挤满说客，草案文本在打印机里反复吐出新版。投票时间被推迟，代表团连夜核对参数；每一页脚注都可能让方案少一票。",
                "表决过后，代表把收到的技术意见带回去，下一版草案从这些意见改起。",
                preferredRewardCards: new[] { StandardsDraft, PeerReview });

            yield return Challenge(Battle, Middle, "科研人才", "实验室争夺",
                "新实验楼只有一层能先交付，两个课题组都递了申请。设备清单压在桌上，钥匙只有一串；走廊里堆着木箱，谁先搬进去，谁就能先跑通下一轮。",
                "开门的实验室先登记能共用的时段，两组都留下了下一轮试验所需的清单。",
                preferredRewardCards: new[] { PeerReview, WorkshopBlueprint });

            yield return Challenge(Battle, Middle, "国际合作", "技术共同体排除制裁",
                "会议名单上没有东陆席位，酒店大厅的电子屏却滚动着新联盟章程。代表团在门外等答复，随行工程师把备用方案摊在行李箱上；这一趟不能白来。",
                "代表团收好了行李箱上的备用方案，把还能交换测试记录的地址另抄一份。",
                preferredRewardCards: new[] { StandardsDraft, TrialComponent });

            yield return RewardRoom(RareReward, Middle, "成果转化", "联合实验室的阶段交接",
                "几间实验室把这一阶段留下的样品、整册试验记录和联络簿送进同一间屋。白天负责生产的人今天也到了，手里带着一次没能通过的量产记录。",
                new[] { PilotTransfer, OpenTestRecords },
                ("接过中试移交材料", "请工艺员从那次没通过的试制讲起。",
                    "工艺员把量产时发现的问题附在规程后面，实验室在需要复测的地方签了字。"),
                ("抄录可公开的试验记录", "同记录人确认能给外部试验组查看的材料。",
                    "你拿到了可以交给合作方的记录，几处术语还附有原记录人的说明。"),
                ("核对跨组试验安排", "把下一轮各组能腾出的设备和时间写在一起。",
                    "两组挑出一段能共用的时间，并把中途需要换人交接的环节写下来。"),
                ("商议留档与清退", "请各组确认哪些材料还要复用，哪些已经有更新版本。",
                    "档案员把仍需反复核查的记录另存一份，过时的材料交各组依次确认。"));

            yield return RewardRoom(Reward, Middle, "国际标准", "标准草案交换会",
                "会议室的桌布还没撤，东陆和几国代表约好留下来对一次草案。桌角堆着参数表和台架记录，纸边的签名比正式会场名单要多。",
                new[] { StandardsDraft, PeerReview, WorkshopBlueprint, TrialComponent },
                ("带走联合草案", "请各方在仍需协商的条款旁写明联系人。",
                    "最后一页添上几组地址，下一次改稿时终于知道该直接去问谁。"),
                ("核对台架记录", "比较双方对同一项测试所用的工况和记录办法。",
                    "有几处差异来自工况，工程师把可以相互复测的项目圈起来。"),
                ("汇总互测样件", "看哪些样件已经完成双方测试，交接时附上记录。",
                    "会务员把样件与各自的试验编号一同装盒，请接手的人先对编号。"),
                ("商议联络办法", "约定下一版草案出现分歧时由谁先召集讨论。",
                    "有几位代表愿意轮值，会议室的预约本里多出几段能碰头的时辰。"));
        }

        private static IEnumerable<(RunLevelDefinition, RouteStage)> LateRooms()
        {
            yield return Choice(Late, "科研成果", "成果初现",
                "测试大厅的屏幕上，一条曲线终于越过旧纪录。年轻工程师先愣住，随后把记录本举过头顶；走廊里有人鼓掌，也有人提醒别把消息发得太早。",
                Option("高调宣传，争取声望",
                    "准备对外说明，请测试组先核准发布数据。",
                    "发布会背景板连夜搭起，参数被反复核对；外界追问技术来源，回答必须比数据更稳。", 5),
                Option("低调保密，继续深耕",
                    "暂把新纪录保留在内部，继续做重复试验。",
                    "消息被压在内部简报里，测试继续加码；外面安静，实验楼的车位却越来越满。", -2, card: PeerReview),
                Option("开放部分技术，换取合作",
                    "划出能公开的样机资料，发给潜在合作方。",
                    "样机资料被整理成可公开的版本，合作方开始回信；换来的不是掌声，而是几条新的试验线。", 0, insightGain: 2));

            yield return Choice(Late, "成果转化", "成果转化之困",
                "实验室样机在展台上很漂亮，到了车间却过不了批量关。工艺文件、成本表、良品率报告摊满桌面；厂方代表和研究员各指一处，谁都不肯先让步。",
                Option("建立产学研转化机制",
                    "让工艺员和研究员在同一处核对量产问题。",
                    "联合办公室挂牌，工艺员和研究员同屋办公；第一批量产件仍有瑕疵，但图纸终于能落到产线上。", -4, card: PrototypeLine, storyFlag: "commercialization"),
                Option("把成果继续锁在实验室",
                    "继续完善试验和论文，暂缓向工厂移交。",
                    "样机被擦净放回玻璃柜，论文和奖项先来；车间再问时，答复只剩“还在完善”。", 0, insightGain: 2),
                Option("卖给外国企业换现钱",
                    "按对方提出的条件签技术转让合同。",
                    "合同签得很快，账上多了一笔；核心工艺被写进附件，后面的路忽然变窄。", 8, storyFlag: "technology-outflow"));

            yield return Choice(Late, "科研人才", "新一代青年的选择",
                "校园招聘的展位从操场排到食堂，研究所的海报被风吹起一角。年轻人翻着薪资表，也翻着课题介绍；有人问能不能做真正的难题，有人先问城市和房价。",
                Option("提升科研人员地位与待遇",
                    "重新定科研岗位的薪酬，给长期课题留住人。",
                    "新薪酬表贴在公告栏，实验室岗位前排起队；难题仍难，但留下的人多了几分底气。", -4, card: PeerReview),
                Option("维持现状，让时间筛选",
                    "沿用现有招聘和考核办法，让应聘者自己决定。",
                    "招聘照旧，走留自便；有人留下，也有人把简历投向更稳定的地方。", 0, insightGain: 1),
                Option("短期功利导向，先看回报",
                    "把岗位和经费优先给交付周期短的项目。",
                    "项目被切成短周期考核，快出成果的方向挤满人；长线课题的桌前，椅子慢慢空了。", 7, removedStoryFlag: "talent"));

            yield return Choice(Late, "知识产权", "专利诉讼潮",
                "律师函一摞摞送到前台，海外律所的快递封条还没拆。法务把专利族谱铺满长桌，研发负责人指着最早的手稿；开庭日期排得很近，证据却要一页页翻译。",
                Option("组织应诉，逐项抗辩",
                    "请工程师和法务按专利项整理实验记录。",
                    "证据册装进几个行李箱，工程师跟着律师进会场；每一页实验记录都被翻到发毛。", -2, insightGain: 2),
                Option("绕开专利，改设计",
                    "重做被诉部分，给替代设计排试验。",
                    "研发组把方案推倒重画，替代结构试了一轮又一轮；进度被拖慢，路却越走越宽。", -3, card: TrialComponent),
                Option("接受和解，先保市场",
                    "接受暂时的授权条件，让产品留在市场上。",
                    "协议签在深夜，市场暂时保住；条款里的限制被折进抽屉，下次再碰。", 5));

            yield return Choice(Late, "信息公开", "舆论抹黑战",
                "海外媒体的标题一条比一条刺眼，社交平台上旧照片被反复截取。公关团队连夜写声明，工程师把测试原始数据整理成附件；发布会还没开，走廊里已经挤满追问。",
                Option("公开数据，正面回应",
                    "让公众查阅测试记录，并说明试验怎么做的。",
                    "原始记录被投上大屏，测试视频一帧帧放；质疑没有全消，但至少有了可核对的东西。", -2, card: OpenTestRecords),
                Option("冷处理，用产品说话",
                    "保留简短声明，把眼下的人手留给测试与交付。",
                    "声明很短，测试继续；骂声没有停，订单却在慢慢回来。", 4),
                Option("联合友好媒体，逐步澄清",
                    "邀请持续跟踪科技议题的记者现场核实。",
                    "几个长期关注科技的记者被请进实验室；报道不轰动，却把几个关键事实摆了出来。", 0, insightGain: 2));

            yield return Choice(Late, "发展方向", "我们为何而发展",
                "庆典彩排的灯从大厅顶棚扫过，墙上并排挂着两幅照片：一幅是发射塔，一幅是社区医院的新设备。文件最后一行空着，等一个方向性的回答。",
                Option("输出技术，开放合作",
                    "重新拟定技术援助和对外合作清单。",
                    "合作文本被重新翻出来，技术援助清单开始列项；星辰不只用来仰望，也被写进别人的建设图。", -4, card: StandardsDraft, insightGain: 1),
                Option("固守优势，独善其身",
                    "收紧出口安排，将技术留给现有项目使用。",
                    "核心参数被重新加密，出口清单收得更紧；优势还在，门却一扇扇关上。", 4),
                Option("削减长线科研，先回低端",
                    "缩减长期项目，把人手和预算调回现有订单。",
                    "预算表被重新平衡，长线项目被划掉；账面上轻了一些，实验室的灯暗下去一排。", 8));

            yield return Challenge(Battle, Late, "产业链建设", "全面断供先遣",
                "港口清单在同一夜被改红，关键设备、软件授权、维保服务一起停。仓库还有最后一批库存，替代线还没跑满；天亮前必须把能转的产线先转起来。",
                "值班室把仍能运转的工序贴在墙上，仓库开始按新的顺序发出手里的库存。",
                preferredRewardCards: new[] { PrototypeLine, TrialComponent });

            yield return Challenge(Battle, Late, "知识产权", "专利围猎",
                "几家海外公司同时提起组合诉讼，展会摊位被递上临时禁令。法务、研发、市场挤在一间会议室，证据和替代方案铺满地面；这场围猎不只冲着产品，也冲着信心。",
                "法务把已提交的证据和还需验证的替代设计分别归档，展会那边等着下一份通知。",
                preferredRewardCards: new[] { WorkshopBlueprint, PeerReview });

            yield return Challenge(Battle, Late, "信息公开", "舆论风暴中的发布会",
                "发布会场外举着标语，场内记者追问技术来源。演示设备刚通电，屏幕却闪了一下；工程师蹲下检查接口，主持人把下一张幻灯片压住。",
                "发布会结束后，工程师留在台前，逐项记下可以用试验回答的追问。",
                preferredRewardCards: new[] { StandardsDraft, PeerReview });

            yield return Challenge(Boss, Late, "产业链建设", "最后的封锁",
                "港口外的航标一盏盏熄灭，断供清单铺满长桌。仓库、实验室、发射场同时亮起应急灯；所有绕行过的缺口都在同一夜收拢，只剩一条必须正面穿过的封锁线。",
                benefitTarget: 300);

            yield return RewardRoom(Reward, Late, "成果转化", "量产试线开放日",
                "试线没挂彩带，检验台上只摆了几件退回的产品和本周的原始数据。工艺员请研究员来看看，哪些问题发生在实验室从没做过的那道工序。",
                new[] { PrototypeLine, TrialComponent, PeerReview, StandardsDraft },
                ("检查退回的产品", "请检验员把工位、批次与原来的试验记录对起来。",
                    "工艺员和研究员发现有一处偏差总在同道工序出现，带走了原始记录和一份样品。"),
                ("向当班师傅问工序", "跟着师傅做一遍交接，记下图纸上没写清的地方。",
                    "师傅请你把工人每天都在做的一次校准补上，给下一班试用。"),
                ("整理复测条件", "把可重复的条件和只能在产线上验证的条件分别记下。",
                    "两组把能立刻复测的项目排好，其余的等下一批上机再做。"),
                ("约定试线回访", "请车间定个有人能留在试验台旁的时段。",
                    "两组各留了一个对口的人，下次出现偏差时可以当面查记录。"));
        }

        private static (RunLevelDefinition, RouteStage) Choice(RouteStage stage, string topic, string name,
            string description, params StoryChoice[] choices) =>
            (new RunLevelDefinition(Event, topic, Period(stage), new StoryDefinition(name, description, choices)), stage);

        private static StoryChoice Option(string name, string description, string outcome, int fundsDelta,
            CardDefinition card = null, int insightGain = 0, string storyFlag = null, string removedStoryFlag = null) =>
            new StoryChoice(name, description, fundsDelta, card, insightGain, outcome: outcome,
                storyFlag: storyFlag, removedStoryFlag: removedStoryFlag);

        private static (RunLevelDefinition, RouteStage) Challenge(MapRoomKind kind, RouteStage stage,
            string topic, string name, string description, string aftermath = null, long? benefitTarget = null,
            IEnumerable<CardDefinition> preferredRewardCards = null) =>
            (new RunLevelDefinition(kind, topic, Period(stage), Briefing(name, description), aftermath,
                preferredRewardCards: preferredRewardCards?.Select(card => card.Id), benefitTarget: benefitTarget), stage);

        private static (RunLevelDefinition, RouteStage) RewardRoom(MapRoomKind kind, RouteStage stage,
            string topic, string name, string description, IEnumerable<CardDefinition> cards,
            params (string Name, string Description, string Outcome)[] actions) =>
            (new RunLevelDefinition(kind, topic, Period(stage), Briefing(name, description),
                rewardActionNames: actions.Select(action => action.Name),
                preferredRewardCards: cards.Select(card => card.Id),
                rewardActionDetails: actions.Select(action => (action.Description, action.Outcome))), stage);

        private static StoryDefinition Briefing(string name, string description) =>
            new StoryDefinition(name, description, new[] { new StoryChoice("查看安排", description, 0) });

        private static string Period(RouteStage stage) => stage switch
        {
            Early => "百废初醒",
            Middle => "封锁与自主",
            _ => "星辰决断"
        };
    }
}
