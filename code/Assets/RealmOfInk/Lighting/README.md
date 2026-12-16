# 光照着色

自主 Phong 光照、Gouraud 与 Phong shading、材质和光源参数。独立实验场景使用 LightingLab。

## 阴影联动（与 05 联合，C09）

`Phong.shader` 直接 include 05 的 `Shadow/Shaders/ShadowSampling.hlsl`，在片段（Phong）与顶点（Gouraud）中调用 `ROI_ShadowVisibility(positionWS, normalWS)` 采样 05 生成的 `_ROI_ShadowDepth` 阴影贴图，并把可见度因子只乘到直接光（ambient 保持不变）。无阴影 provider 时 `_ROI_ShadowValid < 0.5`，函数早退返回 1（全亮），因此 LightingLab 单独运行时表现不变。

联合验证场景 `LightingShadowLab`（`LightingShadowLabBuilder`）同时放置 03 的 Phong 材质物体与 05 的 `CustomShadowMap`，两个光方向取自同一方向光以保证阴影区域与实际受光一致。证据截图见 `demo/lighting/`：`shadow_phong.png`（逐像素，阴影开）、`shadow_off.png`（阴影关）、`shadow_gouraud.png`（逐顶点）。

## 主场景接入（MainGame）

菜单 `Realm of Ink/03/Apply Lighting to MainGame`（`MainGameLightingBuilder`）把共享场景 MainGame 的灰盒（URP Lit）整体切换到 `RealmOfInk/Phong` 着色器，把方向光（GrayboxLight）挂上 `PhongLightController` 统一驱动，并在 05 的 `ShadowDepth` 存在时附加 `CustomShadowMap`，实现 03 光照与 05 阴影在主场景共同显示。脚本按 `ProjectBootstrap` 的菜单式、可再生成模式实现，不手改主场景。

## 着色方式与动态光源验证

`Phong.shader` 用 `#pragma multi_compile __ _GOURAUD` 在两种着色方式间切换：默认逐像素 Phong（片元级高光），启用 `_GOURAUD` 后为逐顶点 Gouraud（顶点级高光、片元插值）。同一场景、相机与光照下仅切换关键字：

- `phong_perpixel.png` —— 逐像素 Phong，高光边缘更锐利；
- `gouraud_pervertex.png` —— 逐顶点 Gouraud，低细分网格上高光被顶点插值抹平。

两张由 `LightingScreenshot.Capture()` 离屏生成（`demo/lighting/`）。对比可见逐像素高光更集中，逐顶点高光更平滑但网格级粗糙。

`LightingDynamicScreenshot.Capture()` 固定视角、环境光与光色，只改 `_LightDir` 的方向，生成 `dynamic_light_front/back/top.png`。高光在正面/背面/顶光下位置随之移动，证明 `PhongLightController` 在运行时确实驱动光源，而非静态烘焙。

> 截图脚本需要真实图形设备。离屏渲染用 `RenderTexture`，在 `-nographics`（Null 设备）下 `RenderTexture.Create` 会失败并输出单色灰图。批处理截图命令**不要**加 `-nographics`：
> `Unity -batchmode -projectPath code -executeMethod RealmOfInk.Lighting.Editor.LightingScreenshot.Capture -quit -logFile ...`

## 数学与边界测试

`Math/PhongMath.cs` 只依赖 `System.Numerics`，同一份源码在 Unity 与独立 .NET 测试中共同编译（沿用 Spatial 的 `SpaceMath` 做法）。边界处理：

- 零长度法线 / 向光 / 向视方向显式抛 `ArgumentException`（`System.Numerics` 归一化零向量会产出 NaN，而不是静默传播）；
- `shininess <= 0` 或非有限值抛 `ArgumentOutOfRangeException`；
- 半向量退化（`l = -v`）时跳过高光，避免归一化零向量；
- `N·L <= 0`（背光面）不计算高光，环境光保持独立。

`tools/LightingTests` 是独立回归（`dotnet run --project tools/LightingTests`），9 用例覆盖上述边界：`head_on_sums_ambient_diffuse_specular`、`grazing_unlit_side_is_ambient_only`、`specular_exponent_matches_pow`、`half_vector_opposite_view_skips_specular`，以及 `zero_normal_throws`、`zero_toLight_throws`、`zero_toView_throws`、`shininess_zero_throws`、`shininess_negative_throws`。相同用例经 `Tests/EditMode/LightingCases.cs` + `UnityLightingTests.cs` 挂到 Test Runner（EditMode 程序集引用 `RealmOfInk.LightingMath`）。
