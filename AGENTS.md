# 52Game 开发交接

更新于 2026-12-08。Windows Demo `2026-11-29-r10` 包含 30 层分期路线。《东陆星辰》另有 v13 剧情试玩包。

## 接手入口

- 正式仓库为 `C:/Users/Amazi/Desktop/52Game`。用 Unity **6000.6.10f1** 打开 `52Game_unityGUI`，从 `Assets/Scenes/RunDemo.unity` 进入主菜单。该场景也是 Windows 构建的首个场景。
- `Assets/Scenes/BattleDemo.unity` 是独立测试关卡。编辑器运行 `RunDemo` 后从主菜单进入，也可直接打开 `BattleDemo` 运行。`Assets/Scenes/RoomEvent.unity` 由地图以 Additive 模式加载，使用同一个 `RunSession`。
- Unity 的 `Packages/manifest.json` 通过 `file:../../src` 引用 `com.game52.battle`。新 Unity 资源要带同名 `.meta`，现有资源保留 GUID。移动验证工程时保留这个相对路径。
- 正式工作区有未提交改动和新增文件。接手时继续在这一工作区开发。旧的五槽之前方案只作历史参考，现行玩法与接口见 [卡牌模型](docs/card-model.md)。
- 科技、文化、经济的内容开发入口见 [项目概况与剧本开发工作流](docs/scenario-development-workflow.md)。

## 当前规则与代码入口

| 模块 | 当前行为 |
| --- | --- |
| 单局与地图 | 四个剧本的新局使用 `RunMap.Phased.cs` 的 30 层路线。1–10、11–20、21–30 分别是前、中、后期。第 1 层初始、第 16 层稀有奖励、第 30 层 Boss。普通层有 2–4 个等分节点，各期普通节点按约 50% 挑战、30% 抉择、20% 奖励分配。路线按列顺序连到下一层，每节点 1–2 条入边、1–3 条出边，起点和终点各免去相应一侧。每条路线每期有 3–6 个普通挑战。 |
| 累计收益与结局 | `RunSession.CompleteEncounter` 把每场挑战结算后的实际收益累计到 `OperationState.TotalBenefit`，普通败战已有收益也计入。30 层路线的全局目标为 1800。通过 Boss 时按总收益区分达标和阶段性结局，生命资源归零仍进入失败结局。 |
| 挑战难度 | 普通挑战按楼层轮流配置 1、2、3、4 回合，Boss 固定 6 回合。每结算一轮扣除等于该回合数的生命，普通败战追加扣 14。生态初始民意为 100，其他剧本为 130。现行生态前期采用开局曲线，中期每回合要求 32–50 点，后期 51–59 点，Boss 基准为 328。实际目标附加 ±3 波动。 |
| 卡牌与战斗 | `CardDefinition` 保存效果、关键字、稀有度和资源地址，`CardInstance` 保有独立编号。手牌上限 8。队列默认 5 槽、临时容量 1–8，单张牌按压入、打出、结算效果、出队顺序处理。开始下一回合重置为当场基础容量。 |
| 关键字 | 馈赠手动拖入空槽即结算并移出本局牌组。消耗在结算后移出本场。应急仅最后一回合可打出。固有在开局洗牌完成后按局外牌组顺序排到抽牌堆顶，场内重洗按普通牌处理。诅咒正常抽到，无法打出。单实例每回合只打出一次，进入手牌重置资格。 |
| 开局、抉择与奖励 | 新局每套起始牌由五张 4 点收益基础牌和一张正常牌组成。奖励包可直接选择，花 1 点 Insight 可预览。固定奖励在二级清单自动发放。可选领牌和删牌各自打开三级界面，普通方案在二级清单点击「获取」。二级「继续」放弃未完成项。独立奖励房、提前完成和 Boss 仍可提供加成。稀有奖励房可抽到删牌，按实例移除。 |
| 生态方案 | `EcologyPlans.cs` 扩充至 26 种方案，其中 23 种同时有收益和代价。部分方案从第 2 回合起增减基础抽牌。同名方案可叠加收益和代价。矿场扩建、矿山去留与河边酒店事件中的承诺随抉择兑现，暗示文案由对应选项的 `CommitmentHint` 提供。 |
| 分期内容 | `PhasedRouteContent.cs` 配置节点题材和时段。生态版本 15 有 47 个房间标题，`EcologyRouteExpansion.cs` 给每期新增 3 个抉择、1 个奖励。村口公示栏为全期事件，茶园水源议事会在中、后期出现。地图选定的节点自带简报、抉择效果和奖励行动。前、中期可抽到「夜班里的烟尘」，进房取得「夜间抑尘」。`EcologyScenarioContent.cs` 保留青溪镇旧版固定路线。 |
| 表现与音频 | `StoryPlayback` 播放节点剧情，保留关键提示的颜色。抉择和奖励自动淡入选项，战斗须点击进入。设置中的剧情速度为 0 时立即显示全文。`BattleResult.SettlementSteps` 驱动金框、逐效果反馈和真实出入队。各剧本的战斗插画按路线前、中、后期选择。`GameAudio` 共用循环 BGM 音源，拿牌和落槽有不同的纸声。 |

