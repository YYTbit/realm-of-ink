# 水墨渲染（NPR）

本模块为《Realm of Ink》提供非真实感水墨渲染效果，包含墨色映射、视角与深度描边、宣纸纹理及空间波前过渡。模块通过 `IWorldVisual` 接收关卡的世界状态，并使用 URP RenderGraph 在运行时叠加水墨画面。

## 工程接入

使用 Unity 6000.0.65f1、URP 17.0.4 打开 `code`。主场景为 `Assets/RealmOfInk/Scenes/MainGame.unity`，独立样例为本模块的 `Scenes/InkLab.unity`。

- `Settings/RealmRenderer.asset` 已配置 `InkRenderFeature`，引用 `NPR/InkRenderSettings.asset`。
- `InkRenderSettings` 指定水墨材质、合成材质与 `InkWorld` 层。现实画面继续使用原表面材质，水墨渲染通过运行时克隆材质实现，避免直接修改原材质。
- `InkWorldVisual` 同步过渡进度和过渡原点，并兼容 InkLab 原有的 `targetMaterials` 接口。
- `InkProfile`、`InkProfileAssignment` 和 `InkProfileLibrary` 提供按对象配置水墨风格的能力。Profile 库目前包含默认、建筑、角色、自然和道具五类预设；对象可通过 `InkProfileAssignment` 指定使用的 Profile，未指定时使用默认配置。
- CombatJourney 加载的校园模型加入 `InkWorld` 层。角色、桥梁和战斗实体仍按各自模块控制。

## 渲染过程

`InkWashBasic.shader` 根据主光方向与 05 模块提供的 `ROI_ShadowVisibility` 计算画面明暗，并将结果映射到深墨、中墨和浅墨三个颜色区域。与原有离散分段不同，当前版本采用连续插值，使不同明暗区域之间的过渡更加平滑。

墨色映射完成后，根据 `_BaseColorInfluence` 混合原始材质颜色，以保留适量物体固有色；同时结合墨色对比度、阴影强度等参数调整最终画面。Shader 还保留视角轮廓、屏幕深度轮廓和宣纸纹理等效果。

`InkProfile` 用于保存不同对象的水墨风格参数，包括浅墨、中墨、深墨颜色，原始颜色影响程度，阴影强度，墨色对比度，轮廓强度和轮廓颜色。通过不同 Profile，可以对建筑、自然环境和道具等对象进行差异化配置。目前建筑 Profile 的视角轮廓强度设为 0，以避免掠射角区域出现大面积异常黑色轮廓。

`InkTransition.hlsl` 统一计算空间过渡遮罩。进度 0 保留现实画面，进度 1 完整覆盖所选物体，中间进度根据过渡原点、扩散半径与羽化宽度传播；反向切换使用相反的进度。默认扩散半径为 32。

`InkRenderPass` 在不透明物体之后，以原深度只读方式绘制所选物体。水墨纹理使用 RGBA8 保存颜色与覆盖率，避免相机 HDR 格式丢失 alpha。合成阶段显式读取相机颜色和 RenderGraph 管理的全局水墨纹理，按覆盖率混合，并保留现实画面的 alpha。进度为 0 时跳过额外绘制；过渡结束后释放运行时材质。

当前工程使用 MSAA 1 和中间颜色纹理。合成采用 Core 的 `Blit.hlsl` 全屏顶点入口。

## 接口与参数

| 入口或参数 | 用途 |
|---|---|
| `InkWorldVisual.SetTransition` | 接收 From、Target、Progress、Origin，控制世界过渡 |
| `InkRenderSettings` | 管理覆盖层、材质、扩散半径和羽化宽度 |
| `InkProfile` | 保存对象的水墨颜色、阴影、对比度和轮廓参数 |
| `InkProfileAssignment` | 为场景对象指定水墨 Profile |
| `InkProfileLibrary` | 管理 Profile 预设并提供默认配置 |
| `NprDebugModule` | 通过 `IDebugModule` 调整墨色、描边、宣纸与过渡 |
| `_InkDarkColor / _InkMidColor / _InkLightColor` | 深墨、中墨和浅墨颜色 |
| `_MidThreshold / _LightThreshold / _StepSoftness` | 明暗映射相关参数 |
| `_BaseColorInfluence / _InkContrast / _ShadowStrength` | 原始材质颜色影响、墨色对比度和阴影强度 |
| `_OutlineStrength / _DepthEdgeStrength` | 视角轮廓与深度轮廓强度 |
| `_PaperTex / _PaperScale / _PaperStrength` | 宣纸纹理采样及强度 |
| `_InkTransition / _TransitionOrigin / _TransitionRadius / _TransitionFeather` | 空间扩散过渡 |

## 验证

`Tests/NprIntegrationTests.cs` 提供三项 Unity EditMode 检查，覆盖双向过渡与旧材质接口、合成纹理归属及 MainGame 的现实表面材质。

运行 MainGame 时，激活印章后按 R 切换世界，检查进度为 0、中间态和 1 时的画面，并重复往返。03/05 模块的光照与阴影联调在相同场景另行复核。

生产 HLSL 中的过渡、混合及像素步长函数已完成 18 项 Chrome / SwiftShader GPU 读回检查，并通过四组独立 D3DCompile 编译；NPR 状态组件使用 Unity 托管程序集独立编译通过。新增的 Unity 测试及 RenderGraph 场景运行结果在 [项目验证记录](../../../../docs/VERIFICATION.md) 中分别记录。

```powershell
python tools/test_npr_math.py --browser 'C:/Program Files/Google/Chrome/Application/chrome.exe'
