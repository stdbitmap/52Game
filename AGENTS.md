# 52Game 开发交接

接手环境更新于 2026-12-08。项目面向玩家的名称为《站在十字路口的人》。

## 接手入口

- 本文件所在的 `52Game` 是正式仓库，当前放在 `D:\Windows\Desktop\Game\52Game`。Unity 工程在 [52Game_unityGUI](52Game_unityGUI)，从 [RunDemo.unity](52Game_unityGUI/Assets/Scenes/RunDemo.unity) 进入主菜单。该场景也是 Windows 构建的首个场景。
- 工程记录的 Unity 版本是 **6000.6.10f1**。当前机器确认装有 **6000.6.8f1**，尚未找到 6000.6.10f1，也未验证用 6000.6.8f1 打开或构建工程。复现交付构建时按 [ProjectVersion.txt](52Game_unityGUI/ProjectSettings/ProjectVersion.txt) 选择编辑器。
- `Assets/Scenes/BattleDemo.unity` 是独立测试关卡。编辑器运行 `RunDemo` 后从主菜单进入，也可直接打开 `BattleDemo` 运行。`Assets/Scenes/RoomEvent.unity` 由地图以 Additive 模式加载，使用同一个 `RunSession`。
- Unity 的 `Packages/manifest.json` 通过 `file:../../src` 引用 `com.game52.battle`。新 Unity 资源要带同名 `.meta`，现有资源保留 GUID。移动验证工程时保留这个相对路径。
- 正式工作区有未提交改动和新增文件。接手时继续在这一工作区开发。旧的五槽之前方案只作历史参考，现行玩法与接口见 [卡牌模型](docs/card-model.md)。
- 科技、文化、经济的内容开发入口见 [项目概况与剧本开发工作流](docs/scenario-development-workflow.md)。
- 主菜单的「新手教程」进入独立五层练习。路线复用正式地图、挑战与奖励界面，覆盖排牌顺序、生命消耗、获取与花费 Insight、领卡和手动获取方案。练习进度和正式存档分开。[教程配置](src/Game.Content/BattleTutorial.cs)

## 当前规则与代码入口

| 模块 | 当前行为 |
| --- | --- |
| 单局与地图 | 四个剧本的新局使用 `RunMap.Phased.cs` 的 30 层路线。1–10、11–20、21–30 分别是前、中、后期。第 1 层初始、第 16 层稀有奖励、第 30 层 Boss。普通层有 2–4 个等分节点，各期普通节点按约 50% 挑战、30% 抉择、20% 奖励分配。路线按列顺序连到下一层，每节点 1–2 条入边、1–3 条出边，起点和终点各免去相应一侧。每条路线每期有 3–6 个普通挑战。 |
| 累计收益与结局 | `RunSession.CompleteEncounter` 累计挑战实际收益，普通败战已有收益也计入。新版四个剧本的生命归零只显示游戏失败。存活但未打过 Boss 时进入失败结局，保留生命和结算画面。打过 Boss 时，累计收益达到 1800 点进入完美结局，低于 1800 点进入普通结局。 |
| 挑战难度 | 普通挑战为 1–4 回合，分期每回合目标由 `FollowupPlaytestFeedback.cs` 配置。Boss 固定 6 回合，青溪十年、东陆星辰、青岚竹编、德海五金的目标基准分别为 435、365、410、440。实际目标附加 ±3 波动。每轮扣除等于回合数的生命，普通败战追加扣 14。青溪十年初始民意为 100，其他剧本为 130。 |
| 卡牌与战斗 | `CardDefinition` 保存效果、关键字、稀有度和资源地址，`CardInstance` 保有独立编号。手牌上限 8。队列默认 5 槽、临时容量 1–8，单张牌按压入、打出、结算效果、出队顺序处理。开始下一回合重置为当场基础容量。 |
| 关键字 | 馈赠手动拖入空槽即结算并移出本局牌组。消耗在结算后移出本场。应急仅最后一回合可打出。固有在开局洗牌完成后按局外牌组顺序排到抽牌堆顶，场内重洗按普通牌处理。诅咒正常抽到，无法打出。单实例每回合只打出一次，进入手牌重置资格。 |
| 开局、抉择与奖励 | 新局每套起始牌由五张 4 点收益基础牌和一张正常牌组成。奖励包可直接选择，花 1 点 Insight 可预览。选择普通奖励房的任意奖励包时最多恢复 3 点生命，恢复到开局上限为止。固定奖励在二级清单自动发放。可选领牌和删牌各自打开三级界面，普通方案在二级清单点击「获取」。二级「继续」放弃未完成项。独立奖励房、提前完成和 Boss 仍可提供加成。稀有奖励房可抽到删牌，按实例移除。 |
| 生态方案 | `EcologyPlans.cs` 扩充至 26 种方案，其中 23 种同时有收益和代价。部分方案从第 2 回合起增减基础抽牌。同名方案可叠加收益和代价。矿场扩建、矿山去留与河边酒店事件中的承诺随抉择兑现，暗示文案由对应选项的 `CommitmentHint` 提供。 |
| 分期内容 | `PhasedRouteContent.cs` 配置节点题材和时段。生态版本 15 有 47 个房间标题，`EcologyRouteExpansion.cs` 给每期新增 3 个抉择、1 个奖励。村口公示栏为全期事件，茶园水源议事会在中、后期出现。地图选定的节点自带简报、抉择效果和奖励行动。前、中期可抽到「夜班里的烟尘」，进房取得「夜间抑尘」。`EcologyScenarioContent.cs` 保留青溪镇旧版固定路线。 |
| 表现与音频 | `StoryPlayback` 播放节点剧情，保留关键提示的颜色。抉择和奖励自动淡入选项，战斗须点击进入。设置中的剧情速度为 0 时立即显示全文。`BattleResult.SettlementSteps` 驱动金框、逐效果反馈和真实出入队。各剧本的战斗插画按路线前、中、后期选择。`GameAudio` 共用循环 BGM 音源，拿牌和落槽有不同的纸声。 |

