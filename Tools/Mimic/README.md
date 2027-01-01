# 米米克动画 V0.9.12.1

本项目使用 Assets/Resources/Mimic.bytes 内的 MIM2 动画、分组绑定与模型。贴图为 MimicGel.bytes。七段动作共 507 帧，游戏按行动进度采样，实际时长由 Sequence.cs 控制。体积守恒的挤压和拉伸作用于移动、普攻、受击和待机。Unity 的 FateStone.shader 和对照预览还会按主体宽高比调整下缘曲线，Windows WPF 版使用骨骼变形。

在 Unity 工程根目录执行以下命令。

- python -B Tools/Mimic/bake.py 会重建 25 根骨骼的矩阵，只替换动画区，保留原有网格和绑定。
- python -B Tools/Mimic/preview.py 从当前资源和 LocalBuild/Mimic/Original.bytes 写出 LocalBuild/Mimic/Motion.html。预览演示基础形态及复生形态，水平移动采用示例距离。
- python -B LocalBuild/compile.py 编译 Unity C# 并验证桌面战斗逻辑。
- python -B LocalBuild/desktop.py 生成 Windows 试玩包并运行桌面演示测试。
- python -B Tools/Mimic/check.py 验证姿态衔接、体积、复生可见性，以及 Windows 包与当前资源的一致性。

编译脚本按本机 Unity 2022.3.52f1c1 和 .NET SDK 8.0.307 路径配置。资源迁移时未包含原 Blender 工程。首次移动与着陆的归一化时刻分别为 0.184、0.697，弹跳撞击接触点为 0.53。修改这几处时同步调整 Effects.cs 与 motion.html。
