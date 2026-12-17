# 山河入墨 · 02 建模技术与模型来源

适用版本为 Unity 6000.0.65f1。本文覆盖 Geometry 模块，按“如何生成、如何检查、如何复现”组织。资源归属见[来源台账](ASSET_LICENSES.md#geometry-02)，运行记录见[项目状态](STATUS.md)。

| 要展示的技术 | 在 GeometryLab 中操作 | 已有项目画面 |
|---|---|---|
| 图元、曲线、变换 | Play 后点 Game，按 1，选 Cube 调整 P1、P2 | [图元与曲线](../demo/geometry/primitives.png) |
| 组合建模 | 按 6 查看怀士堂立面，W、V、N 查看网格 | [立面](../demo/art/huaishi-front.png) · [校徽](../demo/art/huaishi-emblem.png) |
| 扫掠建模 | 按 3 查看桥面，再回主线画桥 | [落笔](../demo/art/bridge-stroke.jpg) · [行走](../demo/art/bridge-crossing.png) |
| OBJ 导入与网格查看 | 按 4 看全笔，按 5 看笔箍，W、V、N 切换叠加层 | [实体](../demo/geometry/brush.png) · [线框](../demo/geometry/wire.png) · [法线](../demo/geometry/normals.png) |

场景位于 [GeometryLab.unity](../code/Assets/RealmOfInk/Scenes/GeometryLab.unity)。编辑模式下另可点击 Realm of Ink → Geometry → Sampling Lab 运行[三个定量实验](../code/Assets/RealmOfInk/Geometry/README.md)。实验窗口用固定样本，场景中的鼠标笔迹不会改变实验数据。

## 1　从图元到怀士堂

[GeometryLabDemo](../code/Assets/RealmOfInk/Geometry/GeometryLabDemo.cs) 用 LineRenderer 连接直线端点和三次贝塞尔采样点。曲线位置为 B(t) = (1−t)³P₀ + 3(1−t)²tP₁ + 3(1−t)t²P₂ + t³P₃。曲线以世界坐标绘制，Cube 则基于初始位置、朝向和尺寸更新平移、旋转、缩放。可分别关闭三个开关，观察局部变换与固定世界坐标的区别。

![怀士堂正门](../demo/art/huaishi-front.png)

主线中的怀士堂由 [Blender 脚本](../tools/art/lingnan.py)导出。双山墙、中央门廊与校徽在同一建筑局部坐标系下建模。正门的校徽与石框使用独立几何，圆盘顶点的局部位置映射到校徽纹理。材质与观察机位见[校园地标](art/VISUAL_UPGRADE.md)。

## 2　从笔迹到三维桥梁

[BridgeDrawing](../code/Assets/RealmOfInk/Geometry/BridgeDrawing.cs) 采集实验场景输入。[ProceduralBridge](../code/Assets/RealmOfInk/Geometry/ProceduralBridge.cs) 的 SetStroke 将世界点转换到局部空间，按 XZ 平面距离 0.1 过滤密集点，拒绝少于两点或总长不足 0.75 的笔迹。按累计距离重采样后，用权重 1∶2∶1 平滑四轮，固定首尾落点。手绘路径与 4.1 的三次贝塞尔曲线是两条独立的计算路径。

- **拱形中心线**　对第 i 个截面取 t = i/N，在路径点上增加高度 4ht(1−t)。两端增量为零，中心增量为 h。
- **横截面**　用相邻路径点差估算切向，切向与向上向量叉乘并归一化得到横向。分别向两侧偏移半宽，再向下偏移厚度。急弯处按相邻横向变化限制全桥半宽，减少内侧折返风险。
- **连接与碰撞**　桥面、桥底和两侧各占一条面带。硬边处分开顶点，面带内部共享顶点。连接四边形时拆成两片三角形，另封两端。重算法线、切线和包围盒后，将同一份 Mesh 交给 MeshFilter 和 MeshCollider。
- **木纹与 UV**　U 沿三维中心线累计距离，V 取桥宽或厚度，端面独立展开。[BridgeTimber](../code/Assets/RealmOfInk/Geometry/BridgeTimber.cs) 每周期生成四块木板，默认板宽 0.4。弯道内外侧共用中心线里程，因此外侧格子可能更宽。UV 面积非零仍可能有拉伸。

默认直桥长 10、宽 2.6、厚 0.5、拱高 1.8。每截面 8 个顶点，两端再加 8 个，故 V = 8N + 16。每段四面各两片三角形，两端再加四片，故 F = 8N + 4。32 段得到 272 个顶点、260 个三角形。64 段得到 528 个顶点、516 个三角形，中心线最大偏差从 0.00175786 降至 0.00043952。

[采样实验](../demo/geometry/sampling.csv)按 4097 个同参数位置比较。[网格检测](../demo/geometry/bridge-audit.csv)覆盖直桥和固定 S 形笔迹各六档，索引、退化面、法线长度、法线朝向、绕序、UV 面积六项均通过。该结果仅适用于这批样本，不能据此判断任意笔迹无自交或推断帧率。

## 3　山河笔的旋转建模与 OBJ 导入

![山河笔已有模型预览](../demo/models/brush-study.png)

[生成器](../tools/art/brush_study.py)沿 +Y 布置 27 圈不同半径的剖面，每圈 32 点。笔尖附近增加轻微横向弯曲，笔毫半径叠加周期性起伏。模型高度 0.741 米，笔尖端面位于 Y = 0。每对相邻环连接 32 个四边形，首尾各加一个中心点，用扇形三角面封口。

| 项目 | 计算与核验 |
|---|---|
| 位置 | 27 × 32 + 2 = 866 |
| 三角形 | 26 × 32 × 2 + 2 × 32 = 1,728 |
| 法线 | 将相邻面未归一化的叉积累加后归一化，OBJ 有 866 条 vn |
| UV | 环上 U 从 0 到 1，V 取相对高度，端盖用圆形映射。27 × 33 + 2 × 33 = 957 条 vt |
| 材质 | Bristle、Lacquer、Bronze、Vermilion、Jade 共五种 |

**为什么 Unity 显示 957 个顶点？** OBJ 允许位置、纹理坐标和法线分别索引。环的首尾空间位置重合，但 U 分别取 0 和 1，端盖和侧面也需要不同的 UV。逐面统计文件中的位置/UV/法线索引组合，共 957 种，与已有 Unity 导入记录一致。三角形数仍为 1,728。

### 复现导出与检查

在仓库根目录用 macOS 终端运行。输出到临时目录，保留现有文件。

```bash
out=$(mktemp -d)
python3 tools/art/brush_study.py --segments 32 --length 0.741 --output "$out/brush-study.obj"
for ext in obj mtl; do
  cmp "$out/brush-study.$ext" "demo/models/brush-study.$ext" &&
  cmp "$out/brush-study.$ext" "code/Assets/RealmOfInk/Geometry/Resources/GeometryLab/brush-study.$ext" &&
  echo "$ext 一致"
done
```

生成器检查非退化面、每条无向边出现两次及有向体积为正。本次重导出与[展示副本](../demo/models)和[导入副本](../code/Assets/RealmOfInk/Geometry/Resources/GeometryLab)的 OBJ、MTL 分别逐字节一致。

在 Unity 的 Project 中选中 Geometry/Resources/GeometryLab/brush-study.obj。查看 Model 页的 Scale Factor 为 1、Read/Write 已开启、Normals 为 Import。保留原有 .meta。[BrushViewer](../code/Assets/RealmOfInk/Geometry/BrushViewer.cs) 从 Resources 加载模型，读取 MeshFilter.sharedMesh，以导入材质颜色建立 URP Lit 显示材质。进入 GeometryLab 按 5，核对 957 个渲染顶点、1,728 个三角形、5 个子网格、957 个 UV。左拖旋转、右拖平移、滚轮缩放，按 R 复位。

以上导入结果引用已有 Play 记录。本次重新核查了磁盘文件、导入配置和生成脚本，未重新导入模型或重建庭院。

<a id="hall-detail"></a>