## 存档、内容与资源

- Windows 存档为 `%USERPROFILE%/AppData/LocalLow/DefaultCompany/52Game_unityGUI/52GameRun.save`。主菜单有「继续游戏」和需确认的「放弃存档」。失败归零时立即删档，观看失败结局后回主菜单。
- `RunSave.cs` 记录剧本 ID、内容版本、种子与动作日志。新奖励包在战斗结算后、查看包内容、选包、完成一个可选奖励和离房时写检查点。读档重建同一候选组和已完成项。战斗入房存档会重开该场挑战，累计收益、方案等级、逐轮扣血和固定事件牌由回放重建。
- 现行生态内容版本为 15，科技「东陆星辰」为 13，文化和经济为 8。科技版本 13 重写了 47 个房间的简报、抉择、领奖和结局，沿用 35 张牌和 26 项方案。普通挑战每回合基准在前、中、后期分别为 21–26、25–31、31–43 点，Boss 基准为 300。科技版本 9–12 存档按各版本的文案、牌池、路线、挑战门槛和奖励顺序回放。科技自版本 9 起，失败存档回到本区域起点，已读简报随存档保留。生态自版本 14 起，弃牌回收在结算时由玩家选一张或跳过，抽牌堆检索覆盖整副牌堆。生态版本 11–14 的 30 层存档沿用各自的房间、方案、奖励和卡牌规则。奖励包从生态版本 10、其余剧本版本 7 起启用。`ScenarioDefinition.FindRun` 保留 25 层版本的房间 ID、随机序列及 1500 点目标。改变稳定 ID、选项顺序、牌组、奖励抽取、地图随机或战斗规则时，先检查旧档回放并按需保留版本。
- 奖励界面优先加载卡牌定义的 `ArtworkAddress` 对应的 Sprite。无单牌图时使用 `Assets/BattleUI/Resources/CardArt/Default.png`。后续单牌素材由团队维护。`DescriptionAddress` 指向 TextAsset。
- 主菜单的「卡牌图鉴」按剧本展示当前路线的起始牌、奖励牌、事件牌和可生成的牌。可按牌名、ID、关键字和稀有度搜索。图鉴由 `CardCatalog.ForRun` 读取现有内容配置。
- 配乐位于 `Assets/BattleUI/Resources/Audio/Soundtrack`。主菜单的滑块在 Hard Style 和 Soft Style 之间切换，带 3 秒冷却并保存偏好。切歌会先淡出旧曲，再淡入新曲。每种风格都有主菜单、四个剧本和结局曲目，同一剧本在地图、房间和战斗中沿用播放进度。`Audio/CanonInD.mp3` 是备用曲目，曲作者为 Johann Pachelbel，使用 Kevin MacLeod 的 CC BY 4.0 录音。署名在 `Audio/MusicCredits.txt`，发布包中随 `音乐署名.txt` 提供。字体许可证和字体资源一起维护。

