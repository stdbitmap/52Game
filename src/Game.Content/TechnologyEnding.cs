using Game.Core;

namespace Game.Content
{
    public static class TechnologyEnding
    {
        public static (string Title, string Narrative) ForRun(RunSession run)
        {
            if (run.EndingOutcome == RunEndingOutcome.BossDefeat)
                return ("验收单退回",
                    "验收员把报告退回桌上。第二家车间交来的部件没有撑完整轮测试，发射计划只得往后排。周岚在缺项旁写上送检批次，让各组把故障发生时的读数留下来。\n\n" +
                    "韩师傅回厂时，夜班正要开机。他把失效的部件放到当班检验员手边，跟对方约好先复测这一件。方会计重新排了回款表，把接下来一个月还能用来试制的预算写给实验室。");
            return run.ContentRevision >= TechnologyNarrative.Revision ? Current(run) : Previous(run);
        }

        private static (string Title, string Narrative) Current(RunSession run)
        {
            string Detail(string flag, string line) => run.HasStoryFlag(flag) ? "\n\n" + line : string.Empty;
            string CombinedDetail(string first, string second, string line) => run.HasStoryFlag(first)
                ? Detail(second, line) : string.Empty;

            return GradedScenarioEnding.PresentationGrade(run) switch
            {
                RunEndingGrade.S => ("星辰之约",
                    "后来，火箭发射前的最后一次联检，控制室把读数报给了港口试制厂。周岚守在验收桌边，听见对面照着交接单念出相同的一串数，才在自己的副本上签字。船坞那边已经换了夜班。韩师傅的徒弟还没交表，等着补记这一笔。\n\n" +
                    "火箭越过堆场上空的时候，吊车和宿舍楼的玻璃挨次亮了一遍。天亮后，实验室把原始记录和下次复测的日期一并挂了出来。林澄把值班电话改成组里的号码，带上空饭盒去接轮休的同事。" +
                    Detail("public-support", "社区医院也回了电话。新设备在早班接诊前验收完毕，库房照着留存的清单找到了可以就近领用的替换件。") +
                    CombinedDetail("autonomous-chain", "commercialization", "试制厂把补件交给第二家车间做。送回来的头一批有两件被退检。车间问清是哪一步出了偏差，下午就带着新批次来重验。")),
                RunEndingGrade.A => ("站稳脚跟",
                    "旧供应商的回函又一次写着暂停交货。周岚在回函下面钉上几页本地复测记录，先放行已经验过的型号。另一种部件还没有替代件，仓库从今天起按班领用。\n\n" +
                    "港口晚班点灯时，韩师傅把一把退回过两次的量具交给新来的检验员。对方独自查到原始记录，沿着标有偏差的数据从头量了一回。韩师傅听他报完，提起饭盒去赶末班车。" +
                    Detail("talent", "当年回来做课题的人已经把夜班排给了接过他们工作的学生。交接簿上，那名学生第一次把自己的名字写进了负责一栏。")),
                RunEndingGrade.B => ("夹缝求生",
                    "装货的卡车照常来。方会计先核过这批代工的回款，把当月工资挨个填上，留给试制的那一栏只够付一套新料。林澄从返工单里挑了一张，把下次复测排到产线有空的周日。\n\n" +
                    "交班时，周岚把半成品、量过的尺寸和没通过的项目装进同一只抽屉。她在最上面夹了一张纸，请接班人先看背面的停机记录。这个工位下个月还开，试到哪里也还有人记得。" +
                    CombinedDetail("path-dependence", "import-dependence", "仓库把旧订单的零件和临时买来的高价件分开放。方会计来核账时，货款已经付清，下一次要换什么仍得问供货商。")),
                _ => ("失败",
                    Stoppage(run.State.Floor) +
                    "\n\n班长叫来档案员，把最后一班没做完的项目逐项写进交接簿。人陆续走了，簿子还摊在桌上，留着开头那一页。\n\n可以从当前区域起点重试。先前区域的进度与已读简报会保留。")
            };
        }

        private static string Stoppage(int floor) => RunMap.StageForFloor(floor) switch
        {
            RouteStage.Early => "方会计把今天的停工单夹进工资册。港口新贴的招工告示还没有揭，厂门口已经有人等着问明天的班还上不上。",
            RouteStage.Middle => "共用试验台的预约表写到了下周，库房能交给各组的试件却已经用完。周岚挨个打电话，让带着样品上路的人先回去。",
            _ => "电话里传来最后一家供应商的回话，约好的补件也不发了。周岚把验收桌上的封条翻过来，在空白处写下停机时间。"
        };

        private static (string Title, string Narrative) Previous(RunSession run)
        {
            string Detail(string flag, string line) => run.HasStoryFlag(flag) ? "\n\n" + line : string.Empty;
            string CombinedDetail(string first, string second, string line) => run.HasStoryFlag(first)
                ? Detail(second, line) : string.Empty;

            return run.EndingGrade switch
            {
                RunEndingGrade.S => ("星辰之约",
                    "发射塔下的灯依次亮起，海风把旗面吹得笔直。曾经停转的产线、空过的实验室、被退回的采购单，都在同一夜里退到远处；屏幕上那条曲线稳稳爬升，像一条终于接上的链条。\n\n" +
                    "东陆没有神话。它只是在每一个看似“不划算”的岔路口，选择相信那些看不见回报的投入。多年以后，人们仰望自己国家发射的星辰时才明白——国运，从来不是等来的，是一代代人算出来的。" +
                    Detail("public-support", "社区医院的新设备也在同一天开机。") +
                    CombinedDetail("autonomous-chain", "commercialization", "链条从图纸一直咬合到产线。")),
                RunEndingGrade.A => ("站稳脚跟",
                    "封锁没有消失，清单仍贴在港口办公室的墙上。但仓库不再只剩一种来源，实验室不再只等一套设备，青年研究员的名字开始出现在自己项目的首页；路还窄，却已经能自己往前走。\n\n" +
                    "星辰没有一次点亮整片夜空，它只是先把最近的几颗固定住。东陆站住了脚，下一步才有资格谈更远的地方。" +
                    Detail("talent", "归国者带回来的学生已经能独立带组。")),
                RunEndingGrade.B => ("夹缝求生",
                    "封锁线仍在，低端订单仍占着大半账本。自主的种子没有死，只是被压在更薄的土里；每次想往上长，都要先绕过一道许可、一张专利、一条断掉的供应。\n\n" +
                    "这不是终点，也不是胜利。它只是把门留住了一条缝——下一次有人推开时，至少不必从零开始。" +
                    CombinedDetail("path-dependence", "import-dependence", "旧借据和绕远路的箱子仍堆在仓库角落。")),
                _ => ("失败", "生命值归零。封锁线合拢，最后一条试制线停转；读档可回到当前区域重新选择路线。已见剧情保留，未走完的路仍可再走。")
            };
        }
    }
}
