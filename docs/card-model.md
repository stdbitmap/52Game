# 卡牌类与结算关系

卡牌由定义和实例组成。`CardDefinition` 描述一类牌的名称与效果，`CardInstance` 表示一场挑战中的一张牌。`BattleSession` 管理实例的位置。普通牌在结束回合时按队列结算，馈赠牌在拖入空槽时立即结算。

## 类关系

```mermaid
classDiagram
    class IBattleSession {
        <<interface>>
    }
    class CardEffectKind {
        <<enumeration>>
    }
    class CardKeyword {
        <<enumeration>>
    }
    BattleDemoContent ..> ChallengeDefinition : 创建挑战配置
    ChallengeDefinition --> ScenarioTerms : 剧本术语
    ChallengeDefinition --> "1..*" CardDefinition : 起始牌组
    PlayerDeck --> "0..*" CardInstance : 局外持有实例
    CardInstance --> "1" CardDefinition : 引用定义
    CardDefinition --> CardKeyword : 使用规则
    CardDefinition --> "0..*" CardEffect : 有序效果
    CardEffect --> CardEffectKind : 效果类型
    CardEffect --> CardEffectCondition : 触发条件
    BattleSession ..|> IBattleSession
    BattleSession --> ChallengeDefinition : 读取开局配置
    BattleSession --> PlayerDeck : 读取开局牌组与移除馈赠
    BattleSession --> "0..*" CardInstance : 管理牌堆和队列
    BattleSession ..> CardEffectResolver : 委托单牌结算
    BattleSession --> BattleSnapshot : 发布快照
    BattleSnapshot --> "0..*" CardInstance : 手牌和队列
    BattleSnapshot --> "0..*" CardResolution : 本轮即时及最近一轮结算
    BattleSnapshot --> "0..*" PileCardSummary : 牌堆张数汇总
    PileCardSummary --> "1" CardDefinition : 卡牌定义
    CardResolution --> CardInstance : 已结算的牌
    CardResolution --> "0..*" CardEffectResolution : 有序明细
    CardEffectResolution --> CardEffect : 对应效果
```

| 类型 | 职责 |
| --- | --- |
| `CardDefinition` | 保存稳定的内容 ID、显示名、稀有度、关键字、只读效果列表，以及卡图和描述的资源地址。起始牌组可以多次引用同一个定义。 |
| `PlayerDeck` | 保存一份可以跨挑战复用的局外牌组，为每一张牌分配实例 ID，按实际实例移除已使用的馈赠。 |
| `CardInstance` | 保存卡牌实例 ID 与对应定义。同名卡共用同一个内容 ID，拖拽与移除时通过各自的 `InstanceId` 区分。 |
| `CardEffect`、`CardEffectKind` 与 `CardEffectCondition` | 保存效果的类型、数值、段数和触发条件。效果保存在定义中，由 `CardEffectResolver` 按列表顺序判断和执行。 |
| `ChallengeDefinition` 与 `ScenarioTerms` | 配置起始牌组、回合上限、目标收益和基础抽牌数，并提供当前剧本的显示术语。四个演示剧本共用牌组，收益名称和设施类叫法取自 `ScenarioTerms`。 |
| `BattleSession` 与 `IBattleSession` | 会话拥有手牌、抽牌堆、弃牌堆和队列，负责移动卡牌、抽牌和结算。调用方通过接口读取快照和提交命令。 |
| `BattleSnapshot` | 提供手牌、当前容量的队列、收益、版本、本轮即时结算和最近的回合结算记录。界面可以保留旧快照来对比变化。 |
| `BattleResult.SettlementSteps` | 按命令执行顺序保存结算开始、各效果、出队和新回合的界面时点。每一步带有实际队列、手牌和牌堆张数，供界面回放嵌套结算和槽位重用。 |
| `CardResolution` 与 `CardEffectResolution` | 前者记录来源牌、槽位、总收益和总抽牌，后者记录单条效果的收益段数和实际抽牌、移牌、造牌、压入或延期次数。 |

## 卡牌稀有度

卡牌默认是 `CardRarity.Common`。稀有牌在构造时传入 `rarity: CardRarity.Rare`。正式剧本配置根据这个值将牌库分入普通和稀有奖励池。

