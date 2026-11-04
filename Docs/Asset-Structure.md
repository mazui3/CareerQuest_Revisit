# 资源目录与加载约定

当前项目资源目录如下：

```text
Assets/
  Art/
    Sprites/                 图片、角色图集、背景、UI 图片
    Animations/              AnimationClip 与 AnimatorController
  Audio/
    Music/                   背景音乐
    SFX/                     动作与交互音效
  Data/
    Actions/                 喷嚏、招手、冲刺的配置资产
  Resources/
    CareerQuest/
      GameContent.asset      按路径加载的配置入口
    DOTweenSettings.asset    DOTween 自身的设置
  Prefabs/                   玩家、机关、可交互对象
  UI/                        UIKit 面板 prefab
  Scenes/                    关卡与过场场景
  Scripts/                   业务代码
  Input/                     Input Actions
  Timeline/                  过场 Timeline
  Settings/                  渲染等项目配置
```

QFramework、QFrameworkData、Plugins、TextMesh Pro 和 StreamingAssets 保留各自现有组织方式。

## Resources 的用途

`Assets/Resources` 是有效位置。Unity 也允许 Assets 下有多个名为 Resources 的目录，加载路径按 Resources 内的相对路径填写。现有入口仍是：

```csharp
Resources.Load<GameContent>("CareerQuest/GameContent");
```

Resources 适合需要通过路径查找的入口资源。里面的资产及其依赖会纳入构建，未使用的资产也可能因此进入包体；这不表示全部内容都会在启动时一次性加载到内存。[Unity 2022.3 官方说明](https://docs.unity3d.com/2022.3/Documentation/Manual/LoadingResourcesatRuntime.html)

本项目的音乐、图片、面板和 Action 资产使用序列化对象引用：

- Player prefab 的 Action Settings 引用 Data/Actions 中的三个资产。
- Action 的 Start Sound 引用 Audio/SFX 中的音频，通过 AudioKit 的 AudioClip 重载播放。
- SpriteRenderer、动画片段和 UI 引用 Art/Sprites 中的图片。
- GameContent 引用 Assets/UI 中的两个面板。

这些资源可以放在普通目录，通过引用关系作为依赖进入构建。背景音乐放在 Audio/Music；需要使用时，把 AudioClip 绑定到播放器或配置上。如果未来新增按名字加载的方案，再明确选择 Resources、ResKit/AssetBundle 或其他资源系统。

## 本次移动

| 原目录 | 当前目录 |
|---|---|
| Assets/Image | Assets/Art/Sprites |
| Assets/Animation | Assets/Art/Animations |
| Assets/Music 中的背景音乐 | Assets/Audio/Music |
| Assets/Music/sfx | Assets/Audio/SFX |
| Assets/Resources/CareerQuest/Actions | Assets/Data/Actions |

移动同时保留文件和文件夹的 `.meta`，315 个文件和元数据的内容比对一致，图片图集的内部 Sprite ID 和导入设置保持原样。Unity 通过 GUID 跟踪这些引用，移动时应保留元数据。[Unity 官方元数据说明](https://docs.unity3d.com/2022.3/Documentation/Manual/AssetMetadata.html)

业务代码中的 GameContent 加载路径保持不变。验证脚本已更新动画、音效和 Action 配置路径。后续手动移动资源优先使用 Unity 的 Project 窗口；在文件系统中移动时，必须同步移动配套 `.meta`。

本轮迁移后，315 个文件/元数据再次比对一致；72 份场景、prefab、动画及配置的 GUID 引用扫描未发现无法解析的引用。目录、绑定、脚本编译和 102 项逻辑回归通过。旧清理检查已兼容被移除的非构建测试场景；正式路由仍要求场景文件存在并启用构建。

运行 `Tools/Verification/Verify.ps1` 可检查资源布局、面板与 Action 绑定、场景路由、脚本编译及逻辑回归。文件与 GUID 检查不代替 Unity 中对图片、动画和声音的实际预览。
