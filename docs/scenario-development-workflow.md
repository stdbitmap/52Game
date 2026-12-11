# 52Game 项目概况与剧本开发工作流

剧本内容更新于 2026-12-11。四个剧本均已接入各自的开局、构筑、三期内容和结局。

## 项目现状

52Game 是一款分期路线式卡牌构筑游戏。玩家选起始牌组，在挑战、抉择和奖励之间走路线。挑战中将牌放进队列并按槽序结算，挑战收益累加到整局。阶段为第 1–10、11–20、21–30 层，固定节点在第 1、16、30 层。现行路线累计目标为 1800。各剧本根据 Boss 结果、累计收益和剩余生命资源结算。

| 剧本 | 当前内容 | 下一轮可沿用的主线 |
| --- | --- | --- |
| 青溪十年 `ecology` | 内容版本 17，47 个房间标题，有独立牌库、方案、事件链和三种结局 | 青溪镇的调查治理、产业转型和十年验收。开发其他剧本时可参考牌、事件、奖励之间的关联做法 |
| 东陆星辰 `technology` | 内容版本 15，47 个房间、35 张卡牌、26 项方案。版本 9–14 按各自内容回放 | 百废初醒 → 封锁与自主 → 星辰决断 |
| 青岚竹编 `culture` | 内容版本 11，44 个房间模板，31 张可见卡牌及独立插画 | 回镇接棒 → 爆单与两难 → 守艺与续作 |
| 德海五金 `economy` | 内容版本 11，40 个房间模板，34 张可见卡牌及独立插画 | 接厂与保交付 → 扩张与断单 → 转身与交接 |

[剧本目录](../src/Game.Content/ScenarioDefinition.cs) · [分期房间配置](../src/Game.Content/PhasedRouteContent.cs) · [青溪镇剧情交接](ecology-story-handoff.md)

普通挑战胜利时有 5% 概率混入一张稀有牌。四个剧本按房间编写奖励行动，本轮修订了 15 个房间的简报、抉择或回执。青岚竹编、德海五金的特色起始牌具有固有，各有两张消耗牌。65 张插画沿用原图集的手绘厚涂，用内置 ImageGen 生成，并按稳定卡牌 ID 接入。 [文案修订](../src/Game.Content/FollowupStoryText.cs) · [通关奖励](../src/Game.Content/PlaytestVictoryText.cs)

新局在普通奖励房选包时最多恢复 3 点生命。地图优先避开连线上相邻同名的房间，青岚竹编和德海五金各补了 3 个奖励房。四条路线按各自牌库校准普通挑战和最终战。青溪十年提高了构筑卡牌的收益，普通牌无条件收益上限为 15。 [难度与奖励配置](../src/Game.Content/FollowupPlaytestFeedback.cs)

四个剧本统一使用三种剧情结局。存活且未通过最终挑战时进入失败结局。通过后，累计收益低于 1800 为普通结局，达到 1800 为完美结局。结算页显示本场得分和累计收益。生命归零时显示游戏失败，无结局剧情。 [结算规则](../src/Game.Core/RunSession.cs)

### 工程入口

| 层 | 负责的内容 |
| --- | --- |
| [Game.Contracts](../src/Game.Contracts) | 卡牌定义、效果、关键字、实例、战斗命令和快照，以及剧本的术语与结局文本 |
| [Game.Core](../src/Game.Core) | 槽序结算、分期地图、单局进度、奖励包和存档回放 |
| [Game.Content](../src/Game.Content) | 组装各剧本的牌库、开局、方案、房间池和历史内容版本 |
| [BattleUI](../52Game_unityGUI/Assets/BattleUI) | Unity 表现层，显示剧情、卡面、选择、结算记录和结局 |

项目记录的 Unity 版本是 6000.6.10f1。编辑器安装情况见开发交接。打开 `52Game_unityGUI`，从 `RunDemo.unity` 走正常流程。单场复现从 `BattleDemo.unity` 进入。项目通过 `file:../../src` 引用战斗源码，验证镜像保留这个目录关系。 [开发交接](../AGENTS.md) · [卡牌模型](card-model.md)

## 剧本开发顺序