[共享卡池](../src/Game.Content/SharedCardPool.cs) 在青溪十年 v20、东陆星辰 v18、青岚竹编 v14、德海五金 v15 启用。每个剧本的奖励池有 30 张普通牌、12 张稀有牌。另计 1 张基础牌和 1–2 张事件诅咒，图鉴共 44–45 张。新版本替换卡牌时，同步更新剧情发牌、优先候选及主题奖励组，旧档使用各自版本回放。

普通挑战与普通奖励房的每张候选独立以 4% 概率变为稀有牌。三张候选中至少有一张稀有牌的概率为 `1 - 0.96³ = 11.5264%`。同批次从稀有池不放回取牌，最多 4 包 × 3 张。预览、选包和读档不重新判定。

## 卡牌关键字

`CardDefinition.Keywords` 可以组合多个 `CardKeyword`。关键字决定牌的使用时机和结算后的去向，`CardEffect` 描述实际执行的收益与抽牌。例如 `CardKeyword.Gift | CardKeyword.Emergency` 表示仅在最后一回合可以使用这张馈赠牌。

| 关键字 | 生效时机 | 牌的去向 |
| --- | --- | --- |
| 馈赠 `Gift` | 将手牌拖入空槽时立即结算。结算后该槽可以继续放牌。 | 从本场挑战和局外 `PlayerDeck` 移除本次使用的实例。其他同名卡保留。 |
| 消耗 `Exhaust` | 通常在结束回合时按槽序结算。结算前可以移回手牌。 | 结算后从本场挑战移除。下次用同一份 `PlayerDeck` 开始挑战时，这张牌会重新加入本场牌堆。 |
| 应急 `Emergency` | 最后一回合才接受入槽。提前拖入会保留原手牌、队列和收益。 | 单独使用此关键字时，结算后按普通牌进入弃牌堆。 |
| 固有 `Innate` | 每场挑战开局洗牌后、基础抽牌前。 | 按局外牌组顺序来到抽牌堆顶。场内重洗按普通牌处理。 |
| 诅咒 `Curse` | 正常参与洗牌和抽牌，占用手牌位置。打出时始终拒绝。 | 随其他未出手牌进入弃牌堆。自动压入队列后轮到它时直接弃掉。可通过局外删牌奖励移除。 |

「临时援助」演示馈赠并获得 12 点收益，「集中投入」演示消耗并获得 15 点收益，「最后冲刺」演示应急并获得 24 点收益。

## 卡牌效果

| `CardEffectKind` | `Amount` 的含义 | 结算方式 |
| --- | --- | --- |
| `GainBenefit` | 每段收益 | 按 `RepeatCount` 结算，默认一段。多段仍只占一槽。 |
| `GainBenefitPerEarlierCard` | 每张前序牌的收益 | 乘以本回合此前已经打出的牌数，包含馈赠。 |
| `GainBenefitPerLaterCard` | 每张后续牌的收益 | 乘以本卡开始结算时，当前槽位右侧仍在队列中的牌数。 |
| `Draw` | 请求抽牌的张数 | 按手牌空位抽取。两堆都空或手牌满 8 张时停止，只记录实际抽到的张数。 |
| `GainBenefitPerDrawnCard` | 每张实际抽到的牌对应的收益 | 乘以本回合结算到此为止的实际效果抽牌数，包括开局延期操作、馈赠以及同一卡上先执行的 `Draw`。 |

例如把「调查」「执行」「整理」「协作」放进槽 `0`、`2`、`3`、`4`。若「整理」成功抽到一张，依次获得 `8 + 3`、`5 + 5`、`5 + 2`、`4 × 3`，总计 **40 点收益**。槽 `1` 为空，直接跳过。

### 牌堆、延期与队列操作

