# 关卡视差层

Level1 的 `foreground` 已挂上 `CareerQuest.ParallaxLayer`，Camera 引用 Main Camera。组件统一移动父物体，下面的图片无需分别挂脚本。

Inspector 参数：

| 参数 | Level1 初始值 | 含义 |
|---|---|---|
| Camera | Main Camera | 实际输出画面的相机，不是 Virtual Camera |
| Horizontal Scroll Factor | 0.4 | 屏幕横向滚动速度为普通关卡的 40% |
| Vertical Scroll Factor | 1 | 垂直方向保持普通关卡的表现 |

系数 0 表示相机平移时固定在画面上，1 表示普通世界物体，大于 1 表示比普通世界物体划过得更快。这里的“固定”仅针对相机平移，不包含缩放或旋转。前景使用 0.4 是当前美术需求；自然景深效果通常是近景快、远景慢。

组件在 CinemachineBrain 更新后读取 Main Camera 的位移，使用初始位置计算偏移，不依赖角色速度或 Time.deltaTime。第一帧在相机就位后记录基准，保留场景中摆好的位置；停下相机时视差也停止。禁用后停止更新，重新启用后以当前位置重新建立基准。

Level1 前景父物体 Z 已从 -10 改为 0，避免花出现在相机后方。三盆花的 SpriteRenderer 使用已有的 Foreground Sorting Layer，显示在角色前面；原来的 X/Y 和尺寸保留。Z 不参与视差速度计算。

`background` 当前仍含地面和墙壁等碰撞物体，因此保持静止，不挂视差组件。需要远景时，另建仅放装饰图片的父物体再挂同一组件。`gameplay`、角色、相机、碰撞和交互物体不要放在视差层下面；多层视差的父物体也不要互相嵌套。

编辑其他关卡时，在装饰层父物体 Add Component → Parallax Layer，将 Main Camera 拖入 Camera，再设置系数。Play 后往返移动角色，观察前景和地面之间的相对移动。到达相机边界时，前景应随相机一起停止滚动。慢速层与世界坐标不再一一对应，整关覆盖范围、花的位置和大小需要在运行画面中调整。

这个组件适用于当前固定朝向、固定缩放的 2D 正交相机，不会自动平铺图片或补齐关卡边缘。
