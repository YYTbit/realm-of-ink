# Unity 资源生成工具

此目录保存 Unity 使用的网格、贴图和笔迹识别权重生成源。主线程序见 [Windows 版](../release/README.md)。

在仓库根目录运行以下命令，输出到独立的检查目录。

    npm ci --prefix site
    node site/art/export-models.mjs --output artifacts/art-model-check
    python tools/verify_art_assets.py --reproduce artifacts/art-model-check

[笔迹训练脚本](art/train-sigils.mjs)使用固定随机种子。该脚本直接写入 Unity 工程内的模型权重，重新训练后可用 Git 对照文件差异。
