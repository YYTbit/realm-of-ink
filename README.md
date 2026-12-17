# 山河入墨 · Realm of Ink

![山河入墨 · 从计算机学院的赛博雨夜到怀士堂的青绿山水](demo/art/title-screen.jpg)

[观看实机录像](demo/CampusJourney.mp4) · [本地运行](#当前版本与操作) · [网页试玩](https://yytbit.github.io/realm-of-ink/) · [技术架构](#技术架构) · [团队实验](#团队的图形学实验) · [六项实机验证](#六个模块的实机验证) · [设计与迭代](#设计与迭代)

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
| [壹 · 计算机学院](demo/art/intro-school.jpg) | 挥墨破开花潮。红棉镇灵兽压低前爪时，向侧面躲开猛扑，趁它落地扬尘时回击。 | 雨水倒映学院楼与霓虹，夜景碎开，日光照进校园。 |
| [贰 · 康乐园河岸](demo/art/intro-river.jpg) | 连起两岸的金环，[一笔画出弯桥](demo/art/bridge-stroke.jpg)。 | 笔迹生成可通行的桥面。 |
| [叁 · 南校园北门](demo/art/intro-peng.jpg) | 拦截羽刃，前冲或后撤避开大鹏扫翼。击退大鹏后直接穿过北门。 | 红墙、绿瓦和木桥在日光下显出原色。 |
| [肆 · 怀士堂](demo/art/intro-dragon.jpg) | 在彩墨画境中对抗苍龙。侧移避开连续冲撞和落雷，趁收势时瞄准龙首。半血后龙息转为落雷。 | 龙归云海后仍可漫步草坪，按 R 对照原色与彩墨。 |

故事取材于[国家超级计算广州中心](https://research.sysu.edu.cn/base/cs)、[中山大学校训](https://www.sysu.edu.cn/xxg/zdjj1.htm)、[北门与珠江](https://www.sysu.edu.cn/news/info/2171/568161.htm)、[马丁堂与怀士堂的演讲](https://xiaobao.sysu.edu.cn/phone/content.aspx?id=5665)和[格兰堂校史馆](https://bwgxsg.sysu.edu.cn/zh-hans/article/350)。2124年的「山河」工程、神笔与数字校园为游戏创作。

## 实机录像

[观看 66 秒 Windows 第一人称实机演示](demo/CampusJourney.mp4) · [录制和取景说明](demo/README.md)

| 时间 | 镜头里的校园 | 观察重点 |
|---|---|---|
| 00:09 至 00:18 | 学院楼前 | 红棉镇灵兽退开，霓虹夜幕碎落。沿楼翼回望白塔，看同一栋楼的光线怎样改变。 |
| 00:21 至 00:24 | 康乐园河岸 | 从第一只金环起笔，观察桥面如何保留手绘弯折。 |
| 00:34 至 00:42 | 南校园北门 | 击退大鹏后环视河岸，镜头回到门额，透过门洞可以看见怀士堂。 |
| 00:49 至 01:06 | 怀士堂前 | 苍龙升空，沿草坪与红棉树环视。镜头停稳后，由彩墨切回原色，再看纸纹和墨色重新铺开。 |

## 当前版本与操作

Windows 版从[计算机学院 · 神笔初醒](demo/art/intro-school.jpg)开始。封面可选择「开始游戏」或「自动演示」。先跟着光点[挥出第一笔](demo/art/practice-stroke.jpg)，再[画圈护体](demo/art/practice-loop.jpg)。练习时神笔自动瞄准，实战中先转头对准目标，再按住左键画。每到表中的新地点，游戏会暂停，点「继续」后开始行动。游玩和自动演示全程使用第一人称。演示逐帧画出略带偏差的长线、回环和弯桥，受击时照常扣血、击飞。

**Windows 本地运行** 完整解压 `RealmOfInk-Windows-x64.zip`，双击 `RealmOfInk.exe`。雨庭开场按 F2 切换实时平面反射，按 F3 进入空间实验室、F4 进入光影实验室，F1 从实验室返回开场。详见[运行与演示说明](release/README.md)。

**Unity** 用 6000.0.65f1 打开 `code`，在 `Assets/RealmOfInk/Combat/CombatJourney.unity` 按 Play。构建从这个场景开始，自动加载 MainGame。F8 可演示主线。

### Windows 操作

| 操作 | 用法 |
|---|---|
| 右下角暂停键 / Esc | 第一人称可直接按鼠标中键，或按 Alt 放开光标后左键点击。[暂停与任务进度](demo/art/unity-pause.jpg)，查看按键、继续游历或确认从头开始。 |
| 鼠标与 WASD | 转头和移动 |
| Shift | 学院和河岸加速跑。主角在地面作战，受击腾空后落回地面。 |
| 左键 | 画线攻击，画圈举盾。约半秒回满墨。墨盾持续 1.25 秒，冷却 2.5 秒。 |
| 右键 | 进入或取消架桥。左键从一个金环画到另一个，桥面随笔迹弯曲。 |
| 落败后 | 画面立即暂停。点击[从头重来](demo/art/defeat.jpg)或按回车，满血返回计算机学院。 |

**每滴墨命中扣 2 点气血。** 墨条回满后，沿笔迹每画过屏幕高度的 10% 增加 1 滴，有效短笔至少 1 滴，单次最多 6 滴。[墨迹](demo/art/ink-ribbon.jpg)连成一笔。程序沿曲线等距取样，擦过目标只计实际命中的部分。三只神兽均为 60 点气血。苍龙降到 30 点后由龙息转为落雷，两阶段伤害算法相同。

**轮廓冲击波** 从右手笔尖飞出。与神兽的来招相撞时，薄墨散开，势均力敌时双方抵消，浓墨破招后继续向前。闭环只用于防御，松笔时展开[墨盾](demo/art/ink-shield.jpg)。冷却期间再次画圈不会发射冲击波。命中建筑时，墨色沿墙面绽开，墙体保持完整。

| [学院雨夜](demo/art/campus-kapok.jpg) | [夜幕破碎](demo/art/campus-dawn.jpg) | [北门日景](demo/art/campus-peng.jpg) | [怀士堂彩墨](demo/art/unity-ink.png) |
|---|---|---|---|
| ![学院霓虹下的红棉镇灵兽](demo/art/campus-kapok.jpg) | ![夜景碎片间露出日光下的学院楼](demo/art/campus-dawn.jpg) | ![日光下的大鹏与北门](demo/art/campus-peng.jpg) | ![苍龙与彩墨怀士堂](demo/art/unity-ink.png) |

[六项图形学演示与代码入口](docs/SHOWCASE.md) · [同机位原色](demo/art/unity-lit.png) · [彩墨](demo/art/unity-ink.png) · [战后漫游](demo/art/unity-after.png)

**浏览器版** [第一人称试玩](https://yytbit.github.io/realm-of-ink/adventure.html?view=first)保留三符印路线。左键依次画 Z、V 和圆，或用 J、K、L 施法。E 交互，R 切换画境，B 绘画，C 打开图志。

## AI 识印与青铜神树

每笔轨迹按弧长重采样为 16 个点。32 个坐标经过 12 个隐藏单元，给出引雷、展翼、补日和其他笔迹的四类分数。浏览器按次序识别符印，阈值为 0.75。Windows 主线直接用笔迹生成冲击波网格，分类结果不限制形状。模型在本地运行，输入留在设备上。[训练代码](site/art/train-sigils.mjs)使用程序生成的变形笔迹，[两端共用权重](code/Assets/RealmOfInk/Combat/Resources/KangyuanSigil.json)。

学院楼取材于[东校园历史照片](https://icdh2016.github.io/ICDH2016/pages/content/uploads/media/programme_book_1129.pdf#page=22)，楼体尺度、背面和未来城市按游戏空间设计。神树三层九枝的造型参考[三星堆一号青铜神树](https://www.chinanews.com/gn/2024/07-23/10255975.shtml)。[国家超级计算广州中心](https://research.sysu.edu.cn/base/cs)与[计算机学院的超算研究](https://cse.sysu.edu.cn/research/team/01)提供了故事背景。

## 图形学与康乐园

在康乐园河岸，试着把桥画得偏左一些。过河时，你得顺着这道弯走，抬头还能在远山上找到这一笔的起伏。到了怀士堂前，停在同一个位置切换画面，看看红砖、树冠和屋檐在彩墨中各自留下了什么。

这两段体验的灵感，来自[中山大学计算机学院高成英老师](https://cse.sysu.edu.cn/teacher/GaoChengying)以第一作者发表的两篇论文。

**从草图到山水。** [SketchyCOCO](https://openaccess.thecvf.com/content_CVPR_2020/papers/Gao_SketchyCOCO_Image_Generation_From_Freehand_Scene_Sketches_CVPR_2020_paper.pdf) 让画者用一张草图安排场景中的物体及其相互关系。在三维校园里，我们也想让玩家决定画面中景物的形状。桥的两端接在岸边的金环上，中间怎么走，由你下笔时的转折决定。我们保留了笔迹中幅度较大的弯折，把手抖带来的细小波动滤掉，让每个人都能认出自己画的桥。

**从彩铅到彩墨。** [PencilArt](https://doi.org/10.1111/cgf.13334) 把照片转成彩铅画，分别处理轮廓、明暗和笔触纹理。沿着这个思路，我们在 Unity 里做了两种可以现场比较的画法。按 **H** 看彩铅排线，留意屋檐和窗框的轮廓。按 **R** 切换怀士堂的原色与彩墨，观察纸纹铺开时，山墙的边线和红棉的颜色怎样保留下来。

| [原色 · 建筑与树影](demo/art/unity-lit.png) | [彩墨 · 同机位对照](demo/art/unity-ink.png) |
|---|---|
| ![原色场景](demo/art/unity-lit.png) | ![彩墨场景](demo/art/unity-ink.png) |

## 技术架构

Windows 版基于 **Unity 6、URP 17、C# 与 HLSL**。Blender 负责建筑、角色和神兽的网格与关键帧。玩家落笔后，Unity 实时计算笔迹的空间位置、生成网格、判定接触，再由着色器绘出墨色、光照与阴影。

[CombatJourney](code/Assets/RealmOfInk/Combat/Integration/CombatJourney.cs) 管理封面、试笔、关卡和结算，以叠加方式加载校园场景 `MainGame`。这样，校园的拾取、架桥与通行逻辑既能供主线调用，也能在独立场景里调试。重来时，程序解除笔迹事件订阅，释放远山网格并卸载旧校园，重新从学院开始。

同样一次拖动，架桥时要把笔迹固定在河面上，战斗时要让墨浪沿视线飞出去。两条路径在输入之后分开，各自保留需要的坐标和碰撞信息。

```mermaid
flowchart LR
    A[屏幕笔迹] -->|架桥| B[射线与河面求交]
    B --> C[两岸吸附与曲线重采样]
    C --> D[桥面网格与碰撞体]
    B -->|建桥成功后取原笔迹| E[山脊高度与法线]
    A -->|战斗| F[曲线拟合与闭环判断]
    F -->|闭环| G[墨盾]
    F -->|开放| H[笔锋与拖尾网格]
    H --> I[沿弧长取样与扫掠检测]
```

### 一笔如何变成一座能走的桥

1. **从屏幕找到河面。** [空间拾取](code/Assets/RealmOfInk/Spatial/Runtime/SpacePickerComponent.cs)通过视口、观察矩阵和投影矩阵，将鼠标像素反投影成世界空间射线，再求射线与绘画平面的交点。换一个观察角度，玩家仍能画到同一处河岸。
2. **让桥头接稳两岸。** [河岸采样](code/Assets/RealmOfInk/Spatial/Runtime/CourtyardBridge.cs)允许从任意一岸起笔。程序统一点序，沿过河方向取 17 个位置，用高斯权重估计各处的横向偏移。靠近金环时偏移逐渐收敛，桥头正对岸边，中段保留手绘弧度。
3. **让脚下的路贴合桥面。** [桥梁网格](code/Assets/RealmOfInk/Geometry/ProceduralBridge.cs)沿弧长重新布点，根据中心线切向展开截面，连接桥面、底面和两侧。渲染器与碰撞体共用这份网格。角色向下发射射线读取实际高度，走出桥边也就失去了支撑。
4. **把同一笔送到远景。** 建桥成功时，`StrokeAccepted` 事件把原始轨迹交给[远山生成器](code/Assets/RealmOfInk/Combat/Integration/SketchLandscape.cs)。它把横向偏移转成山脊高度，在 96 段山体上重建三角形和法线。远山保留这一笔的起伏，桥面则优先保证通行。

| [河岸 · 落笔](demo/art/bridge-stroke.jpg) | [进攻 · 连续笔锋](demo/art/ink-ribbon.jpg) | [防御 · 闭环成盾](demo/art/ink-shield.jpg) |
|---|---|---|
| ![连接两岸的手绘曲线](demo/art/bridge-stroke.jpg) | ![沿曲线展开的墨浪](demo/art/ink-ribbon.jpg) | ![闭环展开墨盾](demo/art/ink-shield.jpg) |

### 连续的笔锋如何命中移动的神兽

[笔迹处理](code/Assets/RealmOfInk/Combat/Integration/SigilReader.cs)根据弧长和首尾距离识别闭环。画圈时，笔迹展开成盾。开放曲线则送进[墨浪网格](code/Assets/RealmOfInk/Combat/Integration/InkRelief.cs)。沿曲线取相邻方向估计切线，在切线两侧按[模拟笔压](code/Assets/RealmOfInk/Combat/BrushCurve.cs)展开笔锋，再向后拉出拖尾。每个采样点产生四个顶点，相邻截面连成两条连续的三角形带。笔锋宽度和纹理坐标随弧长变化，起笔、行笔和收笔各有形态。

画面上是一整笔，伤害沿这条曲线分布。假设大鹏在两帧之间掠过墨浪，单看帧首和帧尾，翅膀都可能在墨浪外。[扫掠检测](code/Assets/RealmOfInk/Combat/StrokeSweep.cs)先扣除目标在这一帧的位移，求出相对运动，再计算各分离轴上可能相交的时间区间。各区间有公共部分时，最早时刻就是接触时间。躯干和双翼共用一份命中位掩码，同一滴墨穿过两个重叠区域也只计一次。

[Blender 动作](tools/art/shanhai.py)提供扑击、扫翼和冲撞的关键姿态。[关节动画](code/Assets/RealmOfInk/Combat/Integration/ShanhaiModels.cs)在相邻采样间对旋转四元数做球面插值，再叠加追击轨迹和苍龙 22 节身体的摆动。三场战斗沿用相同的墨伤规则。难度变化来自起手时间、闪避间隔、受击位移和攻击范围，具体数值见[三战对照](docs/SHOWCASE.md#近战与反击)。

### 从雨庭倒影到怀士堂彩墨

**雨庭的第二台相机。** 站在学院门口横移，倒影中的窗框会跟着视点移动。[反射相机](code/Assets/RealmOfInk/Combat/Integration/RainMirror.cs)把主相机的观察矩阵与地面镜像变换相乘，以地面作为斜裁剪面。镜像会翻转三角形绕序，绘制倒影时需要同步反转剔除方向。反射贴图按主视口的一半宽度分配，限制在 320 至 960 像素，尺寸变化时才重新分配。地面和第一人称手部暂时隐藏，反射贴图绘制完成后恢复。按 **F2** 可以在原地比较开关效果。

**从霓虹到日光。** 红棉镇灵兽落败时，留意碎片后的白色塔楼。它和雨夜里的是同一栋学院楼。[夜景捕获](code/Assets/RealmOfInk/Combat/Integration/DawnGlass.cs)将相机的最后一帧铺在 19 × 12 个网格单元上，每格沿一条对角线切开。[顶点着色器](code/Assets/RealmOfInk/Combat/Resources/Splinter.shader)让 456 块三角形从画面中心向外依次翻转、抛落，露出日光下的校园。穿过北门抵达怀士堂，色彩再随墨迹向四周晕开。

**屋脊的高光和落在墙上的阴影。** 在联合光影实验中，[光源深度图](code/Assets/RealmOfInk/Shadow/CustomShadowMap.cs)保存从光源看出去最近的表面。[阴影采样](code/Assets/RealmOfInk/Shadow/Shaders/ShadowSampling.hlsl)将接收点投回光源空间，引入常量偏移和斜率偏移，再对邻域深度比较结果求平均，得到可见度。我们的 [Phong 着色器](code/Assets/RealmOfInk/Lighting/Shaders/Phong.shader)用它调制漫反射和镜面反射，保留环境光。固定光源切换 Gouraud 与 Phong 着色，可以看到细窄的高光在逐顶点计算时容易落到顶点之间，逐片元计算则能在三角形内部捕捉到它。

**纸面上的层次。** [校园材质](code/Assets/RealmOfInk/Combat/Resources/LingnanSurface.shader)以法线变化强调砖墙转角和檐口，叠上斜向线条。 [彩铅着色](code/Assets/RealmOfInk/Combat/Pigment.shader)根据法线与深度的屏幕空间变化压暗轮廓，再用亮度控制两组排线，暗部逐渐出现交叉笔触。[彩墨合成](code/Assets/RealmOfInk/NPR/Rendering/InkComposite.shader)从相邻像素的亮度差提取边缘，叠加纸纤维、积墨与晕染，对朱红等颜色单独保留。过渡量控制墨色从画面中心向外扩散的范围。

### 团队的图形学实验

玩家画完一笔，看到的是桥、墨浪和神兽的反应。我们在开发中反复追问几个更具体的问题。桥偏了一点，误差出在投影还是曲线采样？屋檐上的高光断了，应该加密网格还是改变光照的计算位置？一只翅膀在两帧之间穿过笔锋，该算几次命中？我们把这些问题拆到六个可单独操作的实验场景里，再带回同一条校园路线验证。

#### 01　从屏幕回到河岸

屏幕上的一个像素可以对应整条射线上的点。画笔究竟落在哪儿，还取决于它和哪一个表面相交。透视投影让不同像素的视线汇聚到相机位置，正交投影下各条视线互相平行。如果总把相机位置当作射线起点，正交模式下靠近屏幕边缘的笔迹就会偏离目标。

[RayPicker](code/Assets/RealmOfInk/Spatial/Math/RayPicker.cs) 对同一个像素分别取近、远裁剪面的深度，用投影矩阵与观察矩阵乘积的逆矩阵还原两个世界坐标。以近点为起点、两点之差为方向，就能用同一个求交函数处理两种相机。射线几乎平行于河面时，分母趋近于零，微小的输入变化会把交点推到很远。程序在求商前检查这一条件，并剔除射线背后的交点。

我们把验证拆成两步。先在[投影往返实验](code/Assets/RealmOfInk/Tests/EditMode/SpaceCases.cs)中保留深度，透视和正交各投影 512 个点，再还原到世界空间。本次 [Unity EditMode 测试](docs/STATUS.md)中最大的三维距离误差约为 **0.165 毫米**。再按 **F3**，在实验场景用鼠标点地面，切换投影后重新拾取。前一项隔离矩阵运算的误差，后一项把视口、鼠标坐标和射线求交一起纳入检查。

#### 02　把三角形用在能看出差别的地方

桥头必须接稳，桥身要留下手绘的弧度。我们在[几何实验](docs/GEOMETRY_MODELING.md)里分别测试三次 Bézier 曲线和桥梁中心线。前者由控制点定义，后者在手绘路径上叠加抛物线拱高。把过桥进度记为 `t`，拱高记为 `h`，每个截面的高度增量为 `4ht(1−t)`。两端增量恰好为零，中点达到指定拱高。

桥面、桥底和两个侧面需要各自的法线，硬边上的顶点因此分开存储。每加一段就增加 8 个顶点和 8 个三角形。我们在 4,097 个相同参数位置比较参考曲线与离散折线，得到以下[采样记录](demo/geometry/sampling.csv)，偏差单位为模型单位。

| 分段数 | Bézier 最大偏差 | 直桥中心线最大偏差 | 桥梁顶点 | 桥梁三角形 |
|---:|---:|---:|---:|---:|
| 8 | 0.051166 | 0.028125 | 80 | 68 |
| 16 | 0.012942 | 0.007031 | 144 | 132 |
| 32 | 0.003255 | 0.001758 | 272 | 260 |
| 64 | 0.000816 | 0.000440 | 528 | 516 |
| 128 | 0.000204 | 0.000110 | 1,040 | 1,028 |

从 32 段加到 64 段，桥梁面数接近翻倍，最大偏差降到约四分之一。几何实验默认取 32 段。遇到急弯，单纯增加截面仍可能让内侧桥沿折回去，所以生成器还根据相邻横向向量的变化限制桥宽。[直桥和 S 形桥的 12 组检查](demo/geometry/bridge-audit.csv)分别验证索引、退化面、法线长度与朝向、绕序和 UV 面积。按 **F5** 查看木纹时，还能看到另一层取舍。内外侧共用中心线里程，外侧实际路程更长，纹理会随之拉伸。

| [桥面线框](demo/geometry/experiments/08-wire.png) | [顶点法线](demo/geometry/experiments/10-normals.png) | [棋盘格检查纹理拉伸](demo/geometry/experiments/11-checker.png) |
|---|---|---|
| ![网格连接](demo/geometry/experiments/08-wire.png) | ![法线方向](demo/geometry/experiments/10-normals.png) | ![纹理坐标](demo/geometry/experiments/11-checker.png) |

#### 03　同一盏灯下，高光为什么会变形

我们让 [Gouraud 和 Phong 两条路径](code/Assets/RealmOfInk/Lighting/Shaders/Phong.shader)调用同一个光照函数。Gouraud 在顶点求出颜色，光栅化时插值颜色。Phong 先插值法线，在每个片元重新归一化后再求光照。镜面项包含幂运算，先插值再求幂与先求幂再插值会给出不同的结果。联合光影实验中还可以按 **4** 在反射向量与半程向量两种镜面项之间切换，单独考察反射模型对高光的影响。

| [Gouraud · 逐顶点](demo/lighting/gouraud_pervertex.png) | [Phong · 逐片元](demo/lighting/phong_perpixel.png) |
|---|---|
| ![逐顶点计算球面高光](demo/lighting/gouraud_pervertex.png) | ![逐片元计算球面高光](demo/lighting/phong_perpixel.png) |

两张 1920 × 1080 原图中，球面高光的峰值都达到 255。为看清形状的变化，我们取相同的球面区域，左上角为像素 (691, 432)，宽 134、高 75。对 8 位 RGB 按 `0.2126R + 0.7152G + 0.0722B` 计算图像亮度，统计达到各阈值的像素数。

| 着色方式 | ≥ 180 | ≥ 200 | ≥ 220 | ≥ 240 |
|---|---:|---:|---:|---:|
| Gouraud | 678 | 383 | 229 | 105 |
| Phong | 641 | 452 | 312 | 191 |

阈值从 180 提到 240，两条路径的像素数排序发生反转。这个机位下，逐顶点路径把较弱的高光铺得更开，逐片元路径保留了更大的一片亮核。回到怀士堂，固定光向，按 **T** 切换着色，沿屋脊观察同一现象。以上读数取自保存的图像，反映最终画面中的明暗分布。

#### 04　让墨色铺开，同时保留建筑的层次

我们把建筑和植被分开调色。远处的树冠需要保留成片的色块，门窗和柱廊需要清楚的明暗交界。若对所有像素一律加强轮廓，树叶之间细小的亮度差也会被描成密集黑线。[材质配置](code/Assets/RealmOfInk/NPR/Scripts/Profiles)分别控制两类物体的墨色，怀士堂的砖墙和树冠可以在相同光线下独立调整。

[URP Render Graph](code/Assets/RealmOfInk/NPR/Rendering/InkRenderPass.cs) 将这一步拆成两次绘制。第一次只读场景深度，在独立的 RGBA 纹理中绘制参与水墨效果的物体，借用原来的遮挡关系。第二次同时读取原色与水墨层，写入新的颜色目标。实验场景中，[扩散前沿](code/Assets/RealmOfInk/NPR/Shaders/InkTransition.hlsl)由过渡进度、到起点的距离和边缘宽度决定。主线在此基础上增加了纸纤维、积墨和朱红设色。

[原色](demo/art/unity-lit.png)与[彩墨](demo/art/unity-ink.png)取自同一帧相机。沿用上面的亮度定义，1280 × 800 画面的平均亮度从 **126.33** 升至 **160.85**，标准差从 **57.10** 降至 **45.33**，亮度达到 210 的像素由 80,732 个增至 203,231 个。这组数字描述了纸面留白增加、整体明暗收拢的程度。局部细节可以沿屋檐、窗框和树冠逐处对照。两组图像统计均可用 [measure_rendering.py](tools/measure_rendering.py) 复算。

#### 05　先判断阴影的位置，再处理边缘

如果地面本来能看见光源，深度贴图却把它判成被遮挡，地面就会长出一条条暗纹。我们在光影实验中固定相机、光向和 1024 × 1024 深度图，把斜率偏移设为零，先用射线与三角形求交确定受光点，再单独改变常量深度偏移。

| [偏移 0](demo/shadow/1216/shadow-bias-zero.png) | [偏移 0.001](demo/shadow/1216/shadow-bias-corrected.png) |
|---|---|
| ![零偏移下的地面条纹](demo/shadow/1216/shadow-bias-zero.png) | ![增加偏移后的真实投影](demo/shadow/1216/shadow-bias-corrected.png) |
| 35 个世界坐标测点中误判 14 个 | 同一批测点中误判 0 个 |

我们又从相机实际可见的区域选出 20 个点，直接读取接收材质输出的像素，误判从 7 个降至 0 个。两个实验分别检验深度比较和最终绘制。继续加大偏移可能造成阴影脱离物体，所以换一个光向或尺度仍要检查接触边缘。

在另一组 **256 × 256** 深度图实验中，我们让一条采样线穿过阴影边界。65 个测点里，硬阴影、3 × 3 PCF、5 × 5 PCF 分别产生 **0、32、44** 个介于全亮与全暗之间的像素。PCF 先逐点比较深度，再对遮挡结果求平均。扩大窗口使边缘更柔和，也把每个片元的采样次数从 1 次提高到 9 次、25 次。[光影实验记录](demo/shadow/README.md)分别列出 WebGL 深度生成、接收绘制和 CPU 提交耗时。Unity 的 F4 场景可独立开关阴影及采样核。

#### 06　从关节朝向到一次有效命中

**旋转的方向。** 大鹏从正前方转头，偏航角从 350° 变到 10°，实际只需转动 20°。我们把这段旋转等分成 60 步，每一步都让旋转作用在同一个前向向量上，再累加相邻方向之间的夹角。[61 个姿态的原始记录](demo/combat/integration/rotation.csv)显示，直接对欧拉角逐分量插值经过 180°，累计转动 339.9991°。四元数插值先用点积选择同半球的端点，经过 0°，累计转动 19.9827°。这个例子解释了我们为什么在导入神兽关键帧时要关心旋转路径。

**碰撞的时间。** 在[笔迹扫掠测试](code/Assets/RealmOfInk/Combat/Tests/FlightTests.cs)里，六个等距采样点在一步内从深度 −4 移到 +4，目标包围盒位于中间。只看两端会漏掉全部接触。扫掠检测找到两个命中点，再叠加一个部分重合的包围盒，合并记录后得到三个不同的命中点。这样，大鹏展开双翼会增加可击中的面积，翼根与身体交叠的地方仍按每滴墨 2 点结算。

**击飞与落地。** 我们把同一个击飞动作分别按每秒 30、60、144 步推进，检查水平位移、最高点和落地后的高度。红棉兽、大鹏、苍龙的水平击退目标依次为 4.8、7.2、9.6 米。测试允许水平位移误差 0.001 米、峰值误差 0.012 米，并要求结束时高度归零。现场可以在 **F9** 观察关节插值和碰撞范围，再回到主线比较红棉兽猛扑、大鹏扫翼和苍龙冲撞的[击退距离](docs/SHOWCASE.md#近战与反击)。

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

从 Windows 主线进入实验场景，按 **F1** 返回。每次固定模型和视角，改变一个条件，就能把画面变化追溯到相应的计算步骤。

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

| 阶段 | 设计问题 | 实现与验证 |
|---|---|---|
| 第一阶段 · 空间原型 | 屏幕上的一点如何落在三维校园里？ | 统一坐标、相机和拾取接口，用[空间实验室](https://yytbit.github.io/realm-of-ink/space-lab.html)对照投影与反投影。 |
| 第二阶段 · 绘画造物 | 玩家随手画出的弯线能不能真正走上去？ | 沿手绘曲线展开截面生成桥面，把绘制、网格和通行判定接到同一条[手绘路径](demo/art/bridge-stroke.jpg)上。 |
| 第三阶段 · 校园与光影 | 地标换了光线和画法，哪些细节还能被看见？ | 依据照片重建学院楼、北门和怀士堂，将同一座建筑放进[几何与光影实验](docs/SHOWCASE.md)，再做原色和彩墨对照。 |
| 第四阶段 · 动作与战斗 | 同样一支笔，怎样应对三种不同的进攻？ | 将试笔、架桥和三战串进第一人称主线，加入招式预警、闭环防御、扫掠检测与[受击反馈](demo/art/last-stand.jpg)。 |
| 第五阶段 · 集成与回归 | 解压后的程序能否从封面走到结局，再完整重来？ | 分层检查空间数学、Unity 编辑器与运行场景，独立启动 Windows 程序验证教学、暂停、落败、重来及通关。[查看实测记录](docs/STATUS.md) |

[Windows 运行与演示](release/README.md) · [工程源码](code) · [实机截图与演示材料](demo/art/README.md)

## 开发

使用 Unity Hub 打开 `code/` 目录。版本、初始化和测试步骤见 [开发环境](docs/ENVIRONMENT.md)。

- [工程架构](docs/ARCHITECTURE.md)与[共享接口](docs/CONTRACTS.md)
- [模块分工与协作](docs/TEAM.md)
- [功能进度](docs/STATUS.md)、[验收](docs/ACCEPTANCE.md)与[空间数学测试](docs/VERIFICATION.md)
- [资源来源](docs/ASSET_LICENSES.md)

主分支为 `main`，各模块在独立分支开发，通过 PR 集成。接口与版本变更共同确认。

网页试玩采用 GitHub Pages 项目部署。构建方式见 [部署说明](docs/DEPLOYMENT.md)。