| 配置接口 | 行为 |
| --- | --- |
| `CardEffect.MoveCards(source, destination, count, ...)` | 按来源顺序搜寻最多 `count` 张。来源 `DrawPile` 扫描整副抽牌堆，有多张匹配时先取靠近堆顶的牌。可用 `matchingCard` 按稳定 ID 匹配，也可用 `requiredKeywords` 要求目标带有指定的全部关键字。目标可为手牌、抽牌堆顶或底、弃牌堆，或 `Removed`（移出本场挑战）。多张牌移到抽牌堆时，按选取顺序被抽到。 |
| `CardEffect.ChooseDiscardCard(destination, condition)` | 有弃牌且目标有空间时，暂停结算，玩家可选择一张弃牌移到手牌、抽牌堆顶或底，也可以跳过。 |
| `CardEffect.CreateCards(card, destination, count)` | 生成指定卡牌的临时实例，放到手牌、抽牌堆顶或底，或弃牌堆。临时牌使用本场独立编号，本场结束时随战斗状态清除。 |
| `CardEffect.NextTurn(operation, condition)` | 本回合判断外层条件并排程，下回合基础抽牌完成后按排程顺序执行操作。最后一回合的排程计数为零。内层条件在执行时判断。开局操作没有结算队列位置，首张、末张及满队列条件均不成立。 |
| `CardEffect.PushToQueue(source, ...)` | 使用与 `MoveCards` 相同的顺序和筛选规则，从来源取一张实例压入最左空槽。队列满时保留原牌位置。压入只改变卡牌位置，打出资格在轮到该槽时检查。 |
| `CardEffect.ChangeQueueCapacity(delta, condition)` | 立即增减本回合的槽位容量，范围为 1–8。缩容时优先保留正在结算的牌，待结算牌按原顺序向左填满可用槽，超出容量的牌回到手牌。下回合恢复到 5 槽，再处理延期操作。 |
| `CardEffect.ResolveQueuedCard(condition)` | 立即处理最左一张待结算的牌，并沿用打出、结算和出队规则。正在结算的槽位不参与选择。回合继续，常规抽牌和回合结束判定留给 `EndTurn`。此效果只能配置在馈赠牌上。 |

结算顺序为压入、尝试打出、执行效果、出队。成功打出时，该实例在效果开始前标记为已打出，全部效果完成后才腾出槽位。打出失败的牌直接进入弃牌堆，不触发效果或馈赠、消耗的移除规则。抽牌、移入手牌与退回手牌都会重置实例的打出资格。

结束回合命令会连续处理队列，期间玩家无法手动出牌。遇到需要选择弃牌的效果时，界面从 `PendingCardChoice` 读取候选实例，提交 `ChooseBattleCard(instanceId)` 后继续结算，实例 ID 为 0 时跳过。单局记录已接受的选择，随房间检查点一并保存。设计师配置回手后再压入的效果时，负责为自动连锁提供停止条件。

`CardsMoved`、`CardsCreated`、`CardsPushed` 和 `OperationsScheduled` 分别记录实际移牌、造牌、压入和排程数量。`QueueCapacityDelta` 和 `CardsDequeued` 分别记录实际容量变化和即时出队数量。`Draw` 负责空抽牌堆时的重洗。结算中的牌和其他待结算牌仍在队列里。

手牌上限为 8 张。抽牌到达上限时，剩余牌留在牌堆，空抽牌堆也等到有空位要抽时再重洗。移牌和造牌进手只执行放得下的数量。手牌满时，手动撤回的牌留在槽内，缩容掉出的牌进入弃牌堆。

下面的配置把收益、造牌、压入与延期写成独立效果，设计师可以给每条效果指定条件。

```csharp
var draft = new CardDefinition("work_draft", "准备稿", new[]
{
    new CardEffect(CardEffectKind.GainBenefit, 5)
}, CardKeyword.Exhaust);

var effects = new[]
{
    new CardEffect(CardEffectKind.GainBenefit, 4),
    CardEffect.CreateCards(draft, CardEffectZone.Hand),
    CardEffect.PushToQueue(CardEffectZone.Hand, matchingCard: draft),
    CardEffect.NextTurn(new CardEffect(CardEffectKind.Draw, 2), CardEffectCondition.FullQueue)
};
```

这张馈赠牌将本回合容量加一，再立即结算队列中的一张牌。

```csharp
var expedite = new CardDefinition("expedite", "现场调度", new[]
{
    CardEffect.ChangeQueueCapacity(1),
    CardEffect.ResolveQueuedCard()
}, CardKeyword.Gift);
```

例如，`NextTurn(ChangeQueueCapacity(1))` 和 `NextTurn(NextTurn(ChangeQueueCapacity(1)))` 可分别为下一回合和下下回合重新安排扩容。

### 触发条件

每条效果都能配置自己的 `CardEffectCondition`，默认是 `Always`。`BattleSession` 管理卡牌位置，`CardEffectResolver` 在轮到一张牌时逐条判断条件，执行收益或抽牌，并记录实际结果。

