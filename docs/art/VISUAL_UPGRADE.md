# 康园山海视觉升级

## Unity 主线校园

[计算机学院](https://cse.sysu.edu.cn/about/introduction)位于广州校区东校园。游戏将它与南校园北门、康乐园怀士堂接在同一条路线上。建筑立面参考公开照片，楼间距、河道、朝向和通行宽度按三场战斗安排。

| 建筑 | 立面依据 | Windows 程序取景 |
|---|---|---|
| 计算机学院 | [学院网站照片](https://cse.sysu.edu.cn/sites/default/files/20170906100021540.jpg)中的白色塔楼、红砖楼翼、转角玻璃窗与柱廊。入口标识和机柜与雨夜场景一起设计。 | [夜景](../../demo/art/college-night.jpg) · [日景](../../demo/art/college-day.jpg) |
| 南校园北门 | 两排石柱组成五个开间。依据[校方重刻记录](https://www.sysu.edu.cn/news/info/2171/551461.htm)排列正背面题字、纪年与落款。门额大字从右往左读。击退大鹏后，沿桥穿过中央门洞。 | [正面](../../demo/art/north-gate.jpg) · [背面](../../demo/art/north-gate-back.jpg) |
| 怀士堂 | 参照[校方正面照片](https://wgb.sysu.edu.cn/sites/default/files/inline-images/1_10.png)与[节点照片](https://wgb.sysu.edu.cn/sites/default/files/inline-images/2_16.jpg)，重建双山墙、绿瓦、凹廊、拱券、菱形石饰和绿釉竖带。中央拱券内的中山大学校徽采用独立圆盘，贴图坐标由模型局部横纵坐标归一化得到。 | [正面](../../demo/art/huaishi-front.png) · [校徽](../../demo/art/huaishi-emblem.png) |

五个建筑机位由 `tools/smoke_graphics.ps1` 调用同一 Windows 程序生成。取景时暂时隐藏神兽，按机位切换昼夜，随后恢复战斗相机。游玩画面见[第一人称入口](../../demo/art/unity-court.jpg)与[怀士堂战斗](../../demo/art/unity-lit.png)。

### 在 Blender 中重新导出

Unity 直接读取已提交的 `Lingnan.bytes`。重建源模型时，先将 [LXGW WenKai TC Regular](https://raw.githubusercontent.com/google/fonts/590eaaa6aa9447b4b7165d7768511a3ace35af5a/ofl/lxgwwenkaitc/LXGWWenKaiTC-Regular.ttf) 保存为 `artifacts/refs/Wen.ttf`，然后在仓库根目录执行以下命令。脚本检查字体 SHA-256，再将题字转成三角面。北门正面六字参照[中山医学院图集原图](https://zssom.sysu.edu.cn/sites/default/files/inline-images/zssom01.jpg)描出笔形，由 [north_gate.py](../../tools/art/north_gate.py) 提供轮廓，在 Blender 中挤出成形。背面和两侧小字沿用霞鹜文楷。见[实机近景](../../demo/art/north-inscription.jpg)。

```sh
blender -b --factory-startup --python-exit-code 1 --python tools/art/lingnan.py
python tools/verify_art_assets.py
```

可在 `artifacts/foundry/Lingnan.blend` 中单独选择 College、Mark、Gate 和 Hall。导出检查覆盖索引、有限坐标、校名位置、正面六字与背面八字的逐字覆盖、中央通道及双山墙。