## 存档、内容与资源

- 正式 Windows 版在改名后沿用 `%USERPROFILE%/AppData/LocalLow/DefaultCompany/52Game_unityGUI/52GameRun.save`。主菜单有「继续游戏」和需确认的「放弃存档」。游戏失败时，有区域检查点的单局将检查点写入存档，可在失败页重试本区域；无区域检查点的单局会清除失败存档。存活结局保存最终结算。 [存档界面入口](52Game_unityGUI/Assets/BattleUI/RunScreen.cs)
- `RunSave.cs` 记录剧本 ID、内容版本、种子与动作日志。新奖励包在战斗结算后、查看包内容、选包、完成一个可选奖励和离房时写检查点。读档重建同一候选组和已完成项。战斗入房存档会重开该场挑战，累计收益、方案等级、逐轮扣血和固定事件牌由回放重建。
- 现行「青溪十年」为 17、「东陆星辰」为 15、「青岚竹编」和「德海五金」均为 11。新局路线优先避开与上层连线节点同名的房间，并尽可能让同层房间标题不同。普通挑战胜利时有 5% 概率把一组奖励中的一个候选替换成稀有牌。旧档按各自版本的名称、卡牌、奖励顺序和选项回放。科技版本 13 重写了 47 个房间的简报、抉择、领奖和结局，沿用 35 张构筑卡牌和 26 项方案。科技、青岚竹编、德海五金自各自的版本 9 起，失败存档回到本区域起点，已读简报随存档保留。生态自版本 14 起，弃牌回收在结算时由玩家选一张或跳过，抽牌堆检索覆盖整副牌堆。奖励包从生态版本 10、其余剧本版本 7 起启用。`ScenarioDefinition.FindRun` 保留 25 层版本的房间 ID、随机序列及 1500 点目标。改变稳定 ID、选项顺序、牌组、奖励抽取、地图随机或战斗规则时，先检查旧档回放并按需保留版本。 [试玩反馈配置](src/Game.Content/FollowupPlaytestFeedback.cs)
- 奖励界面优先加载卡牌定义的 `ArtworkAddress` 对应的 Sprite。无单牌图时使用 `Assets/BattleUI/Resources/CardArt/Default.png`。后续单牌素材由团队维护。`DescriptionAddress` 指向 TextAsset。
- 主菜单的「卡牌图鉴」按剧本展示当前路线的起始牌、奖励牌、事件牌和可生成的牌。可按牌名、ID、关键字和稀有度搜索。图鉴由 `CardCatalog.ForRun` 读取现有内容配置。
- 配乐位于 `Assets/BattleUI/Resources/Audio/Soundtrack`。主菜单的滑块在 Hard Style 和 Soft Style 之间切换，带 3 秒冷却并保存偏好。切歌会先淡出旧曲，再淡入新曲。每种风格都有主菜单、四个剧本和结局曲目，同一剧本在地图、房间和战斗中沿用播放进度。`Audio/CanonInD.mp3` 是备用曲目，曲作者为 Johann Pachelbel，使用 Kevin MacLeod 的 CC BY 4.0 录音。署名在 `Audio/MusicCredits.txt`，发布包中随 `音乐署名.txt` 提供。字体许可证和字体资源一起维护。

