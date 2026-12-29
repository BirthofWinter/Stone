# 一起改游戏

假设你想改 wt 的技能，先从最新的 master 开一个分支，让大家能在合并前讨论。

```sh
git switch master
git pull --ff-only
git switch -c balance/wt
```

编辑角色文档，按实际生效日期更新版本号和更新记录。只改错别字可以跳过版本更新。下面的文件名按实际改动替换。

```sh
git add docs/characters.md docs/update.md
git diff --cached
git commit -m "调整 wt 的技能说明并同步更新记录"
git push -u origin balance/wt
```

在 [Pull requests](https://github.com/BirthofWinter/Stone/pulls) 点 **New pull request**，目标选 master，来源选 balance/wt。说明改动和验证方法，邀请同学查看。需要修改时，在同一分支继续提交并推送即可。

## 怎么看检查结果？

在 PR 的 **Checks** 查看 Stone CI。红色时打开失败步骤，根据文件名和提示修改。绿色表示数据通过了格式和一致性检查，角色强弱仍需大家结合实测讨论。检查通过、同学确认后再合并。

本地装有 Node.js 20 或更高版本时，可以在仓库根目录运行 `node scripts/check.mjs`，无需安装依赖。只用 GitHub 网页也可以直接看 CI 结果。

## 用团结 Hub 开发

全组统一使用同一版本的团结编辑器。GitHub 托管工程，Git LFS 管理指定资源，无需同步到第二个云仓库。

1. 安装 [Git LFS](https://git-lfs.com/)，运行 `git lfs install`。新成员再执行 `git clone https://github.com/BirthofWinter/Stone.git`。已有本地仓库的同学跳过克隆。
2. 在仓库根目录执行 `git lfs install --local` 和 `git lfs pull`。如果提示已有自定义钩子，先检查内容，保留原逻辑。
3. 首次建工程由一人操作。在团结 Hub 中将位置选为仓库根目录，项目名填 `game`。不要在里面再初始化 Git。提交 `game/Assets/`、`game/Packages/` 和 `game/ProjectSettings/`，包括资源及对应的 `.meta`。
4. 其他成员拉取后，在团结 Hub 添加本地工程，选中包含 Assets 的 `game/`。按 `game/ProjectSettings/ProjectVersion.txt` 核对版本。资源下载失败时先解决 `git lfs pull` 报错，再打开编辑器。

在 `game/Assets/` 下，FBX、OBJ、BLEND、GLB、PSD、TGA、EXR、WAV、MP4、MOV 按扩展名走 LFS，与文件大小无关。脚本、场景、预制体和 .meta 由普通 Git 管理。移动资源时请用编辑器保留引用。暂存后运行 `git lfs ls-files` 核对资源，再正常提交和推送。只提交有权共享的素材。
