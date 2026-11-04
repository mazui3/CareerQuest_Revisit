# Step 4–7：关卡迁移、UIKit、动效与存档

## 当前状态

### CanvasGroup 故障修复与验证

从 Opening 进入 Level1 时，PanelMotion 曾因用 `GetComponent<CanvasGroup>() ?? AddComponent<CanvasGroup>()` 判断组件而报 MissingComponentException。Unity 的对象存在特殊空值语义，已改为 TryGetComponent，并给组件被销毁及对象清理增加保护；玩家组件和 UIRoot 输入模块中相同的写法也已修正，无需手动修改 prefab 添加组件。

修复后已在 Unity 实际验证 Opening → Level1 和对白推进，未再出现该异常；5 项原生 Unity 组件检查通过。可通过 `Tools > Career Quest > Verify Panel Motion` 在非 Play Mode 下重新运行；检查只在预览场景创建测试对象，不保存或修改关卡。结果位于 `Temp/CareerQuestVerification/PanelMotion-result.txt`。

兼容层清理已完成：旧 UIManager、Timer、DataTracker、DictionaryDialogs、SceneChange 脚本及 meta 已删除。你已移除了关卡中的旧对象；剩余的测试场景旧组件、空的 SceneChange 对象和失效事件已同步移除，避免留下 Missing Script。

桌面端使用你制作的 `Assets/UI/UIDialoguePanel.prefab` 和 `UIGameHUD.prefab`。清理保留了这些 UI prefab、Designer、第三方库和渲染设置；只处理旧组件、旧调试回调及其引用。手机控制暂缓。

脚本编译、102 项逻辑回归、15 组对白配置、关卡路由、Action 配置、Player prefab 的三个脚本组件/输入/外观绑定及关卡引用迁移检查通过。新增回归覆盖统一新游戏入口、非默认起始时间、直接进入/重载第一关、加载失败重试，以及跨关数据和长期存档保留。你已反馈上一轮测试正常；本轮新游戏入口改动仍需在 Unity 中验证菜单开局与直接运行 Level1 两条路径。存档复检还覆盖了 Windows 短暂文件占用，原子替换会有限重试，失败仍保留原文件并报告。

## UIKit 接入

图片、动画、音频及 Action 配置已归类到 Art / Audio / Data；GameContent 的 Resources 加载入口保持原位。完整目录与加载约定见 [资源目录说明](Asset-Structure.md)。

打开 `Assets/Resources/CareerQuest/GameContent.asset`：

- `Use UIKit` 保持开启，由常驻 GameplayUIService 打开新面板，不依赖关卡中的旧 UIManager。
- `Starting Seconds` 配置本局起始倒计时，取代旧 Timer 组件上的起始时间配置。
- `Dialogue Panel Prefab` 与 `Hud Panel Prefab` 已引用你现有的 prefab。它们继续放在 `Assets/UI`，无需移动，也不要求重建 AssetBundle。
- 自定义 UIKit loader 从该配置加载面板；其他面板仍可以使用原来的 loader。
- 使用现有 `QFramework.Example` 主脚本及 Designer 绑定。主脚本已经接上业务逻辑，Designer 文件保持原样。
- 删除了之前没有资产引用的 `CareerQuest.UI` 同名占位面板脚本，避免两套类型混淆。

UIRoot 首次使用后常驻，后续关卡中的重复 UIRoot 实例仅在运行时禁用并销毁。UIRoot 的输入模块在运行时切换到 InputSystemUIInputModule，保留一个启用的 EventSystem；这些处理不改写 prefab。关卡不再需要旧 UIManager、UI Canvas、DataTracker、Mobile Controls 对象；QFramework 自身的 UIRoot / Canvas / UIManager 仍需保留。

GameplayUIService 管理场景上下文、交互提示和面板生命周期，由常驻 SceneLoadRunner 注册；各关卡管理器在 Start 绑定当前玩家。SceneLoadRunner 是唯一的计时逐帧更新入口，并将场景加载完成通知转给 LevelFlowSystem，由它统一初始化或暂停计时。已移除旧 UI 回退及移动端显示状态；GameContent 中的两个面板引用必须有效。

### 兼容层清理范围