1. **定好三期主线和构筑方向。** 用一页记录玩家身份、收益与生命资源的叫法、前中后期各自要解决的问题、三个固定节点和三种结局。给两套起手各定一个可用现有效果实现的构筑方向。给每期的挑战、抉择、奖励各写一个例子，明确谁提供材料、为什么有这张牌或加成。入口是 [ScenarioTerms](../src/Game.Contracts/ScenarioTerms.cs) 和 [剧本目录](../src/Game.Content/ScenarioDefinition.cs)。
2. **做通最小内容组合。** 用现有 30 层路线接入两套起手、一小组普通牌和稀有牌，保留当前“五张基础牌和一张起手特色牌”的起步结构。再接一场有代价的抉择、一处能看到并领取奖励的房间。先确认开局选牌、打一场、领奖、回地图、退出读档都能串起来。牌的效果、关键字、稀有度和资源地址由 `CardDefinition` 提供，图鉴会随当前单局配置收录。配置文件可按剧本拆出牌库和房间表，参考 [EcologyCards](../src/Game.Content/EcologyCards.cs) 和 [CardCatalog](../src/Game.Content/CardCatalog.cs)。
3. **按时期补齐房间、奖励和结局。** 保留第 1 层开局、第 16 层稀有奖励和第 30 层 Boss 三个固定节点。用 `RouteStage` 挂接普通节点，每期都有挑战、抉择和奖励候选。随机抽到的房间要能独立讲通。抉择写齐选项、效果和选后回执，挑战与奖励写齐简报、领取行动和回执。用 `PreferredRewardCards` 关联主题牌。若启用与生态相同的手动加成领取，明确哪些是主动领取的草案、哪些是随抉择兑现的承诺，并核对 `CommitmentHint` 与实际发放。 [房间配置](../src/Game.Core/RoomEvents.cs) · [奖励包](../src/Game.Core/RunSession.Rewards.cs) · [生态扩充示例](../src/Game.Content/EcologyRouteExpansion.cs)
4. **先测牌，再调挑战曲线。** 测试关卡里用固定种子复现每个核心组合。涉及检索、移牌、馈赠、消耗和条件追加收益时，分别测成功与未触发的情况。回到正常路线，用起手、常见成型牌组和少量增益三种情况各走几个种子，记录每回合可打出牌数、实际收益、败战成本和 Boss 结果。以本剧本的实测结果调整各期门槛，优先检视开局首战与中后期的增长是否接得上。 [挑战参数入口](../src/Game.Core/RunSession.cs) · [独立关卡 CLI](../52Game_unityGUI/Assets/BattleUI/BattleScreen.Debug.cs)
5. **补表现，交付可接手的构建。** 对照卡面、奖励页、图鉴的规则描述，再补卡图、战斗分期背景、配乐和结局素材。新 Unity 资源带同名 `.meta`，替换时保留原 GUID。生态有专属结局界面，其他剧本首轮可用 `ScenarioText` 和现有通用界面呈现三种结果。交接记录给出内容版本、改动入口、可复现种子、实际执行的检查，以及需要随包发放的署名与许可。 [卡牌资源约定](card-model.md#配置卡牌资源) · [生态结局界面](../52Game_unityGUI/Assets/BattleUI/RunScreen.Ending.cs)

### 《东陆星辰》内容与复现

在主菜单选择「东陆星辰」。第 1 层「百废待兴」的三项政策分别发放订单排程、科研复核和并行试制的起手。第 16 层「联合实验室的阶段交接」提供稀有奖励，第 30 层进入「最后的封锁」。普通挑战、抉择和奖励按区域抽取。自版本 13 起，三期正文按文件独立维护，房间的稳定名称和原有结算效果仍由房间表提供。 [配置入口](../src/Game.Content/TechnologyScenarioContent.cs) · [房间表](../src/Game.Content/TechnologyRouteContent.cs) · [前期](../src/Game.Content/TechnologyNarrative.Early.cs) · [中期](../src/Game.Content/TechnologyNarrative.Middle.cs) · [后期](../src/Game.Content/TechnologyNarrative.Late.cs)

版本 13 的前期从港口复工、发薪和保留实验室开始。中期让工厂和实验室决定怎么训练接班人、复做试验并互认结果。后期到医院和其他使用现场检验这些成果能否交付、维护与复查。人物随各期反复出现，每个随机房间交代自己的来由和在场人的诉求。66 项开局与事件选项写清行动的代价及选后回执，84 项领奖行动对应房间里能带回的材料和协作。四项承诺按原条件兑现，剧情标记继续影响后续简报、回执和结局。 [文案接入](../src/Game.Content/TechnologyNarrative.cs)

最终战的目标基准为 365 科技点。存活结局为「验收单退回」「站稳脚跟」「星辰之约」。选择记录可补充结局细节。生命归零后可以重试当前区域。 [结局文本](../src/Game.Content/TechnologyEnding.cs) · [检查点读取与回放](../src/Game.Core/RunSave.cs)

科技自版本 9 起，三期战斗和第 30 层 Boss 分别从 `BattleArt/Technology` 加载 16:9 插画，四种结局从 `EndingArt/Technology` 加载方图。窄屏把插画移到正文上方。版本 8 和更早的存档继续读取原图谱。 [战斗插画](../52Game_unityGUI/Assets/BattleUI/Resources/BattleArt/Technology) · [结局插画](../52Game_unityGUI/Assets/BattleUI/Resources/EndingArt/Technology)

科技自版本 11 起，牌库包含 1 张基础牌、23 张普通奖例牌、10 张稀有奖例牌和 1 张事件诅咒牌。35 张卡图使用内置 ImageGen 绘制，参考生态《工厂巡检》和《清洁生产协议》的明亮配色、大块水粉笔触和清楚的轮廓。按卡牌 ID 从 `CardArt/Technology` 加载到手牌、领奖和图鉴。 [卡牌插画](../52Game_unityGUI/Assets/BattleUI/Resources/CardArt/Technology)

#### 与生态的完成度对照

| 内容 | 生态 v15 | 科技 v10 | 科技 v11 |
| --- | --- | --- | --- |
| 房间模板 | 47 | 34 | 47。每期多 2 个抉择、2 个奖励，前中期共用 1 个固定发牌房 |
| 卡图与关键字 | 35 张，含五类关键字 | 35 张，没有关键字 | 35 张独立卡图，覆盖固有、馈赠、消耗、应急和诅咒 |
| 方案 | 26 项，含剧情承诺 | 6 项，到包即领取 | 26 项，其中 20 项有代价。奖励方案可选领，重复可叠加 |
| 选择后果 | 事件发牌、承诺兑现、后续叙事 | 生命值、Insight、卡牌和剧情标记 | 4 项承诺当场兑现，3 处按暗记补叙，进口捷径会带来诅咒牌 |

从「夜校里的图纸」「人才回流潮」「成果转化之困」和「样机旁的听证桌」可兑现方案。前中期的「值班室里留着图」自动发放「机床测绘图」。版本 13 在「第一次封锁」用高价库存保本批交付的选项即时恢复生命值，并把「积压采购单」留在牌组里。 [房间扩充](../src/Game.Content/TechnologyRouteExpansion.cs) · [方案配置](../src/Game.Content/TechnologyPlans.cs)

测试关卡可用种子 52 和下列组合复现压队。目标设为 100 可以观察到结算过程，`hand` 返回实际实例编号。

```text
scenario technology
setup 3 100 2
deck technology_prototype_line technology_trial_component technology_shift_log technology_shift_log
reset 52
hand
```

将「共用试制线」放到首槽后用 `end` 结算。牌在手里时可继续排到后槽，牌在牌堆里时可以观察压队和追加收益。通过同级 `52GameTest/TechnologyCardVerification` 运行固定牌序的成功和落空用例，通过 `52GameTest/TechnologyVerification` 重放版本 8 的种子 52 存档并验证新版的三期路线、分级和区域检查点。

科技版本 12 校准了普通挑战的每回合收益基准。前期为 21–26，中期为 25–31，后期为 31–43，各关仍有 ±3 点总目标波动。Boss 仍以 300 点为基准，A 和 S 仍分别以累计 1400 和 1800 科技点为门槛。

对照验证使用相同的 18 个种子，每个版本各跑 54 局，覆盖保命少领奖、选择性领奖及优先构筑。少领奖的通关数从 1/18 提升到 9/18，中期普通败战次数从 67 降到 36。全部失败局数从 21 降到 11，Boss 战达标局数均为 21。逐局记录在 `52GameTest/TechnologyVerification`。版本 11 的种子 17 在第 12 层恢复后仍要求 3 回合取得 91 点，先前路线、累计收益、方案和牌组均已核对。`TechnologyExpansionVerification` 同时核对版本 9、10 的二进制奖励存档。

`TechnologyNarrativeVerification` 对照 47 个房间的 v12、v13 配置，并回放 v12 已选择开局政策的原始存档。`TechnologyCompletionVerification` 在实际路线核对四项承诺、固定发牌和「积压采购单」。同种子对照的 27 局在累计科技点、剩余生命、挑战胜负及结局等级上逐局一致。日志位于 `52GameTest/UIReview`。

Windows 试玩包位于 `52GameTest/Release/站在十字路口的人-东陆星辰-v13-Windows-2026-12-08.zip`，内附音乐署名和字体许可。Unity 资源检查和独立 Windows 构建已通过。35 张卡图总览放在 `52GameTest/TechnologyCardArt/35-card-art.png`。

### 《青岚竹编》与《德海五金》

在主菜单选择对应剧本。青岚竹编按工坊信誉维持路线，以老竹刀、卷边订单簿或工坊老照片起手。德海五金以经营余量维持路线，起手分别从周转账本、首件检具和班组交接展开。第 16 层各有三份主题稀有奖励和一个核销选项，玩家可以用核销奖励从牌组移除一张牌。 [青岚竹编配置](../src/Game.Content/BambooScenario.cs) · [德海五金配置](../src/Game.Content/HardwareScenario.cs)

两条路线的最终挑战目标基准分别为 410 和 440。德海五金在最终挑战前确认经营意向，行动日志保存选项序号，普通和完美结局按意向生成尾声。青岚竹编在普通和完美结局用途中记录的试行方案与抉择补充尾声。两剧本在生命资源归零时均可重试本区域。 [单局与存档](../src/Game.Core/RunSave.cs)

## 内容版本与验收

### 存档兼容

每个剧本有独立的内容版本。改卡牌效果、初始牌组、奖励抽样、房间池或选项索引时，以当前版为底新建 `RunDefinition`，在 `ScenarioDefinition.FindRun` 中保留旧版。已发布的剧本 ID、卡牌 ID、旧选项顺序和动作编号继续用于旧档回放。验证时分别开一个新局并恢复一份上一版存档，因为同一个 Windows 包可能读到历史规则。遇到效果差异，先记录包名、存档内容版本、卡牌 ID 和复现步骤。 [版本分发](../src/Game.Content/ScenarioDefinition.cs) · [存档与回放](../src/Game.Core/RunSave.cs)

### 检查顺序

| 检查 | 最少需要的证据 |
| --- | --- |
| 规则与回放 | 核心卡组合有固定牌序或种子，确认实际收益、送入的区域和触发条件。旧版检查点恢复到原来的房间、牌组和候选奖励 |
| 整段流程 | 从主菜单选剧本，经过开局、挑战、抉择和领奖并返回地图。看一次胜负结算与失败返回。完成三期内容后走通达标、阶段性和失败三种结果 |
| 界面与构建 | 用独立测试存档验证实际可点、可领、可读。Windows 测试包开启 Development Build，包含 `BattleDemo` 和 `GAME52_TEST_LEVEL`。普通发布用默认场景列表 |

下列命令的工作目录是工作区的内层 `52GameTest/52GameTest`。当前需先修正验证项目的源码引用并准备 .NET 还原所需的引用包。 [本机验证环境](../../52GameTest/52GameTest/README.md#战斗规则)

```powershell
dotnet run --project Tests/Game.Battle.Tests --configuration Release --artifacts-path ./artifacts/scenario-rules --disable-build-servers -p:BuildInParallel=false
dotnet run --project PhasedMapVerification --configuration Release --artifacts-path ./artifacts/scenario-map --disable-build-servers -p:BuildInParallel=false
dotnet run --project RewardPackageVerification --configuration Release --artifacts-path ./artifacts/scenario-rewards --disable-build-servers -p:BuildInParallel=false
```

Unity 镜像可以复用内层验证目录 `Unity/` 的地图、结算和奖励冒烟脚本。已有脚本包含生态专用场景与断言。开发科技等剧本时，把剧本 ID、房间名称和奖励预期换成对应测试样例。公司名设为 `52GameTest` 并使用独立产品名，构建、回放样例和日志放在内层验证目录。 [验证和打包入口](../AGENTS.md#当前包与验证)
