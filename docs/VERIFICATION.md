# 工程验证

[Windows 与 Unity 验证记录](STATUS.md) · [实验操作与源码](SHOWCASE.md)

- 用 python tools/verify_repo.py 检查工程目录、程序集依赖和 Unity 元数据。
- 用 python tools/verify_art_assets.py 检查校园网格、北门题字与模型数据。
- 用 tools/test-space.ps1 执行空间变换、拾取与关卡状态测试。
- 用 python tools/measure_rendering.py 复算[光照](../demo/lighting)及[彩墨](../demo/art)对照数据。
- 用 python tools/verify_demo.py 检查本地文档指向的展示资源和项目文件。

渲染与主线验证分别使用 tools/smoke_graphics.ps1 和 tools/smoke_windows.ps1，运行时提供构建好的 Windows 程序。