## 当前包与验证

- 测试关卡的「控制台」用 `help` 查命令，`scenario ecology` 换到生态，`cards` 查卡牌 ID，`deck <卡牌 ID>...` 配牌，`setup 1 10 8` 设置回合数、目标和抽牌数，`reset 52` 用指定种子重开。用 `hand` 查实例 ID，`play <实例 ID> <槽位>` 入队，`end` 结算。测试关卡不读写正式单局存档。
- 普通构建沿用全局场景列表，`BattleDemo` 默认禁用，CLI 源码也会被排除。如需给团队打测试包，在单独的 Build Profile 中开启 Development Build，在该 Profile 的场景列表启用 `BattleDemo`，在 Scripting Defines 加入 `GAME52_TEST_LEVEL`。发布用默认场景列表与普通构建。

- 测试、镜像、截图和构建产物位于工作区的 `52GameTest/52GameTest`，相对本仓库为 `../52GameTest/52GameTest`。12 月 7 日的《东陆星辰》普通版和插画版在测试目录的 `Release/`，历史 r10 解压版在 `WindowsPlayer/Demo-2026-11-29-r10/`。卡牌生成器和使用说明也在测试目录。 [验证目录与试玩包](../52GameTest/52GameTest/README.md)
- 下列命令的工作目录是内层 `52GameTest/52GameTest`。当前布局下，验证项目的源码引用少向上走一级，修正引用并使 .NET 10 可还原 `NETStandard.Library.Ref 2.1.0` 后再运行。 [本机验证环境](../52GameTest/52GameTest/README.md#战斗规则)
- 历史验证记录中，`PhasedMapVerification/results.txt` 汇总四剧本 2048 张地图的各期配额、边数、等分坐标、无交叉及存档回放。用实际生态牌组跑的 12 局中，9 局通过 Boss，5 局达到 1800 点，记录在 `PhasedMapVerification/real-routes.txt`。`LateBattleVerification` 固定生态版本 9，`BalanceVerification` 支持 `--r8` 和 `--r9`。

```powershell
dotnet run --project Tests/Game.Battle.Tests --configuration Release --artifacts-path ./artifacts/progression-tests --disable-build-servers
dotnet run --project PhasedMapVerification --configuration Release --artifacts-path ./artifacts/phased-map --disable-build-servers
dotnet run --project RewardPackageVerification --configuration Release --artifacts-path ./artifacts/reward-packages --disable-build-servers
dotnet run --project DeckRewardVerification --configuration Release --artifacts-path ./artifacts/deck-reward --disable-build-servers
dotnet run --project LateBattleVerification --configuration Release --artifacts-path ./artifacts/late-battle --disable-build-servers
dotnet run --project BalanceVerification --configuration Release --artifacts-path ./artifacts/balance-run --disable-build-servers -- --r9
```

- 上述测试目录的 `KeywordVerification/52Game/52Game_unityGUI` 是历史验证镜像，r10 构建日志位于 `UIReview/unity-phased-map-r10-build.log`。验证当前源码时，从正式工程创建独立镜像并保留本地包的相对路径。把 `Unity/PhasedMapUiSmoke.cs` 放进镜像的 `Assets/Editor`，用 `-batchmode -executeMethod PhasedMapUiSmoke.Run` 启动。镜像公司名设为 `52GameTest`，产品名使用独立名称并与环境变量 `PROGRESSION_UI_SMOKE_PRODUCT` 一致。