- DataTracker 无任何剩余代码或资产引用后删除；Model 仍负责本局状态，长期 JSON 存档格式保持不变。
- SampleScene 和 SampleScene-Amy 的旧 UIManager / Timer / DictionaryDialogs 组件及空宿主对象已移除；测试场景没有改造成正式游戏关卡。
- Opening 与 MiniLevels 中没有实际调用的 SceneChange 空入口对象已移除。Level1 出口中目标为空的 SceneChange.NextScene 回调已删除，保留有效 EndLevel 回调。
- Player prefab 移除旧对白调试、计时播放/暂停/重置的四个失效回调；保留 InputAction 事件槽位和 ID 顺序。现在六个正式输入事件全部指向 PlayerController，关卡中原先对第 6 项对白推进事件的覆盖已移除。
- 删除仅供 DataTracker 转发的 UpdateProgressCommand、ResetStatisticsCommand，以及不再需要的移动端按钮状态。关卡衔接使用实际已完成的关卡记录判断，不再保留 LastSceneIndex 兼容字段。
- 新游戏初始化入口和技能生命周期均已统一，见下方的新游戏流程与 Action 说明。

## 新游戏初始化：单一入口

菜单按钮仍调用 `GameManager.StartGame()`，现在转发 `NewGameCommand`，由 `LevelFlowSystem.StartNewGame()` 请求加载配置中的 Home 关卡。请求阶段不清空本局数据；加载期间重复点击会被忽略，加载失败也不会先丢掉进度。

真正的开局初始化只在 `SceneLoadRunner.OnSceneLoaded` 通知 `LevelFlowSystem.EnterScene(scene.name)`、且路由为 Home 时执行：取消旧对白及回调，清空物品/技能/使用次数/本局关卡统计，重置地图过渡状态，使用配置时间初始化暂停且隐藏的计时器。`Level1Manager` 已删除 Awake 中的重置及配套执行顺序设置，只负责在 Start 打开 UI 和启动开场对白。

这保证从菜单开始、编辑器直接运行 Level1、实际重新加载 Level1 都走同一条初始化路径，在关卡 Start 方法前完成一次本局重置。PlayerAppearance 会通过库存事件刷新，长期存档的音量、解锁阶段、最佳成绩和通关次数保留。

起始时间统一编辑 `GameContent.StartingSeconds`。服务启动时把它连同路由传入 LevelFlowSystem；修改后重新进入 Play Mode 生效。1800 仅作为集中定义的默认值，Model 重置和默认计时初始化命令不再各自写死时间。配置允许 0，拒绝负数、NaN 和无穷大。

进入 Hallway / Travel / Interview 时重置本关耗时，保留已完成前关之后的剩余预算；编辑器直接进入这些场景则使用配置中的起始预算。Travel 保持暂停，旅行耗时仍通过 Timeline 完成入口单独计入成绩。菜单、地图、结算以及未配置的调试场景只暂停计时，不触发新一局重置。

本轮只修改代码、回归检查及说明，现有场景和 prefab 绑定可继续使用。验收重点：从菜单开始后拾取物品，再返回菜单重开，物品/统计清空且起始时间正确；直接运行 Level1 也得到相同初始状态；进入 Level2 后物品和剩余时间延续。

## PlayerController：统一入口与 prefab 装配

按“统一入口，功能模块分开”的方向，Player prefab 根对象现在只挂三个脚本组件：PlayerInput、PlayerController、PlayerAppearance，另保留原来的 Transform / Rigidbody2D / Collider2D。其余模块为普通 C# 对象，无需逐个挂载或拖引用。

| 模块 | 类型 | 当前职责 |
|---|---|---|
| PlayerController | MonoBehaviour | 统一输入入口，创建和初始化模块，转发 Update / FixedUpdate / 触发器 / 碰撞 / 启用与禁用回调 |
| PlayerAppearance | MonoBehaviour | 四套外观的 Sprite/Animator 引用，订阅库存变化并刷新外观，显示受击颜色 |
| PlayerInputMode | 普通 C# 类 | 多来源输入锁、对白订阅与 ActionMap 选择，由 Controller 执行实际切换 |
| PlayerMovement | 可序列化 C# 类 | 移动速度、移动输入、刚体移动和行走动画 |
| PlayerInteract | 普通 C# 类 | 选择交互目标、执行交互，发出 TargetChanged 事件 |
| PlayerAbilityStatus | 可序列化 C# 类 | 椅子碰撞检测、受击阻塞时间、OnHitByChair 事件 |
| PlayerActionController | 普通 C# 类 | 创建三个效果对象，统一动作执行和动画参数 |
| PlayerSneeze / PlayerWave / PlayerDash | 普通 C# 类 | 目标快照、具体效果、冲刺物理与提前结束 |

