# 一起改游戏

第一次用本地仓库，先按 [README](README.md) 安装并启用 Git LFS。只在 GitHub 网页上阅读、评论或审核 PR 无需安装开发工具。

## 开发者怎么提交修改？

以调整 wt 技能为例。先确认当前没有未完成的改动，再从最新的主分支开始。分支名按任务替换，例如 `feature/menu`、`fix/damage` 或 `docs/rules`。

```sh
git switch master
git pull --ff-only
git switch -c balance/wt
```

改动游戏机制时，同步更新对应规则、版本号和更新记录。只改错别字无需新增版本。下面只暂存这次要交的文件，请按实际情况替换。

```sh
git add docs/characters.md docs/update.md
git diff --cached
git commit -m "调整 wt 的技能说明并同步更新记录"
git push -u origin balance/wt
```

1. 打开 [Pull requests](https://github.com/BirthofWinter/Stone/pulls)，点击 **New pull request**。把 **base** 设为 `master`，**compare** 设为自己的分支 `balance/wt`。
2. 看一遍文件差异，点击 **Create pull request**，按照模板填写改动原因、验证结果和希望大家重点看的地方。
3. 在右侧 **Reviewers** 选择一位同学，提交 PR。若需要修改，在原分支改好后重新 `git add`、`git commit`、`git push`，原 PR 会自动更新，无需另开。可以再次请求审核。

## 审核者在哪里操作？

1. 在 [Pull requests](https://github.com/BirthofWinter/Stone/pulls) 打开对应 PR。先看 **Conversation** 里的改动说明，再看 **Checks** 的自动检查结果。
2. 在 **Files changed** 查看文件差异，点击行号旁的 **+** 可以逐行提意见。
3. 点击 **Review changes**，选择 **Comment**（只评论）、**Approve**（同意合并）或 **Request changes**（请作者修改），最后点 **Submit review**。
4. 审核通过后仍需合并。建议等至少一位同学同意、检查通过且讨论解决后，由一名有权限的成员回到 **Conversation**，点击 **Merge pull request** 并确认。是否强制审核取决于仓库分支规则。

## 用团结 Hub 开发

全组统一使用同一版本的团结编辑器。GitHub 托管工程，Git LFS 管理指定资源，无需同步到第二个云仓库。

- **首次建工程只需一人操作**。在团结 Hub 中将位置选为仓库根目录，项目名填 `game`。不要在里面再初始化 Git。提交 `game/Assets/`、`game/Packages/` 和 `game/ProjectSettings/`，包括资源及对应的 `.meta`。
- **其他成员**拉取工程后，按 `game/ProjectSettings/ProjectVersion.txt` 核对编辑器版本，在 Hub 添加包含 Assets 的 `game/` 目录。
- **日常提交**沿用普通 Git 命令。移动资源时请用编辑器保留引用，资源与对应的 `.meta` 一起提交。只提交有权共享的素材。

### 怎么确认大文件正常？

[跟踪规则](.gitattributes) 已配置好，大家无需重复执行 `git lfs track`。`game/Assets/` 下的 FBX、OBJ、BLEND、GLB、PSD、TGA、EXR、WAV、MP4、MOV 走 LFS。脚本、场景、预制体和 `.meta` 由普通 Git 管理。

- 暂存资源后运行 `git lfs ls-files` 核对文件。仓库还没有 LFS 资源时，列表为空是正常的。
- 模型无法导入，或资源文件里只有 `version https://git-lfs.github.com/spec/v1`、`oid` 和 `size` 几行文字时，先关闭编辑器，在仓库根目录运行 `git lfs pull`，成功后再打开工程。下载失败时保留报错并联系仓库维护者，避免把占位文件当成损坏的素材删掉。
- 如果启用 LFS 时提示已有自定义 Git 钩子，先联系维护者确认如何保留原逻辑，避免强制覆盖。

## 自动检查和文档交付

打开以 `master` 为目标的 PR 或向该 PR 追加提交后，Stone CI 会运行回归测试，再检查角色、正式版本记录和模拟对局。检查失败时，在 **Checks** 打开失败步骤，按文件名和报错修正。绿色表示这些检查通过，游戏平衡仍需实测，目前也未编译团结工程。

想在本地复现检查，可用 Node.js 24 在仓库根目录依次运行以下命令，无需安装项目依赖。

```sh
node --test scripts/check.test.mjs
node scripts/check.mjs
```

推送或合并到 `master` 后会重新检查。成功时在 [Actions](https://github.com/BirthofWinter/Stone/actions/workflows/ci.yml) 打开对应运行，从 **Artifacts** 下载 `Stone-rules-提交哈希`，内含 docs 目录顶层 Markdown 文件，保留 14 天。也可选择 master 手动运行。PR 不生成包，工作流不会发布 Release。
