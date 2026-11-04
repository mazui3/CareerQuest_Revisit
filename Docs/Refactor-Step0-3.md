# Step 0–3：代码迁移与 UIKit 接入

> 本文记录第一轮迁移。后续已接入你制作的生成版面板、对白配置、关卡路由、动效及存档，当前操作请以 [Step 4–7 接入与验收](Refactor-Step4-7.md) 为准；不再要求将面板移动到 Resources。

> 兼容层现已清理：旧 DataTracker、UIManager、Timer、DictionaryDialogs、SceneChange 脚本已删除；下文有关保留旧对象、旧 Timer 驱动和回退 UI 的说明仅是迁移历史，不再适用。当前由 GameplayUIService 与 SceneLoadRunner 承担这些职责。

> 玩家技能现已统一为 Action，当前结构、配置位置及验收说明见 [Step 2：统一角色 Action](Refactor-Step4-7.md#step-2统一角色-action)。下文技能状态描述同样属于第一轮迁移记录。

> 新游戏重置已迁到 LevelFlowSystem，在 Home 场景实际加载完成后统一执行；Level1Manager.Awake 不再重置。下文有关旧开局入口与写死起始时间的描述也属于迁移历史，详见 [当前新游戏初始化说明](Refactor-Step4-7.md#新游戏初始化单一入口)。

## 当前状态

当前目标为桌面端，手机移植与手机控制面板暂缓。桌面端只要求对白与 HUD 两个面板；下面手机面板的制作说明仅作为后续参考。

代码已接入 QFramework Architecture，现有场景和 prefab 没有修改。`UIManager` 默认使用旧 UI；三个 UIKit 面板的脚本已就绪，prefab 由你制作。DOTween 动效、持久化存档、其他关卡的流程重写留到后续阶段。

这次编译检查使用 Unity 2022.3.41f1 和项目已导入的 QFramework/UIKit 程序集；纯逻辑回归通过。尚未在 Unity Play Mode 验证场景、物理、手机触摸和面板布局，不能把编译通过视为通关验收。

## Step 0：基线

- 引擎：Unity 2022.3.41f1；Input System 1.7.0；当前 Active Input Handling 为 Input System。
- Build Settings 的启用场景顺序：Opening → Level1 → Level2 → Level3Cutscene → LevelFinal → FinalCutscene；MiniLevels 是额外的过渡场景。
- 导入的 QFramework 和 DOTween 文件保持原样。
- 原有 MonoBehaviour 文件名、脚本 GUID、序列化场景引用和公开 UnityEvent 入口保留。
- 第一关从电脑进入对白，结束后启动计时；喷嚏教学结束也会启动计时，沿用原来的玩法。
- 旧场景有空的历史事件目标，例如第一关出口的 `SceneChange.NextScene` 和 Player prefab 的 `OnDisplayDialog`。这些目标为空，不会被执行；这次没有修改这些场景记录。

## Step 1：数据与系统

| 类型 | 职责 |
|---|---|
| `CareerQuestArchitecture` | 注册本项目 Model 与 System |
| `GameSessionModel` | 本局物品、技能解锁、技能使用次数 |
| `LevelProgressModel` | 上一场景、剩余时间、本局各关统计 |
| `DialogueSystem` | 对白队列、当前行、完成回调和取消 |
| `LevelTimerSystem` | 倒计时、当前关耗时、计时状态 |
| `DataTracker` | 旧代码适配层；不再持有另一份游戏数据 |
| `Timer` | 现有场景中的计时驱动，每帧调用系统；不依赖面板是否显示 |

新游戏在 `Level1Manager.Awake` 重置，支持从 Opening 开始和直接运行 Level1。物品、解锁、计数、关卡统计和计时都会重置。`ResetStats` 只清统计，`StartNewGame` 才清整个本局。

后续场景创建 Timer 时会保留上一关剩余时间，重新计算本关耗时。`Timer.timeRemaining` 现在是兼容属性，不再在 Inspector 显示；起始配置仍使用 `startTime`。旧脚本对该属性的读写仍然可用。

这不是磁盘存档，退出程序不会保存。后续存档应保存纯数据快照，不直接保存 Architecture、Model、UnityEvent 或场景对象。

## Step 2：玩家

`PlayerController` 保留现有外观引用和 Collect/Switch 方法，运行时自动添加以下组件，无需修改 Player prefab：

- `PlayerAppearance`：根据物品状态选择外观与 Animator，处理受击颜色。
- `PlayerInputMode`：按持有者管理输入锁；对白和旧关卡输入锁不会相互误解除。
- `PlayerAbilityStatus`：检查技能解锁、暂时禁用、移动限制及其他技能执行状态。

技能的 `Activate` 表示本关启用并记录已解锁；`Deactivate` 只禁用本关使用。受击只延长临时禁用时间，不会解锁或重新启用尚未开放的技能。喷嚏和挥手要求静止，冲刺要求有移动输入，桌面与手机按钮走同一检查。

`PlayerMovement` 在 FixedUpdate 写入速度，不再每帧开启/关闭 InputAction。`PlayerInteract` 保留所有有效候选，选择最近目标；离开非当前目标不会丢失当前交互。物品或门的提示与剧情对白分开清理。

原 `Player/States` 类暂留，避免破坏外部引用；当前外观流程不再使用这些类。技能作用目标的接口化留到后续步骤。

## Step 3：制作三个面板 prefab

使用已有脚本，挂在面板根对象上。**不要再用代码生成器生成同名脚本覆盖它们**；UIKit 可以直接加载这些 UIPanel 子类。脚本命名空间是 `CareerQuest.UI`。

保存位置必须为：

```text
Assets/Resources/CareerQuest/UI/UIDialoguePanel.prefab
Assets/Resources/CareerQuest/UI/UIGameHUD.prefab
Assets/Resources/CareerQuest/UI/UIMobileControlsPanel.prefab
```

每个根对象使用全屏拉伸 RectTransform，面板不必自带 Canvas 或 EventSystem，由 UIRoot 管理层级。`Content` 必须是根对象的子节点，不能把面板根对象拖进 Content 字段。可以直接复制现有 UI 子对象保留美术与布局。

| 根对象脚本 | Inspector 字段 | 绑定内容 |
|---|---|---|
| `UIDialoguePanel` | Content | 对白框子对象 |
| | Line Text | 显示当前句的 TMP_Text |
| `UIGameHUD` | Timer Text | 倒计时 TMP_Text |
| | Prompt Content | 交互提示子对象 |
| | Prompt Text | 提示用 TMP_Text |
| | Normal / Urgent Timer Color | 正常与最后一分钟颜色 |
| `UIMobileControlsPanel` | Content | 所有手机操作的容器子对象 |
| | Sneeze / Wave / Dash Button | 对应按钮对象 |
| | Pick Up / Open Button | 对应交互按钮对象 |

手机操作有两种接法，选择一种，避免重复触发：

1. 复用现有 `Mobile Controls` prefab 中的 OnScreenButton 和 Control Path，保留原来的 Input System 输入链。方向键继续复用 `<Gamepad>/dpad/left` 和 `<Gamepad>/dpad/right`。
2. 技能与交互按钮改用普通 Button 的 OnClick，绑定面板自身的 `Sneeze`、`Wave`、`Dash`、`Interact` 方法；同时移除这些按钮上原来的 OnScreenButton。方向键仍使用 OnScreenButton。

不要把 prefab 按钮绑定到场景 Player；面板打开时会收到当前场景的玩家上下文。

对白推进继续使用 PlayerInput 的 `UI/TapAnywhere` → `Level1Manager.DisplayNextDialogLine`。不需要再添加一个点击下一句的 Button，避免同一次点击走两条推进路径。面板纯显示，不掌握剧情完成回调。

桌面只需要对白与 HUD 两个 prefab；不会检查或加载手机操作面板。

## UIRoot 与输入设置

导入的默认 UIRoot 使用旧 `StandaloneInputModule`，与当前项目的新 Input System 设置不匹配。建议先只在 Level1 放置一个 UIRoot 实例，并在该实例上完成配置：

1. UIRoot 的 EventSystem 移除或禁用 `StandaloneInputModule`，添加 `InputSystemUIInputModule`，使用其默认 UI Actions。
2. 场景中只保留一个启用的 EventSystem。若 UIRoot 自带一个，禁用场景原来的 EventSystem。
3. 保留原 `UIManager` 组件、它的 Player Interact 引用和现有 `Timer` 组件。
4. 保留旧 Canvas 与引用作为迁移回退，不要禁用承载 UIManager/Timer 的整个对象。
5. 在 Level1 的旧 `UIManager` 上勾选 **Use UIKit**，重新进入 Play Mode。

代码会检查 prefab、UIRoot 旧输入模块和重复 EventSystem；条件不满足时打印原因并继续使用旧 UI。切换成功后只隐藏旧对白框、计时文字和手机操作容器。

现有 `UIManager` 仍是场景入口适配器，不能立刻删除。其他关卡依然通过它工作；完成后续迁移才能删除它。

## 运行验证

在项目根目录执行：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File Tools/Verification/Verify.ps1
```

脚本使用 Unity 自带编译器，不下载依赖，也不启动第二个 Unity 实例。输出在忽略的 `Temp/CareerQuestVerification`。需要项目已经在 Unity 导入过，以提供程序集引用。它编译现有 Assembly-CSharp 源文件和所有业务脚本，并运行计时、对白、重开、输入锁和受击时间窗的回归检查。

Unity 中还需人工验证：

| 场景/操作 | 预期 |
|---|---|
| 直接运行 Level1 | 开场对白正常，读完可移动，物品未收集、技能未解锁 |
| 电脑触发 | 动画与对白只触发一次，读完启动计时 |
| 喷嚏教学 | 自动喷嚏 → 技能说明 → 恢复输入，按钮状态正确 |
| 对白期间进入/离开交互范围 | 提示不覆盖/关闭剧情，结束剧情后可显示有效提示 |
| 重叠物品/门 | 交互当前目标后仍可选择剩余目标，离开其他目标不清空它 |
| 收集领带、袜子、简历 | 外观与 Model 一致，后续场景仍持有 |
| Level1 → Level2 | 剩余时间延续，本关耗时从零开始 |
| 连续被椅子撞击 | 禁用时间延长，不提前恢复，也不解锁新技能 |
| 中途退出到菜单再开新游戏 | 物品、解锁、统计和计时全部重置 |
| UIKit 缺 prefab / 未准备好 UIRoot | 显示具体警告，旧 UI 继续工作 |
| UIKit 面板准备完毕后切换 | 新 UI 显示，旧显示隐藏，无重复按钮输入 |
| 手机操作 | 方向、技能、交互可用；对白时游戏操作隐藏，点击推进对白 |

默认场景重载配置下支持关闭 Domain Reload 后重开 Play Mode，Architecture 会在进入 Play 时重置。仍需在你的 Editor 设置下执行上述重开检查。

## 后续阶段

把其他关卡的布尔标记迁成对白完成回调；对白改为 ScriptableObject 配置；统一关卡流转；接入 DOTween 并处理面板隐藏/销毁时的 Tween 清理；最后添加本地存档与旧适配层移除。
