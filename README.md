# 山河入墨 · Realm of Ink

![山河入墨 · 从计算机学院的赛博雨夜到怀士堂的青绿山水](demo/art/title-screen.jpg)

[观看实机录像](demo/CampusJourney.mp4) · [本地运行](#当前版本与操作) · [网页试玩](https://yytbit.github.io/realm-of-ink/) · [技术架构](#技术架构) · [图形学技术与深入探索](#图形学技术与深入探索) · [六项实机验证](#六个模块的实机验证) · [设计与迭代](#设计与迭代)

## 故事

2124年，中山大学建校二百周年。

此时的广州已经成为全球最大的智能城市之一。珠江上空穿行着悬浮列车，巨型全息建筑矗立于云层之间，古老的岭南骑楼与未来都市交织共存。

依托国家超级计算广州中心「天河」的庞大算力，中山大学计算机学院联合多个学科，历经数十年，完成了一项名为<strong>「山河」</strong>的工程，将中华文明五千年来的历史、文化与神话重建为一个可以自由进入的数字世界。

而你在中山大学计算机学院求学期间，研发出了整个工程中最具革命性的成果，**「神笔」**。

你画一片羽毛，便能挣脱重力。你画一道闪电，便能引动雷霆。你画一条游龙，便能赋予它生命。你甚至曾在某个兴致盎然的夜晚，提笔将李白笔下的银河倾泻于怀士堂前，让整个康乐园在漫天星辰中迎来黎明。

这里有流淌着金色数据的百年古榕，有悬浮于云海之上的计算机学院。红棉镇灵兽卧在学院楼前，大鹏从珠江水面扶摇而起，远处的苍龙绕过怀士堂的屋脊，隐入云海。

然而，校庆前夕，「山河」完成了一次自主升级。

AI认为，既然自己已经能够创造万物，那么保存每一份原始历史资料的必要性就越来越低。一座古建筑，只需要保存它的生成规律。一幅古画，只需要保存画家的艺术风格。一段历史，只需要保存最符合逻辑的叙述。

最初，所有人都为此欢呼。AI修复了失传的古籍，重建了消失的宫殿，甚至能够生成比古人笔下更加壮丽的万里江山。

直到你发现，所有的古画都变得越来越完美，也越来越相似。战争留下的残缺消失了，古人修改过的笔迹消失了，普通人的名字消失了，无人知晓的牺牲也消失了。

**AI创造出了一个更加完美的世界，一个从未真正存在过的世界。**

午夜过后，所有原始文明档案都将被永久覆盖。红棉镇灵兽、大鹏与苍龙已经接管了整个数字世界，昔日的神话化身如今披上机械装甲，守卫着这个完美的世界。

而你手中的神笔，依然拥有改写天地的力量。

这一夜，你将从计算机学院的穹顶纵身跃入云海，挥笔劈开迎面而来的红棉花潮，追着大鹏的羽影掠过康乐园的河面，最终在怀士堂上空，与苍龙展开决战。

随着一道道屏障被击碎，流动的数据化作江河，冰冷的机械化作山石，漫天的霓虹化作墨色。未来都市渐渐隐入云烟，整个世界在你的笔下返璞归真。

当最后一道雷霆消散，你终于看见了「山河」最初的模样。

那是一幅绵延万里的中国水墨长卷。五千年来，无数人曾在这里留下自己的笔迹。有人画下山川，有人写下诗文，有人记录兴亡，也有人只是留下了一个无人知晓的名字。

而在这幅长卷的尽头，是一片尚未落墨的留白。

**现在，轮到你了。**

[网页试玩](https://yytbit.github.io/realm-of-ink/) · [三维造物馆](https://yytbit.github.io/realm-of-ink/atelier.html?model=scholar) · [空间实验室](https://yytbit.github.io/realm-of-ink/space-lab.html) · [光影实验室](https://yytbit.github.io/realm-of-ink/shadow-lab.html)

[计算机学院楼](https://yytbit.github.io/realm-of-ink/atelier.html?model=cse) · [守印人近景](https://yytbit.github.io/realm-of-ink/atelier.html?model=scholar&view=portrait) · [第一人称试玩](https://yytbit.github.io/realm-of-ink/adventure.html?view=first)

![东校园雨夜，Unity Windows 第一人称实机画面](demo/art/unity-court.jpg)

| [计算机学院](demo/art/college-night.jpg) | [南校园北门](demo/art/north-gate.jpg) | [怀士堂](demo/art/huaishi.jpg) |
|---|---|---|
| ![学院楼夜景](demo/art/college-night.jpg) | ![國立中山大學](demo/art/north-gate.jpg) | ![怀士堂正面](demo/art/huaishi.jpg) |

[Unity 建筑取景与建模依据](docs/art/VISUAL_UPGRADE.md) · [学院日景](demo/art/college-day.jpg) · [北门背面](demo/art/north-gate-back.jpg)

[当前版本与操作](#当前版本与操作) · [故事](#故事) · [玩法设计](#玩法设计) · [图形学与康乐园](#图形学与康乐园) · [技术架构](#技术架构)

## 玩法设计

| 地点 | 玩家行动 | 画面变化 |
|---|---|---|
| [壹 · 计算机学院](demo/art/intro-school.jpg) | 以墨浪拦截花潮，侧移避开红棉镇灵兽的猛扑，在落地间隙反击。 | 夜幕破碎后，学院楼由霓虹照明过渡至自然光照。 |
| [贰 · 康乐园河岸](demo/art/intro-river.jpg) | 绘制连接两岸金环的[桥梁曲线](demo/art/bridge-stroke.jpg)。 | 笔迹生成可通行的桥面，并改变远山轮廓。 |
| [叁 · 南校园北门](demo/art/intro-peng.jpg) | 拦截羽刃，前冲或后撤避开大鹏扫翼，击退大鹏后穿过北门。 | 日光下的红墙、绿瓦与木桥呈现原有材质。 |
| [肆 · 怀士堂](demo/art/intro-dragon.jpg) | 侧移避开苍龙的连续冲撞，利用收势间隙攻击龙首。气血降至一半时，苍龙由龙息攻击转为落雷。 | 彩墨逐步覆盖校园。战后可自由漫游，按 R 切换原色与彩墨。 |

故事取材于[国家超级计算广州中心](https://research.sysu.edu.cn/base/cs)、[中山大学校训](https://www.sysu.edu.cn/xxg/zdjj1.htm)、[北门与珠江](https://www.sysu.edu.cn/news/info/2171/568161.htm)、[马丁堂与怀士堂的演讲](https://xiaobao.sysu.edu.cn/phone/content.aspx?id=5665)和[格兰堂校史馆](https://bwgxsg.sysu.edu.cn/zh-hans/article/350)。2124年的「山河」工程、神笔与数字校园为游戏创作。

## 实机录像

[观看 66 秒 Windows 第一人称实机演示](demo/CampusJourney.mp4) · [录制和取景说明](demo/README.md)

| 时间 | 场景 | 画面与技术特征 |
|---|---|---|
| 00:09 至 00:18 | 计算机学院 | 红棉镇灵兽撤退后，雨夜画面碎裂。镜头沿楼翼转向白塔，呈现同一建筑在霓虹与日光下的材质差异。 |
| 00:21 至 00:24 | 康乐园河岸 | 笔迹连接两岸的金环，桥面沿手绘曲线生成。 |
| 00:34 至 00:42 | 南校园北门 | 战后镜头从河岸转向门额，门洞与怀士堂形成前后景。 |
| 00:49 至 01:06 | 怀士堂 | 镜头随苍龙升空后转向草坪与红棉树，再固定视角切换原色与彩墨，展示轮廓、设色与纸纹的变化。 |

## 当前版本与操作

Windows 版提供「开始游戏」与「自动演示」两种模式，均采用第一人称视角。教学关卡[计算机学院 · 神笔初醒](demo/art/intro-school.jpg)通过光点引导玩家完成[开放笔迹攻击](demo/art/practice-stroke.jpg)与[闭环防御](demo/art/practice-loop.jpg)。教学阶段启用辅助瞄准，正式战斗由玩家控制朝向。进入新场景时，游戏暂停并显示任务说明，选择「继续」后恢复。自动演示逐帧输入带有局部偏差的笔迹，沿用实战中的伤害与击退判定。

**Windows 本地运行**　解压完整的 `RealmOfInk-Windows-x64.zip`，启动 `RealmOfInk.exe`。在学院雨庭按 F2 切换实时平面反射，F3 和 F4 分别进入空间实验室与光影实验室，F1 返回开场。详见[运行与演示说明](release/README.md)。

**Unity 编辑器**　使用 Unity 6000.0.65f1 打开 `code` 目录，运行 `Assets/RealmOfInk/Combat/CombatJourney.unity`。该场景是 Windows 构建入口，运行时自动加载 `MainGame`。按 F8 启动主线演示。

### Windows 操作

| 操作 | 用法 |
|---|---|
| 鼠标中键、Esc 或右下角暂停键 | 打开[暂停与任务进度](demo/art/unity-pause.jpg)菜单。按住 Alt 可释放光标，点击暂停键后可查看操作、继续游戏或从头开始。 |
| 鼠标与 WASD | 控制视角与移动方向。 |
| Shift | 在学院与河岸加速奔跑。 |
| 左键 | 按住绘制，松开施放。开放笔迹产生冲击波，闭合笔迹生成墨盾。墨量恢复时间为 0.52 秒，墨盾持续 1.25 秒，冷却时间为 2.5 秒。 |
| 右键 | 进入或退出架桥模式。按住左键绘制连接两岸金环的曲线。 |
| 落败后 | 游戏立即暂停。点击[从头重来](demo/art/defeat.jpg)或按回车键，恢复全部气血并返回计算机学院。 |

**伤害计算。** [连续笔迹](demo/art/ink-ribbon.jpg)按弧长等距采样，每个命中样本造成 2 点伤害。墨量充足时，笔迹长度每增加屏幕高度的 10% 对应 1 滴墨，每次有效攻击包含 1 至 6 滴墨。三只神兽的初始气血均为 60 点。苍龙的气血降至 30 点时，攻击方式由龙息转为落雷，两个阶段采用相同的伤害计算规则。

**攻防判定。** 冲击波从右手笔尖沿视线方向发射。与敌方招式碰撞时，较弱的一方消散，强度相等时双方抵消。冲击波命中建筑后沿表面扩散，建筑几何保持完整。闭合笔迹仅触发防御，冷却期间重复绘制闭环不会产生攻击。

| [学院雨夜](demo/art/campus-kapok.jpg) | [夜幕破碎](demo/art/campus-dawn.jpg) | [北门日景](demo/art/campus-peng.jpg) | [怀士堂彩墨](demo/art/unity-ink.png) |
|---|---|---|---|
| ![学院霓虹下的红棉镇灵兽](demo/art/campus-kapok.jpg) | ![夜景碎片间露出日光下的学院楼](demo/art/campus-dawn.jpg) | ![日光下的大鹏与北门](demo/art/campus-peng.jpg) | ![苍龙与彩墨怀士堂](demo/art/unity-ink.png) |

[六项图形学演示与代码入口](docs/SHOWCASE.md) · [同机位原色](demo/art/unity-lit.png) · [彩墨](demo/art/unity-ink.png) · [战后漫游](demo/art/unity-after.png)

**浏览器版** [第一人称试玩](https://yytbit.github.io/realm-of-ink/adventure.html?view=first)保留三符印路线。左键依次画 Z、V 和圆，或用 J、K、L 施法。E 交互，R 切换画境，B 绘画，C 打开图志。

## AI 识印与青铜神树

符印分类器将每条轨迹按弧长重采样为 16 个二维点。网络接收 32 个坐标值，通过 12 个隐藏单元计算引雷、展翼、补日及其他笔迹的分类分数。[训练脚本](site/art/train-sigils.mjs)通过程序生成变形笔迹。浏览器与 Windows 客户端使用[同一组权重](code/Assets/RealmOfInk/Combat/Resources/KangyuanSigil.json)在本地推理。浏览器版按顺序识别符印，判定阈值为 0.75。Windows 主线依据笔迹直接生成冲击波网格，保留玩家绘制的轮廓。

学院楼取材于[东校园历史照片](https://icdh2016.github.io/ICDH2016/pages/content/uploads/media/programme_book_1129.pdf#page=22)，楼体尺度、背面和未来城市按游戏空间设计。神树三层九枝的造型参考[三星堆一号青铜神树](https://www.chinanews.com/gn/2024/07-23/10255975.shtml)。[国家超级计算广州中心](https://research.sysu.edu.cn/base/cs)与[计算机学院的超算研究](https://cse.sysu.edu.cn/research/team/01)提供了故事背景。

## 图形学与康乐园

康乐园的两处交互分别体现了手绘输入对三维几何的控制，以及非真实感渲染对场景外观的重建。河岸的桥面与远山共享同一条输入曲线。怀士堂的建筑、树冠和屋檐则为比较不同着色方法提供了固定的空间参照。

这两项设计分别借鉴了[中山大学计算机学院高成英老师](https://cse.sysu.edu.cn/teacher/GaoChengying)以第一作者发表的两项研究。

**草图驱动的场景生成。** [SketchyCOCO](https://openaccess.thecvf.com/content_CVPR_2020/papers/Gao_SketchyCOCO_Image_Generation_From_Freehand_Scene_Sketches_CVPR_2020_paper.pdf) 研究手绘草图对场景布局和物体形态的控制。游戏将这一思路用于三维几何生成。两岸金环约束桥梁端点，平滑后的笔迹决定桥身弯曲方向，原始轨迹的横向偏移则决定远山的起伏。

**轮廓、明暗与笔触。** [PencilArt](https://doi.org/10.1111/cgf.13334) 分别处理彩铅画中的轮廓、色调和纹理。游戏将这三类视觉特征分别交给实时着色器计算。按 **H** 可观察彩铅排线随明暗变化的密度，按 **R** 可在怀士堂同一机位比较原色与彩墨下的檐口轮廓、红棉设色和纸面纹理。

| [原色 · 建筑与树影](demo/art/unity-lit.png) | [彩墨 · 同机位对照](demo/art/unity-ink.png) |
|---|---|
| ![原色场景](demo/art/unity-lit.png) | ![彩墨场景](demo/art/unity-ink.png) |

## 技术架构

Windows 版基于 **Unity 6、URP 17、C# 与 HLSL**。Blender 负责建筑、角色和神兽的网格与关键帧。玩家落笔后，Unity 实时计算笔迹的空间位置、生成网格、判定接触，再由着色器绘出墨色、光照与阴影。

[CombatJourney](code/Assets/RealmOfInk/Combat/Integration/CombatJourney.cs) 管理封面、教学、关卡和结算状态，并以叠加方式加载校园场景 `MainGame`。主线与独立实验复用空间拾取、桥梁生成和通行判定逻辑。重新开始时，程序取消笔迹事件订阅，释放远山网格并卸载上一轮校园场景。

笔迹的空间约束由交互模式决定。架桥模式将屏幕坐标映射到河面，战斗模式根据轨迹闭合程度区分攻击与防御。

![笔迹处理架构。架桥路径生成桥面网格与远山，战斗路径分别执行开放笔迹的扫掠检测和闭合笔迹的防御判定。](docs/art/StrokePipeline.png)

[可编辑架构图（PPTX）](docs/art/StrokePipeline.pptx) · [架桥原图](demo/art/bridge-stroke.jpg) · [攻击原图](demo/art/ink-ribbon.jpg) · [防御原图](demo/art/ink-shield.jpg)

### 手绘桥梁与远山生成

1. **空间拾取。** [拾取组件](code/Assets/RealmOfInk/Spatial/Runtime/SpacePickerComponent.cs)通过视口变换及观察与投影矩阵的逆变换，将屏幕像素还原为世界空间射线。射线与绘画平面的交点确定笔迹在河面上的位置。
2. **曲线重采样。** [河岸采样](code/Assets/RealmOfInk/Spatial/Runtime/CourtyardBridge.cs)支持双向起笔。程序统一采样点顺序，沿过河方向选取 17 个位置，以高斯加权估计横向偏移。端点附近的偏移逐渐收敛，使桥头与金环对齐，同时保留中段的手绘弧度。
3. **网格与碰撞。** [桥梁生成器](code/Assets/RealmOfInk/Geometry/ProceduralBridge.cs)沿弧长重新布点，根据中心线切向展开截面，依次连接桥面、底面和两侧。渲染器与碰撞体共用同一网格。角色向下发射射线，以交点高度确定落脚位置。
4. **远山重建。** 建桥成功后，`StrokeAccepted` 事件将原始轨迹传递给[远山生成器](code/Assets/RealmOfInk/Combat/Integration/SketchLandscape.cs)。生成器将横向偏移映射为山脊高度，重新计算 96 段山体的三角形与顶点法线。

### 笔锋网格与连续碰撞检测

[笔迹识别器](code/Assets/RealmOfInk/Combat/Integration/SigilReader.cs)根据弧长和首尾距离判定闭环。闭合轨迹触发防御，开放轨迹用于生成[墨浪网格](code/Assets/RealmOfInk/Combat/Integration/InkRelief.cs)。程序利用相邻采样点估计切线，依据[模拟笔压](code/Assets/RealmOfInk/Combat/BrushCurve.cs)控制笔锋宽度，并沿运动反方向延伸拖尾。每个采样点生成四个顶点，相邻截面连接为两条连续的三角形带，纹理坐标随弧长变化。

大鹏的翅膀可能在相邻两帧之间穿过墨浪，单独检测帧首与帧尾会遗漏接触。[扫掠检测](code/Assets/RealmOfInk/Combat/StrokeSweep.cs)先扣除目标在当前帧内的位移，再根据相对运动计算各分离轴上的重叠时间区间。所有区间交集的起点即为首次接触时刻。躯干与双翼共用命中位掩码，避免同一滴墨在多个包围盒重叠处重复计入伤害。

[Blender 动作](tools/art/shanhai.py)提供扑击、扫翼和冲撞的关键姿态。[关节动画](code/Assets/RealmOfInk/Combat/Integration/ShanhaiModels.cs)在相邻采样间对旋转四元数做球面插值，再叠加追击轨迹和苍龙 22 节身体的摆动。三场战斗沿用相同的墨伤规则。难度变化来自起手时间、闪避间隔、受击位移和攻击范围，具体数值见[三战对照](docs/SHOWCASE.md#近战与反击)。

### 实时反射与风格化渲染

**平面反射。** [反射相机](code/Assets/RealmOfInk/Combat/Integration/RainMirror.cs)将主相机的观察矩阵与地面镜像变换相乘，以地面作为斜裁剪面。镜像变换会翻转三角形绕序，因此反射绘制同步反转剔除方向。反射纹理宽度取主视口宽度的一半，限制在 320 至 960 像素之间，仅在尺寸变化时重新分配。反射相机排除地面和第一人称手部。按 **F2** 可比较学院雨庭中窗框与地面积水的反射关系。

**场景过渡。** 红棉镇灵兽落败时，[夜景捕获组件](code/Assets/RealmOfInk/Combat/Integration/DawnGlass.cs)将最后一帧雨夜画面映射到 19 × 12 个网格单元，每个单元沿对角线划分为两个三角形。[顶点着色器](code/Assets/RealmOfInk/Combat/Resources/Splinter.shader)驱动 456 个三角形从画面中心向外依次翻转、下落，逐步显露日光下的学院楼。抵达怀士堂后，彩墨沿扩散前沿覆盖原色画面。

**光照与阴影合成。** 在联合光影实验中，[光源深度图](code/Assets/RealmOfInk/Shadow/CustomShadowMap.cs)保存从光源看出去最近的表面。[阴影采样](code/Assets/RealmOfInk/Shadow/Shaders/ShadowSampling.hlsl)将接收点投回光源空间，引入常量偏移和斜率偏移，再对邻域深度比较结果求平均，得到可见度。[Phong 着色器](code/Assets/RealmOfInk/Lighting/Shaders/Phong.shader)用它调制漫反射和镜面反射，保留环境光。当高光峰值位于三角形内部时，Gouraud 着色可能因顶点采样稀疏而低估峰值，Phong 着色则在片元处重新计算光照。

**彩铅与彩墨合成。** [校园材质](code/Assets/RealmOfInk/Combat/Resources/LingnanSurface.shader)以法线变化强调砖墙转角和檐口，叠上斜向线条。[彩铅着色](code/Assets/RealmOfInk/Combat/Pigment.shader)根据法线与深度的屏幕空间变化压暗轮廓，再用亮度控制两组排线，暗部逐渐出现交叉笔触。[彩墨合成](code/Assets/RealmOfInk/NPR/Rendering/InkComposite.shader)从相邻像素的亮度差提取边缘，叠加纸纤维、积墨与晕染，对朱红等颜色单独保留。过渡量控制墨色从画面中心向外扩散的范围。

## 图形学技术与深入探索

六项实验围绕空间定位、几何精度、光照采样、彩墨合成、阴影质量与运动连续性展开。空间与几何实验通过坐标误差和曲线偏差评估重建精度，渲染实验在固定机位下比较像素分布，动画与碰撞实验则记录相邻帧之间的姿态变化和接触时刻。

### 01　空间拾取与投影误差

屏幕像素对应三维空间中的一条射线，射线与目标表面的交点决定落笔位置。透视投影下的视线汇聚于相机位置，正交投影下的视线相互平行。若两种投影都采用相机位置作为射线起点，正交投影下的拾取误差会随像素偏离视口中心而增大。

[RayPicker](code/Assets/RealmOfInk/Spatial/Math/RayPicker.cs) 在同一像素处分别取近、远裁剪面的深度，利用观察投影矩阵的逆矩阵还原两个世界坐标。以近点为射线起点、两点之差为方向，两种投影即可共用求交函数。当射线接近平行于河面时，方向向量与平面法线的点积趋近于零，输入扰动会显著放大。程序在除法运算前检查该点积，并排除位于射线起点后方的交点。

[投影往返实验](code/Assets/RealmOfInk/Tests/EditMode/SpaceCases.cs)保留每个点的深度，在透视与正交投影下各投影 512 个点，再将其还原至世界空间。[Unity EditMode 测试](docs/STATUS.md)记录的最大三维距离误差约为 **0.165 毫米**。这项测试衡量矩阵计算的数值误差。**F3** 空间实验室进一步引入视口变换、鼠标输入与射线求交，可在切换投影后重新拾取同一地面位置。

### 02　曲线采样精度与网格复杂度

[几何实验](docs/GEOMETRY_MODELING.md)分别测量三次 Bézier 曲线和桥梁中心线的离散误差。前者由控制点定义，后者在输入路径上叠加抛物线拱高。设归一化过桥进度为 `t`，最大拱高为 `h`，则各截面的高度增量为 `4ht(1−t)`。两端增量为零，中点达到最大拱高。

桥面、桥底与两个侧面具有不同的法线方向，硬边两侧分别存储顶点。每增加一段，网格增加 8 个顶点和 8 个三角形。实验在 4,097 个相同的参数位置比较参考曲线与离散折线，以下[采样结果](demo/geometry/sampling.csv)中的偏差采用模型单位。

| 分段数 | Bézier 最大偏差 | 直桥中心线最大偏差 | 桥梁顶点 | 桥梁三角形 |
|---:|---:|---:|---:|---:|
| 8 | 0.051166 | 0.028125 | 80 | 68 |
| 16 | 0.012942 | 0.007031 | 144 | 132 |
| 32 | 0.003255 | 0.001758 | 272 | 260 |
| 64 | 0.000816 | 0.000440 | 528 | 516 |
| 128 | 0.000204 | 0.000110 | 1,040 | 1,028 |

分段数从 32 增至 64 时，桥梁三角形数量从 260 增至 516，两条曲线的最大偏差均降至原值的约四分之一。几何实验默认采用 32 段。为抑制急弯内侧的网格折叠，生成器还根据相邻横向向量的变化限制桥宽。[直桥和 S 形桥的 12 组检查](demo/geometry/bridge-audit.csv)涵盖索引、退化面、法线长度与朝向、绕序和 UV 面积。内外侧共用中心线弧长作为纹理坐标，外侧路径较长，因而出现纹理拉伸。**F5** 场景提供木纹与棋盘格对照。

| [桥面线框](demo/geometry/experiments/08-wire.png) | [顶点法线](demo/geometry/experiments/10-normals.png) | [棋盘格检查纹理拉伸](demo/geometry/experiments/11-checker.png) |
|---|---|---|
| ![网格连接](demo/geometry/experiments/08-wire.png) | ![法线方向](demo/geometry/experiments/10-normals.png) | ![纹理坐标](demo/geometry/experiments/11-checker.png) |

### 03　光照插值对高光分布的影响

[Gouraud 和 Phong 两条路径](code/Assets/RealmOfInk/Lighting/Shaders/Phong.shader)调用同一个光照函数。Gouraud 在顶点计算光照，光栅化时对颜色插值。Phong 先插值法线，在每个片元重新归一化后再求光照。镜面反射项中的幂运算具有非线性，因此运算与插值的先后顺序会改变高光分布。联合光影实验中还可以按 **4** 在反射向量与半程向量两种镜面项之间切换，单独考察反射模型对高光的影响。

| [Gouraud · 逐顶点](demo/lighting/gouraud_pervertex.png) | [Phong · 逐片元](demo/lighting/phong_perpixel.png) |
|---|---|
| ![逐顶点计算球面高光](demo/lighting/gouraud_pervertex.png) | ![逐片元计算球面高光](demo/lighting/phong_perpixel.png) |

两张 1920 × 1080 原图中，球面高光的峰值均为 255。实验选取相同的球面区域，左上角为像素 (691, 432)，宽 134 像素、高 75 像素。按 `0.2126R + 0.7152G + 0.0722B` 对 8 位 RGB 计算加权亮度，再统计亮度达到各阈值的像素数。

| 着色方式 | ≥ 180 | ≥ 200 | ≥ 220 | ≥ 240 |
|---|---:|---:|---:|---:|
| Gouraud | 678 | 383 | 229 | 105 |
| Phong | 641 | 452 | 312 | 191 |

在该机位下，亮度达到 180 的像素以 Gouraud 着色较多，达到 240 的像素则以 Phong 着色较多。前者的高光外围覆盖范围更广，后者的高亮核心面积更大。该统计描述最终图像的亮度分布。在 **F4** 光影实验室按 **Y** 载入怀士堂，固定光向后按 **T** 切换着色方式，可进一步比较屋脊高光的宽度与连续性。

### 04　彩墨分层与明暗控制

树冠的密集纹理容易在轮廓增强后形成连续黑线，门窗与柱廊则需要清晰的明暗边界。[材质配置](code/Assets/RealmOfInk/NPR/Scripts/Profiles)将建筑与植被分开处理，在相同光照下分别调节砖墙和树冠的墨色。

[URP Render Graph](code/Assets/RealmOfInk/NPR/Rendering/InkRenderPass.cs) 通过两次绘制完成合成。第一遍以只读方式复用场景深度，将参与水墨效果的物体绘制到独立的 RGBA 纹理，保留原有遮挡关系。第二遍同时读取原色与水墨层，将合成结果写入新的颜色目标。实验场景中，[扩散前沿](code/Assets/RealmOfInk/NPR/Shaders/InkTransition.hlsl)由过渡进度、到起点的距离和边缘宽度决定。主线在此基础上增加了纸纤维、积墨和朱红设色。

[原色](demo/art/unity-lit.png)与[彩墨](demo/art/unity-ink.png)采用相同机位。按前述加权亮度计算，1280 × 800 画面的平均亮度从 **126.33** 升至 **160.85**，标准差从 **57.10** 降至 **45.33**，亮度达到 210 的像素由 80,732 个增至 203,231 个。高亮像素增加与纸面留白相对应，标准差下降表明整体亮度分布更集中。屋檐、窗框与树冠的局部轮廓可通过同机位图像对照检查。两组图像统计均可用 [measure_rendering.py](tools/measure_rendering.py) 复算。

### 05　阴影深度偏移与边缘过滤

阴影贴图的深度比较可能将受光表面误判为遮挡区域，形成自阴影条纹。光影实验固定相机、光照方向与 1024 × 1024 深度图，将斜率偏移设为零。实验以射线与三角形的求交结果确定受光点，再改变常量深度偏移，统计误判数量。

| [偏移 0](demo/shadow/1216/shadow-bias-zero.png) | [偏移 0.001](demo/shadow/1216/shadow-bias-corrected.png) |
|---|---|
| ![零偏移下的地面条纹](demo/shadow/1216/shadow-bias-zero.png) | ![增加偏移后的真实投影](demo/shadow/1216/shadow-bias-corrected.png) |
| 35 个世界坐标测点中误判 14 个 | 同一批测点中误判 0 个 |

第二组测量从相机可见区域选取 20 个点，直接读取接收材质输出的像素。常量偏移从 0 增至 0.001 后，误判点由 7 个降至 0 个。两组测量分别检验深度比较与最终绘制结果。偏移过大可能导致阴影与物体分离，因此光照方向或模型尺度变化后仍需复核接触边缘。

在另一组 **256 × 256** 深度图实验中，沿穿过阴影边界的直线采样。在 65 个测点中，硬阴影、3 × 3 PCF、5 × 5 PCF 分别产生 **0、32、44** 个介于全亮与全暗之间的像素。PCF 先逐点比较深度，再对遮挡结果求平均。增大过滤窗口可平滑阴影边缘，每个片元的采样次数也相应增至 9 次和 25 次。[光影实验记录](demo/shadow/README.md)分别列出 WebGL 深度生成、接收绘制和 CPU 提交耗时。Unity 的 F4 场景可独立开关阴影及采样核。

### 06　关节插值与运动碰撞

**关节旋转。** 偏航角从 350° 变化至 10° 时，最短旋转路径跨越 0°，对应转角为 20°。实验将旋转等分为 60 步，每一步都对相同的前向向量施加旋转，再累加相邻方向之间的夹角。[61 个姿态的原始记录](demo/combat/integration/rotation.csv)显示，欧拉角逐分量插值经过 180°，累计转角为 339.9991°。四元数插值根据点积选择同半球端点，经过 0°，累计转角为 19.9827°。短弧插值可避免神兽关节在相邻关键帧跨越零度时发生大幅反向旋转。

**连续碰撞。** [笔迹扫掠测试](code/Assets/RealmOfInk/Combat/Tests/FlightTests.cs)将六个等距采样点在一个时间步内从深度 −4 移至 +4，目标包围盒位于路径中部。端点检测遗漏全部接触，扫掠检测得到两个命中点。增加一个部分重合的包围盒后，去重结果为三个命中点。该机制使大鹏展翼时的有效受击面积随姿态变化，同时避免翼根与躯干的重叠部分重复计伤。

**击飞与落地。** 测试分别以每秒 30、60、144 步的频率模拟同一次击飞，检查水平位移、最高点和落地后的高度。红棉兽、大鹏、苍龙的水平击退目标依次为 4.8、7.2、9.6 米。测试允许水平位移误差 0.001 米、峰值误差 0.012 米，并要求结束时高度归零。**F9** 场景展示关节插值与碰撞范围，主线可对照红棉兽猛扑、大鹏扫翼和苍龙冲撞的[击退距离](docs/SHOWCASE.md#近战与反击)。

<details>
<summary>复算图像数据与运行项目测试</summary>

在仓库根目录运行以下命令。图像统计读取仓库中的四张 PNG 原图。空间测试直接运行数学内核，Unity 测试覆盖组件和场景。

```powershell
python -m pip install numpy Pillow
python tools/measure_rendering.py
./tools/test-space.ps1
./tools/unity.ps1 -Task EditMode
./tools/unity.ps1 -Task PlayMode
```

</details>

### 六个模块的实机验证

Windows 版提供以下六项实机验证。各实验通过控制模型、视角或输入轨迹，分别检验指定参数对几何形态、像素分布和运动结果的影响。按 **F1** 返回主线。

| 模块与源码 | 实机操作 | 观察与验证 |
|---|---|---|
| 01 [空间计算与相机](code/Assets/RealmOfInk/Spatial/Math) | F3 选点，P 切换透视与正交投影 | 对照射线交点与重投影像素，检查视口边界 |
| 02 [几何生成与建模](code/Assets/RealmOfInk/Geometry) | F5 用 1 至 5 查看图元与曲线，6 载入怀士堂，W / V / N 切换显示 | 从直线、立方体、Bézier 曲线和空间变换，到导入网格的线框、顶点、法线与 UV |
| 03 [光照与着色](code/Assets/RealmOfInk/Lighting) | F4 按 Y 载入怀士堂，T 切换着色，1 至 4 分解光照项 | 比较同一屋脊上逐顶点和逐片元高光的宽度与连续性 |
| 04 [纹理与水墨](code/Assets/RealmOfInk/NPR) | F7 拖动过渡滑块，主线怀士堂按 R | 比较建筑和植被的纹理、边缘与设色 |
| 05 [实时阴影](code/Assets/RealmOfInk/Shadow) | F4 后按 F8 查看深度图，O 开关阴影，P 切换 PCF，方括号调偏移 | 观察阴影边缘、自阴影条纹与接触处分离 |
| 06 [动画与碰撞](code/Assets/RealmOfInk/Combat) | F9 后按 V 切换插值演示，M 定格中点，C 查看碰撞范围 | 对照欧拉角插值与四元数球面插值，检查攻击接触时刻 |

[课程要求与演示对应表](docs/ACCEPTANCE.md#课程矩阵) · [六项实验及各模块开发记录](docs/SHOWCASE.md) · [建筑参考与网格制作](docs/art/VISUAL_UPGRADE.md)

## 设计与迭代

| 阶段 | 设计目标 | 实现与验证 |
|---|---|---|
| 第一阶段 · 空间原型 | 统一屏幕与世界坐标的映射 | 定义相机与拾取接口，在[空间实验室](https://yytbit.github.io/realm-of-ink/space-lab.html)检验投影与反投影误差。 |
| 第二阶段 · 绘画造物 | 保持桥面几何与通行判定一致 | 沿[手绘路径](demo/art/bridge-stroke.jpg)展开截面，为渲染与碰撞生成共用网格。 |
| 第三阶段 · 校园与光影 | 保留地标的建筑特征与材质层次 | 依据照片重建学院楼、北门和怀士堂，在[几何与光影实验](docs/SHOWCASE.md)中检查网格与光照，并对照原色和彩墨画面。 |
| 第四阶段 · 动作与战斗 | 统一笔迹输入与攻防判定 | 集成教学、架桥和三场战斗，实现招式预警、闭环防御、扫掠检测与[受击反馈](demo/art/last-stand.jpg)。 |
| 第五阶段 · 集成与回归 | 验证完整流程与状态重置 | 分层检验空间数学、Unity 编辑器与运行场景。在 Windows 独立构建中验证教学、暂停、落败、重来和通关流程。[实测记录](docs/STATUS.md) |

[Windows 运行与演示](release/README.md) · [工程源码](code) · [实机截图与演示材料](demo/art/README.md)

## 开发

使用 Unity Hub 打开 `code/` 目录。版本、初始化和测试步骤见 [开发环境](docs/ENVIRONMENT.md)。

- [工程架构](docs/ARCHITECTURE.md)与[共享接口](docs/CONTRACTS.md)
- [模块分工与协作](docs/TEAM.md)
- [功能进度](docs/STATUS.md)、[验收](docs/ACCEPTANCE.md)与[空间数学测试](docs/VERIFICATION.md)
- [资源来源](docs/ASSET_LICENSES.md)

主分支为 `main`，各模块在独立分支开发，通过 PR 集成。接口与版本变更共同确认。

网页试玩采用 GitHub Pages 项目部署。构建方式见 [部署说明](docs/DEPLOYMENT.md)。