PlayerController 的 Inspector 集中配置 Appearance 引用，以及 Movement、Ability Status、Action Settings 三组折叠数据：移动速度、受击参数/事件、三个 Action 资产和冲刺力度。PlayerAppearance 继续持有四套外观引用。运行时使用 new 创建内部模块，不会 AddComponent；初始化由一个宿主安排，不依赖多个功能组件的 Awake 顺序。

Level1/Level2/LevelFinalManager 只保留 PlayerController 引用，通过 `player.Actions.SetEnabled(id, true)` 启用技能，不再引用具体技能脚本，也不再接收对白推进输入。UI 服务从 `player.Interaction` 获取交互模块，只订阅 TargetChanged，关卡不再重复维护交互提示绑定。

Level1、Level2、Level3Cutscene、LevelFinal 的旧技能引用、对白/交互提示覆盖和失效的组件删除覆盖已清理。最终关受击教学事件现绑定到 PlayerController 的 `_abilityStatus.OnHitByChair`，冲刺水平力度为 1 的覆盖迁到 `_actionSettings.HorizontalDashForce`。角色层级、外观对象和物理组件沿用现有配置。

Controller 禁用时统一取消动作、清空冷却、解除输入订阅/锁、清理受击颜色，并停止水平移动。仅禁用 Controller 时保留附近目标记录，继续接收触发器进出；整个对象禁用时清空目标记录。重新启用时重新读取对白状态并刷新交互目标，本关技能启用状态保持不变。

## Step 2：统一角色 Action

喷嚏、挥手、冲刺共用 PlayerActionController 的执行流程。移动模块通过 Action 查询限制，不依赖三个具体技能对象。未使用的 PlayerJump 脚本仍保留，本轮未给原本没有跳跃输入的 Player prefab 新增跳跃绑定。

数据分为三层：

| 数据 | 位置与职责 |
|---|---|
| 本局学会的技能、使用次数 | `GameSessionModel`；只有动作成功接受时记录一次使用 |
| 动作参数 | `PlayerActionDefinition` ScriptableObject；时长、效果触发点、冷却、移动条件、移动/跳跃限制、动画参数 |
| 每个角色的执行状态 | `PlayerActionRuntime`；当前执行、效果是否已触发、各技能冷却和本关启用状态，不保存到磁盘 |

现有配置位于 `Assets/Data/Actions`，直接绑定在 PlayerController 的 `Action Settings` 中的 Sneeze / Wave / Dash 字段，不再按路径调用 Resources.Load。可以指定同 ID 的专用配置；运行中的状态使用参数快照，修改配置后重新运行即可生效。

| 配置资产 | 动作时长 | 效果延迟 | 冷却（从出手开始） | 发动条件 |
|---|---|---|---|---|
| `Sneeze.asset` | 0.75 秒 | 0.5 秒 | 1 秒 | 没有水平移动输入 |
| `Wave.asset` | 约 1.167 秒 | 0.5 秒 | 1 秒 | 没有水平移动输入 |
| `Dash.asset` | 最多 0.8 秒 | 立即 | 2 秒 | 有水平移动输入 |

### 动作音效

三个 Action 资产的 `Start Sound` 直接引用 `Assets/Audio/SFX` 中的音频，`Sound Volume` 配置单个动作的音量（0–1）：

| 动作 | 音频 |
|---|---|
| 打喷嚏 | `sneeze.mp3` |
| 招手 | `hello.mp3` |
| 放屁冲刺 | `fart.mp3` |

音效由已导入的 QFramework AudioKit 播放，在动作成功发动并完成 Begin 后触发一次；冷却、对白锁、未解锁或其他动作占用导致的失败输入不会播放。自动喷嚏教学也走同一入口。播放不要求附近存在目标，短音效自然播放结束，独立于动作持续时间；现有主音量通过 AudioListener 控制它们。Player prefab 仍只挂三个脚本组件。