## 当前包与验证

- 测试关卡的「控制台」用 `help` 查命令，`scenario ecology` 换到生态，`cards` 查卡牌 ID，`deck <卡牌 ID>...` 配牌，`setup 1 10 8` 设置回合数、目标和抽牌数，`reset 52` 用指定种子重开。用 `hand` 查实例 ID，`play <实例 ID> <槽位>` 入队，`end` 结算。测试关卡不读写正式单局存档。
- 普通构建沿用全局场景列表，`BattleDemo` 默认禁用，CLI 源码也会被排除。如需给团队打测试包，在单独的 Build Profile 中开启 Development Build，在该 Profile 的场景列表启用 `BattleDemo`，在 Scripting Defines 加入 `GAME52_TEST_LEVEL`。发布用默认场景列表与普通构建。

- 测试、镜像、截图和产物统一放在同级 `C:/Users/Amazi/Desktop/52GameTest`。当前发布包为 `Release/52Game-Demo-Windows-2026-11-29-r10.zip`，旁边有同名解压目录。卡牌生成器为 `CardCodeBuilder/app-combos/CardCodeBuilder.exe`，支持稀有度、固有、延后多回合、移牌成功及压队成功条件。用法见同级测试目录中的 `CardCodeBuilder/卡牌代码生成器使用说明.docx`。
- 在 `52GameTest` 使用 .NET 10 运行规则与回放验证。30 项规则测试通过。`PhasedMapVerification/results.txt` 记录四剧本 2048 张地图的路线分析、各期配额、边数、等分坐标、无交叉及存档回放。另用实际生态牌组跑了 12 局，其中 9 局通过 Boss，5 局达到 1800 点，记录在 `PhasedMapVerification/real-routes.txt`。`LateBattleVerification` 固定生态版本 9，`BalanceVerification` 支持 `--r8` 和 `--r9`。

```powershell
dotnet run --project Tests/Game.Battle.Tests --configuration Release --artifacts-path ./artifacts/progression-tests --disable-build-servers
dotnet run --project PhasedMapVerification --configuration Release --artifacts-path ./artifacts/phased-map --disable-build-servers
dotnet run --project RewardPackageVerification --configuration Release --artifacts-path ./artifacts/reward-packages --disable-build-servers
dotnet run --project DeckRewardVerification --configuration Release --artifacts-path ./artifacts/deck-reward --disable-build-servers
dotnet run --project LateBattleVerification --configuration Release --artifacts-path ./artifacts/late-battle --disable-build-servers
dotnet run --project BalanceVerification --configuration Release --artifacts-path ./artifacts/balance-run --disable-build-servers -- --r9
```

- Unity 镜像为 `KeywordVerification/52Game/52Game_unityGUI`。r10 构建日志为 `UIReview/unity-phased-map-r10-build.log`。本次按要求仅构建与打包，跳过 Unity 界面和启动检查。后续界面验证入口为 `Unity/PhasedMapUiSmoke.cs`，放到镜像的 `Assets/Editor` 后可用 `-batchmode -executeMethod PhasedMapUiSmoke.Run` 启动。测试需要将公司名设为 `52GameTest`，产品名应与独立的 `PROGRESSION_UI_SMOKE_PRODUCT` 一致。
- 科技 v13 试玩包为 `Release/站在十字路口的人-东陆星辰-v13-Windows-2026-12-08.zip`。剧情和旧档验证入口为 `TechnologyNarrativeVerification`，Unity 检查和构建日志为 `UIReview/unity-technology-v13-assets.log` 与 `UIReview/unity-technology-v13-windows.log`。