| 条件 | 含义 |
| --- | --- |
| `Always` | 执行效果。已有的两参数或固定收益段数构造方式使用此条件。 |
| `FirstCard` | 本卡是本轮第一个实际打出的卡牌。左侧空槽不影响判断。 |
| `LastCard` | 队列结算时，本卡右侧没有待结算的牌。馈赠即时触发时，队列中没有其他待结算的牌。 |
| `FullQueue` | 回合结束的队列结算以开始结算时的容量和占用为准。即时结算使用开始处理该牌时的容量和占用。 |
| `PreviousEffectDrewCards` | 同一张牌上紧邻的上一条效果实际抽到至少一张牌。 |
| `PreviousEffectMovedCards` | 同一张牌上紧邻的上一条效果实际移走至少一张牌。 |
| `PreviousEffectPushedCard` | 同一张牌上紧邻的上一条效果实际压入了牌。 |

下面的效果组合先尝试抽一张，抽到以后才获得 3 点收益。

```csharp
var effects = new[]
{
    new CardEffect(CardEffectKind.Draw, 1),
    new CardEffect(CardEffectKind.GainBenefit, 3, CardEffectCondition.PreviousEffectDrewCards)
};
```

`EffectResolutions` 保留每条效果的顺序。条件未满足时该条的 `Applied` 为 `false`，收益与操作数量为零。触发的操作会保留 `Applied = true`，例如队列满时实际压入数量为零。

## 剧本定义与开局加载

`ScenarioCatalog.All` 是科技、生态、文化、经济的统一目录。每个 `ScenarioDefinition` 使用一份 `ScenarioTerms`，并提供完整单局的 `RunDefinition` 和独立调试战斗的 `ChallengeDefinition`。主菜单的「新游戏」进入剧本选择页，「继续游戏」按存档的剧本 ID 和内容版本查同一目录。

- `ScenarioTerms.Text` 配置开局简介、路线、普通挑战、Boss 和结果页标题。`BenefitName`、`BonusName` 和 `HealthName` 分别用于收益、加成和局内 HP 的称呼。
- `RunDefinition` 配置初始套牌、卡牌和设施奖励池、初始资金与 Insight、失败成本、抽牌数、挑战目标和全局收益目标。`StarterSet.OpeningChoice` 把生态起始牌组和开局走访方案绑定。
- 现行各剧本的初始牌组为五张同定义的 4 点收益基础牌加一张正常牌。每张基础牌仍是独立实例。生态两套牌分别带「溪流水样」和「工厂巡检」。弱起始牌对应的前期挑战目标修正逐层减小。
- `StoryDefinition` 配置事件标题、叙述和有序选项。`StoryChoice` 指定文字、生命资源变化、Insight 增量、固定卡牌和本局加成。需要从普通牌池抽一张用于某个选项时，填写 `randomCardChoiceIndex`。生态剧本的实际抉择效果集中在 `EcologyEventEffects.cs`。
- `RunLevelDefinition` 配置节点的玩法类型、主题、时间、关卡名和奖励文案。`RunRouteDefinition` 为每个模板声明可用时段，可组合前期、中期和后期。地图生成时为每个节点确定内容，入房后使用 `MapRoom.Content`。青溪镇以生态点为收益，民意沿用局内 HP 规则。

改写演示文案时可以保留现有剧本 ID、事件顺序与选项顺序。更改规则数值、事件选项效果或随机池时，需要检查已有动作日志的回放结果。

现行路线共 30 层，每 10 层一时期。第 1 层初始，第 16 层稀有奖励，第 30 层 Boss。每期普通节点约一半为挑战，三成为抉择，两成为奖励。每三个普通层各有一个挑战层、一个非挑战层和一个混合层，因此任一路线每期会经过 3 至 6 个普通挑战。普通层有 2 至 4 个等分节点。相邻两层按从左到右的顺序连线，确保每个节点之间的连线有序，分岔与汇合共享节点。内容版本与种子共同决定地图、节点内容和奖励回放。

局内 HP 归零时立即删除本局磁盘存档并显示失败结局。若失败来自房间选项，结局同时保留该选项的实际结果。确认结局后返回主菜单。