音频已按资源目录整理到 Audio/SFX，没有使用字符串路径加载。更换或调整音量时编辑对应的 Sneeze / Wave / Dash 资产即可。`clearingThroat.mp3` 和 `laser.mp3` 暂未接入。本轮检查包含音频文件、导入 GUID、配置引用和音量范围；实际听感需在 Unity 中确认。

喷嚏、挥手时长按现有动画片段长度给出初值，仍需实际试玩调整。旧组件中的 `_declutterDelay`、`cleanDelay`、`waveDelay`、`coolDownTime` 已由配置资产取代，prefab 中相应历史记录已清理。冲刺的水平/垂直力度在 PlayerController 的 Action Settings 中配置，保留最终关水平力度为 1 的现有 override。

- 同时只执行一个 Action，动作结束和冷却结束分别计算；前一个动作结束后，其他动作可以发动，不必等待它的冷却。
- 常规调用为 `player.Actions.TryPerform(AbilityId.Sneeze)`，统一检查角色/组件启用状态、输入锁、解锁、本关启用、受击阻塞、冷却和移动条件。关卡统一使用 `player.Actions.SetEnabled(id, true)` 启用技能。
- 喷嚏教学只豁免移动条件，不绕过解锁、输入锁和受击规则。已接受的动作不会因随后打开对白而被取消，教学中的延迟效果可以继续完成。
- 喷嚏、挥手在出手时拍下去重后的目标快照，在效果触发点统一生效；销毁或隐藏的目标会跳过。挥手现在会在约 0.5 秒后引发邻居对话/打开电梯，白板不再自己追加延迟。
- 冲刺碰到 Ground / OfficeChair 可提前结束，最多 0.8 秒后自动释放状态；提前结束仍保留冷却。冲刺方向按当前移动输入确定。
- 受击阻塞独立存在，阻止新动作；冲刺碰撞仍按上条结束。角色临时禁用会取消动作、清空冷却和动画参数，并保留本关启用状态，重新启用后仍可使用已激活技能。`SetEnabled(id, false)` 会取消该技能正在执行的动作。
- 切场景开始时立即取消旧角色动作，未触发的效果不会再执行。关闭 PlayerController 本身也会取消当前动作并拒绝新动作。

Unity 中重点检查：六个输入事件直接绑定 PlayerController；Level1 自动喷嚏在教学对白期间生效，交互拾取和四套外观正常；Level2 挥手、电梯和邻居响应；最终关重复清理白板、冲刺碰撞/悬空超时、受击教学与恢复；动作中禁用再启用角色以及中途切关不会残留效果或动画状态。

## 对白与面板表现

所有关卡对白移到 GameContent 的 `Dialogues` 数组。每条配置包含稳定的 ID 和结构化的 `Speaker` / `Text`，修改文本不必再编辑关卡脚本。

- `Home.*`：家中开场、电脑、喷嚏教学、缺物品提醒。
- `Hallway.*`：走廊开场、挥手教学、邻居对白、电梯。
- `Interview.*`：面试引导、任务说明、受击教学、结束对白。

面板使用你绑定的 DialogName / DialogText 分开显示人名与正文。无角色名的教学文字会隐藏名字字段。

- 对白内容淡入、轻微缩放，结束时淡出。
- 正文以 TMP 的 maxVisibleCharacters 打字显示，支持富文本。
- 点击或按键第一次补全文字，下一次推进；每帧最多处理一次推进。
- 剩余时间最后一分钟变色并轻微呼吸缩放；归零停止缩放并保留警告色。
- 面板隐藏、关闭和销毁时取消自己的 Tween 与事件订阅。

你目前的 HUD 只有 Timer 绑定，所以代码会临时创建底部交互提示文本。之后可在 HUD 自己制作提示文字并绑定 `_interactionPrompt`，替代默认样式，不必重写逻辑。

角色/机关也做了接口化：喷嚏只识别 ISneezeTarget，挥手只识别 IWaveTarget，不再直接认识邻居、电梯、白板等具体类型。新增目标只需实现对应接口。多个碰撞体指向同一目标时一次技能只作用一次；延迟效果使用出手时的目标快照。邻居吹走的淡出也改为 DOTween，修复原来第一帧就禁用对象导致淡出中断的问题。

## 关卡流程

保留现有关卡 Scene。GameContent 的 `Levels` 配置控制路由，加载入口集中在 LevelFlowSystem / SceneLoadRunner：

