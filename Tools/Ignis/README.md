# 伊格尼斯 · V0.9.13.2

Initial 初始，Weak 弱化，Normal 普通，Complete 完全。可将 GLB 导入 Blender，切换 Idle、Travel、Attack、Hit、Transform 和 Defeat 动作。每个模型共用 16 个骨位的命名，蛋壳分别跟随头部和底座，未使用的骨位保留。GLB 将发光色合入顶点色，游戏内单独渲染发光层。

动作按原地骨骼导出。战场位移、火焰粒子、变身换模及命中由游戏驱动。离线 Motion.html 使用 WebGL 2 模拟龙息，实战火流会追踪目标，可拖动、滚轮缩放、按空格或左右键。

工具需要本项目 Assets/Resources 下原有的 Ignis.bytes 及 Ignis4 至 Ignis7、Glow4 至 Glow7 贴图。以项目为工作目录，依次运行以下命令。第一步重新生成网格后的权重和动作数据，保留原始几何。其余步骤将预览、模型和压缩包写到 LocalBuild。

    python -B Tools/Ignis/rig.py
    python -B Tools/Ignis/export.py
    python -B Tools/Ignis/check.py