新局每场挑战结束时将实际收益计入本局累计，普通失败已取得的点数也计入。地图顶部显示累计与 1800 点目标，通关后按累计值区分结局。普通挑战按楼层轮流配置 1 至 4 回合，Boss 固定 6 回合。一般关卡随楼层和回合数折算目标。两类挑战都附加由种子和房间确定的 ±3 波动。

`RunRouteDefinition` 可配置按楼层和回合数计算的普通挑战目标，`RunLevelDefinition.BenefitTarget` 指定单个节点的目标。现行生态用分期曲线推进普通挑战，第 30 层 Boss 基准为 328 点。历史 25 层配置和 1500 点目标随存档内容版本一起恢复。

每结算一轮扣掉相当于回合数的生命。馈赠后提前结束本场时，若该轮已使用馈赠或仍有待结算的牌，同样扣除该轮生命。单次扣减使生命归零时挑战立即失败。普通败战另扣 14 点，受相应加成影响。

新局的开局、剧情抉择、独立奖励房和战斗胜利共用奖励包。一级可直接选择剧情行动，消耗 1 点 Insight 可查看该包的具体内容。二级逐项显示结算结果，固定奖励在选包时发放。标有「选择」的条目打开三级卡牌选择界面，完成后原按钮变灰并显示勾号。三级的「跳过」返回本包清单，二级的「继续」结束奖励并放弃未选条目。`StoryDefinition.WithFixedCard` 入房时自动发放，直接展示清单。

现行生态方案在二级清单显示收益、代价与「获取」按钮。领取通过 `ResolveRewardItem` 记入存档。剧情中带有 `StoryChoice.CommitmentHint` 的选项，将对应方案作为选包时自动生效的安排。

`RunLevelDefinition.RewardActionNames` 配置包的剧情名称，`PreferredRewardCards` 提高本关主题牌进入候选组的优先级。提前完成、独立奖励房和 Boss 仍能抽到加成，稀有奖励房的额外选项可能是删牌。额外选项与卡牌选择可同包领取。删牌根据实例编号移除当前牌组中的一张牌。未配置卡图时，候选牌使用 `CardArt/Default`。

新奖励流程在战斗领奖入口、查看包内容、选包、完成可选条目和离房时保存检查点。回放重建同一候选组、自动发放结果和每项单独的完成状态。正式发布的旧内容版本沿用各自的奖励选项和存档动作。

`FacilityDefinition` 保存本局加成的稳定 ID、名称、触发效果、数值和可选代价。领奖或事件获得后可以从地图牌组旁的按钮查看。生态增益称为「方案」，重复取得时提升一级，同时叠加收益和代价。地图按稳定 ID 合并展示等级与累计效果。收益可配置开局收益、额外抽牌、基础槽位、回合开始收益、胜利恢复或普通败战减损。代价可配置少抽牌、减少基础槽位或增加首轮扣除的生命。开局抽牌范围为 1–8 张，基础槽位在每回合重新应用且保持 1–8 槽，胜利恢复至多补到开局生命值。

## 战斗简报与音频接线

从地图进入战斗时，先显示黑屏关卡简报，再由玩家确认进入。战斗标题使用关卡名。独立战斗的剧本可在 `BattleScreen` 的 `Standalone Scenario Id` 字段中配置。

`RunDemo` 和 `BattleDemo` 的界面对象上已挂载 `GameAudio`。可在 Inspector 中分配菜单、地图、房间、战斗的 BGM，以及简报转场、入槽和结束回合的短音效。主菜单的设置页保存 BGM 音量、音效音量和全屏偏好。

## 从开局到结算

1. `BattleDemoContent.CreateChallenge(scenario)` 生成开局配置。用 `StartingDeck` 创建 `PlayerDeck`，同一份局外牌组可传入不同的 `BattleSession`。每场挑战用当前牌组洗牌并抽出首轮手牌。
2. 规划阶段，`PlaceCard(instanceId, slotIndex)` 将手牌放进空槽，也可把已入队的牌移到另一个空槽。`ReturnCard(instanceId)` 把牌移回手牌。有效槽位从 `0` 到 `Queue.Count - 1`，`null` 表示空槽。普通牌入槽只更改位置，馈赠入槽后立即结算。
3. `EndTurn` 先把未入队的手牌移进弃牌堆，再取当前最左侧有牌的槽进行结算。每张牌完成全部效果后才腾出槽位。结算中压入的新牌参加这轮槽序结算，普通牌结算后进入弃牌堆，消耗牌结算后移出本场挑战。
4. 队列清空后，若仍有回合，恢复默认容量并保留结算中得到的手牌，再补抽下一回合的基础手牌并执行到期的延期操作。最后一轮结算完，累计收益达到目标即获胜。已达标且队列为空时，可以通过 `FinishChallenge` 提前完成。馈赠使本回合达标后，该命令也可结算剩余队列并立即获胜。

