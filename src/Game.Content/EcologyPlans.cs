using System.Collections.Generic;
using System.Linq;
using Game.Core;
using static Game.Core.FacilityEffect;

namespace Game.Content
{
    internal static class EcologyPlans
    {
        private const string Water = "生态治理";
        private const string Industry = "产业转型";
        private const string Village = "民生协商";

        internal static IEnumerable<FacilityDefinition> AddCommon(IEnumerable<FacilityDefinition> previous) =>
            previous.Concat(new[]
            {
                Plan("pump_maintenance", "泵站代管协议", LossProtection, 6, OpeningDraw, 1, Water),
                Plan("staggered_water", "错峰取水排班", LaterTurnDraw, 1, OpeningDraw, 1, Water),
                Plan("workshop_rotation", "工段轮岗表", QueueCapacity, 1, FirstTurnHealthCost, 1, Industry),
                Plan("dust_records", "抑尘留档班", TurnBenefit, 2, QueueCapacity, 1, Industry),
                Plan("village_archive", "村口档案柜", OpeningBenefit, 2, topic: Village),
                Plan("patrol_handover", "巡护队晚班交接", OpeningDraw, 1, LaterTurnDraw, 1, Village)
            });

        internal static IEnumerable<FacilityDefinition> AddRare(IEnumerable<FacilityDefinition> previous) =>
            previous.Concat(new[]
            {
                Plan("flood_preparations", "联村汛期预案", LossProtection, 10, QueueCapacity, 1),
                Plan("quarry_dispatch", "旧矿修复调度", QueueCapacity, 2, OpeningDraw, 2),
                Plan("shared_warehouse", "茶竹合作社共用库", LaterTurnDraw, 2, FirstTurnHealthCost, 2),
                Plan("watershed_review", "流域公开复核", OpeningBenefit, 12, QueueCapacity, 1),
                Plan("joint_office", "跨村联席办公室", TurnBenefit, 4, LaterTurnDraw, 1)
            });

        internal static StoryDefinition WithPlans(int formerFloor, StoryDefinition story)
        {
            if (formerFloor is not (2 or 12 or 13 or 16 or 18 or 22))
                return story;

            var choices = story.Choices.ToArray();
            var first = choices[0];
            var second = choices[1];
            switch (formerFloor)
            {
                case 2: // 山脚下的新矿场
                    choices[0] = Attach(first, Plan("mine_permit", "矿区巡检许可", QueueCapacity, 1, OpeningDraw, 1),
                        "招工名单贴上了，有人托周师傅替他找名字。厂里交来「工厂巡检」簿，「矿区巡检许可」也签了字。陈老板答应每一季开工前先查一次，周师傅问他这次派谁去。头一班挑来两个人，其中一个也是刚招的，他请跟熟手先走一回，回来才好替下一季的人带路。",
                        "批文签下去，每季开工前都要抽人巡检。周师傅先问，去巡检的人原来的班谁来替？");
                    choices[1] = Attach(second, second.Facility, second.Outcome,
                        "许婶问，来年矿上要再开一块，是不是还能拿这张图到取水口比着看？她想让厂里也存一份。");
                    break;
                case 12: // 矿山到底要不要关？
                    choices[0] = Attach(first, Plan("quarry_shifts", "矿区班次保障书", LossProtection, 5, FirstTurnHealthCost, 1),
                        "工友下个月照上班。按签下的「矿区班次保障书」，以后临时停工，也得先跟当班的人把工钱算清。出门时下雨，周师傅想起来包里还有份「旧矿道排水记录」，说得留给镇里的人看一看。回矿上时他把消息也讲给没来开会的人。有人问班保到什么时候，他只能照纸上写的，说先到下个月。",
                        "周师傅想要个准话。今天把班留下，以后哪天不得不停了，得先和工友把这几天的工钱算明白。");
                    choices[1] = Attach(second, second.Facility, second.Outcome,
                        "周师傅问修复队，学完能不能直接去试岗？他回家得说清这中间有几天没工钱。");
                    break;
                case 13: // 矿山之外，还能靠什么生活？
                    choices[1] = Attach(second, second.Facility,
                        "还没谈成多少单，已经有几家肯合用货架、搭车送货。许婶拿来「本地产业互助计划」的草稿，说真要照着做，仓库和导览都得找人看。她暂时只能管早上的一班。第一次合着出货，竹器占去小半车，茶农愿意等第二趟，却想先把下次谁早谁晚说定。");
                    break;
                case 16: // 河边的酒店项目
                    choices[0] = Attach(first, Plan("hotel_permit", "酒店用地协调书", OpeningBenefit, 9, LaterTurnDraw, 1),
                        "「酒店用地协调书」上签了字，酒店可以先招人。低处两家等到最后，还是没听到排水要走哪条沟。「酒店排水争议」写进建设档案，等再谈图纸，他们还要来问。走前有个人说，他家女儿也来填了报名表，想来酒店做工是真的，怕水进院也是真的。他请下回看图时把两边都叫上。",
                        "酒店一开筹备，低处几家的排水往哪儿走，就得跟着项目一趟趟谈。今天来的两家还在等准话。");
                    choices[1] = Attach(second, second.Facility, second.Outcome,
                        "许婶问，下回换一家来盖，也得从这条线往里退吧？规划员说，这张图会跟约定放在一处。");
                    break;
                case 18: // 茶园水源议事会
                    choices[1] = Attach(second, Plan("irrigation_rota", "灌渠公示轮值", LaterTurnDraw, 1, QueueCapacity, 1),
                        "新时辰贴上渠首，茶农和下游各有人去看。许婶把这回「茶农议事会」的记录给你，说隔几天还得回去问问够不够用。「灌渠公示轮值」也有了草稿，有人接下，才好约定谁天天去守闸抄水位。头一个想报名的人拿着表看了半天，说他能守天亮到吃早饭，之后还要去茶地，得有人来换他。");
                    break;
                case 22: // 游客越来越多，是好事吗？
                    choices[1] = Attach(second, second.Facility,
                        "头一回照时辰接车，村口清静了些，有几家却少卖了茶。导览员写了份「分时入村公约」草稿，车来谁接、走后谁收拾，他都找人问过。最早反对的一户来问，能不能把早来的一车带到他们那条巷，也好让客人知道里边有茶卖。接下这份草案的人，下回还得去那家坐坐。");
                    break;
            }
            return new StoryDefinition(story.Name, story.Description, choices, story.RandomCardChoiceIndex);
        }

        private static StoryChoice Attach(StoryChoice choice, FacilityDefinition facility, string outcome, string hint = null) =>
            new StoryChoice(choice.Name, choice.Description, choice.FundsDelta, choice.Card, choice.InsightGain,
                facility, outcome, commitmentHint: hint);

        private static FacilityDefinition Plan(string id, string name, FacilityEffect effect, int benefit,
            FacilityEffect drawback = None, int cost = 0, string topic = null) =>
            new FacilityDefinition("eco_plan_" + id, name, effect, benefit, drawback, cost, rewardTopic: topic);
    }
}