```text
Opening → Level1 → Level2 → MiniLevels → Level3Cutscene
        → MiniLevels → LevelFinal → FinalCutscene
```

- 不再通过 `buildIndex + 1` 选择下一关，调整 Build Settings 顺序不会改变这些连接关系。
- 使用 LoadSceneAsync，加载期间锁住旧玩家输入；重复出口事件不会重复结算或重复加载。
- 地图过渡从系统获取目标，图标使用 MoveTowards，避免帧率或速度导致越过目标后卡住。
- 第一、二关和最终关改用对白完成回调推进，不再使用“等下一次点击时检查某个标记”的流程。
- 最终关显式区分引导、跟随、说明、任务、结束阶段，清完白板后不会被受击教学重新启动椅子生成。
- 最终关任务开始时启动计时，最终成绩使用第 4 阶段，修复原来的硬编码阶段 7。
- 旅行过场的统计使用实际 scene 时间，移除了固定 22 秒。沿用旧规则：过场时间计入成绩，不消耗关卡倒计时。

StartNextLevel 保留为旅行 Timeline 的完成入口；SceneChange、DataTracker、DictionaryDialogs 兼容脚本已删除。未使用的外观 PlayerState 类已移除，外观由 PlayerAppearance 管理。

## 本地存档

无需安装 ES3。使用版本化 JSON 存储纯数据，位置为：

```text
Application.persistentDataPath/CareerQuest/save.json
Application.persistentDataPath/CareerQuest/save.json.bak
```

保存：主音量、已解锁阶段、各关最佳时间、成功通关次数、成功通关最佳总时间。每次关卡完成保存进度；设置变更、程序暂停与退出也会保存。只有携带简历完成最终关才计入成功次数和最佳成功用时。

`GameManager.SetMasterVolume(float)` / `GetMasterVolume()` 可供之后的设置 UI 使用，音量会应用到 AudioListener。目前没有额外制作设置面板。

每次写入先生成临时文件再原子替换，保留上一次有效备份；主文件损坏时读备份。比当前版本新的存档不会被覆盖，读写失败会记录警告，游戏仍可继续。IL2CPP 的保存数据类型保留规则放在 Content/link.xml。

本局物品、技能、倒计时与机关状态不写入长期存档，所以当前不提供关卡中途继续。新游戏清空本局状态，保留最佳成绩和已解锁进度；已解锁进度当前记录在数据层，没有新增关卡选择 UI。

## 验证与后续联调

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File Tools/Verification/Verify.ps1
```

检查包括所有业务代码编译、对白 ID、启用的路由 Scene、原 prefab 脚本及字段绑定、已退役脚本 GUID / 对象引用 / 事件目标清理、Player 输入事件顺序、Action 配置路径/ID/参数/动画引用、动作互斥/效果只触发一次/冷却独立/超时与取消/回调重入/角色状态隔离、对白队列、计时、输入锁、连续受击时间窗、新游戏加载完成时单次初始化/重复点击/直接运行与重载/自定义起始时间/加载失败重试、完整关卡路由、重复出口、长期进度保留、真实 JSON 文件读写、损坏与空存档回退、未来版本保护。

Unity 中按以下顺序验收：

1. 等待导入和编译完成，打开 GameContent，确认两个 prefab 引用正常。
2. 直接运行 Level1：开场对白显示人名/正文；第一次按键补全，第二次推进；没有重复面板与 EventSystem 输入错误。
3. 电脑与喷嚏教学、交互提示、收集三件物品及外观正确；结束对白后输入恢复。
4. 从 Level1 跑到 Level2，剩余时间延续；挥手教学结束才启用技能；电梯只打开一次。
5. 两次 MiniLevels 地图过渡正确，到达最终面试。使用 Timeline 的实际时长，不要求固定 22 秒。
6. 最终关依次跟随、接受任务、受击教学、清理三块白板、结束对白、显示结局。受击连续叠加时不会提前恢复技能。
7. 重开游戏时物品与技能清空，最佳成绩保留；重启应用后主音量和长期进度仍能读取。
8. 查看不同桌面分辨率下的名字、正文、默认交互提示、计时文字位置，按美术需要调整 prefab 或绑定自制提示文字。

这次实现不改成整关 prefab，也没有引入新的 Bootstrap Scene。等本轮玩法和 UI 联调稳定后，再决定是否将常驻服务整理为专门的启动场景。
