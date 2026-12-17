# 演示资料

## 从学院雨夜到怀士堂

[主线实机短片](CampusJourney.mp4) · [实机画面](art/README.md) · [图形学技术与深入探索](../README.md#图形学技术与深入探索)

Windows x64，Unity 6000.0.65f1，GeForce RTX 4060 Laptop GPU。源画面 1920 × 1080，随仓库提供 1280 × 720 版本。成片 66.20 秒，H.264 视频与双声道 AAC 音频。镜头始终采用第一人称。片头展示 2.5 秒实机菜单，随后由程序逐帧输入手绘轨迹，三场战斗和架桥走主线逻辑。三战结束时依次剩余 80、48、26 点气血。

在 Windows 游戏目录运行 `./RealmOfInk.exe -stormFilm -screen-fullscreen 0 -screen-width 1920 -screen-height 1080` 启动录制。请先保留上次的原始素材，程序从 0000.jpg 开始写入用户数据目录下的 `Kangleyuan/CampusFilm`。以日志中 `Storm ending Cleared frames=` 后的数字确定本次帧数。该模式按每秒 30 帧的固定时间步采集，音频来自 Unity AudioRenderer。实际渲染耗时随设备而变化。

[录制相机](../code/Assets/RealmOfInk/Combat/Integration/CampusFilm.cs)在战后暂缓自动前进，跟随屋脊看向白塔，在北门抬头看题字，最后在怀士堂前锁定取景，调用游戏的彩墨切换。正常游玩时由玩家控制视角。该次采集共 1,948 帧，剪去近距离遮挡的 37 帧及对应音频，保留完整的战后环视和画风对照。片头与主线合计 1,986 帧。

## 模型与实验资料

[`models/`](models) 提供山河笔样件的 OBJ、材质与离线模型渲染。尺度和网格验证见 [资源来源](../docs/ASSET_LICENSES.md)。