## 界面接入

界面从 `IBattleSession.Snapshot` 读取手牌和队列。拖拽开始时记下卡牌实例 ID 和快照 `Revision`，松手时把它们交给 `Execute`。每条成功命令返回新快照。若提交时版本已经过期，命令会被拒绝，界面可用返回的快照重新同步。接入 Unity 时，在主线程依次提交同一场挑战的操作。

馈赠拖入后，界面可读 `ImmediateResolutions` 展示本轮即时结算。执行 `EndTurn` 后，`LastResolutions` 先记录本轮已实际触发的馈赠，再记录实际槽序的结算。用 `LastResolvedTurn` 区分结算所属回合。`StartOfTurnResolutions` 记录当前回合开局执行的延期操作，槽号来自最初触发它的卡牌。需要逐段展示收益时，读取 `EffectResolutions` 中的 `BenefitPerGrant` 和 `BenefitGrantCount`。

Unity 演示界面为每个剧本保留一份内存中的 `PlayerDeck`。切换剧本、重开挑战后，界面复用对应的牌组。重载场景会创建新的演示牌组。

快照通过 `DrawPileContents` 和 `DiscardPileContents` 提供牌堆汇总，每条 `PileCardSummary` 只包含卡牌定义和当前张数。点击抽牌堆或弃牌堆按钮时，弹窗用独立随机数源打乱汇总的展示副本，查阅过程不读取实际抽牌顺序，也不改动牌堆或战斗随机状态。

### 配置卡牌资源

界面通过 `card.Definition.ArtworkAddress` 和 `card.Definition.DescriptionAddress` 获取资源键。两者都是相对 Unity `Resources` 目录的地址，使用正斜杠，省略扩展名。未配置时，地址属性返回空字符串。

| 字段 | 资源类型 | 显示方式 |
| --- | --- | --- |
| `ArtworkAddress` | `Resources.Load<Sprite>` | 将图片按 Sprite 类型导入。没有可加载的图片时隐藏卡图区域。 |
| `DescriptionAddress` | `Resources.Load<TextAsset>` | 使用 UTF-8 文本资源，在悬停时提供补充说明。资源未配置或加载失败时跳过这条补充说明，卡面始终显示根据效果生成的文字。 |

演示牌「整理」的描述资源位于 `Assets/BattleUI/Resources/CardDescriptions/organize.txt`，配置为 `descriptionAddress: "CardDescriptions/organize"`。Unity 会缓存加载的卡图与说明，牌的实际结算仍由 `Effects` 决定。

## 源码入口

- 卡牌模板、实例与关键字见 [CardDefinition.cs](../src/Game.Contracts/CardDefinition.cs)。局外牌组见 [PlayerDeck.cs](../src/Game.Core/PlayerDeck.cs)。
- 效果配置和触发条件见 [CardEffect.cs](../src/Game.Contracts/CardEffect.cs)，执行逻辑见 [CardEffectResolver.cs](../src/Game.Core/CardEffectResolver.cs)。
- 会话接口与拖拽命令见 [BattleCommands.cs](../src/Game.Contracts/BattleCommands.cs)。
- 快照与两级结算记录见 [BattleSnapshot.cs](../src/Game.Contracts/BattleSnapshot.cs)。
- 起始牌组与示例效果见 [BattleDemoContent.cs](../src/Game.Content/BattleDemoContent.cs)。
- 四剧本的文本和配置入口见 [ScenarioDefinition.cs](../src/Game.Content/ScenarioDefinition.cs)。
- 分期事件池见 [PhasedRouteContent.cs](../src/Game.Content/PhasedRouteContent.cs)，青溪镇的历史关卡见 [EcologyScenarioContent.cs](../src/Game.Content/EcologyScenarioContent.cs)。
- 抽牌、移牌与结算逻辑见 [BattleSession.cs](../src/Game.Core/BattleSession.cs)。
