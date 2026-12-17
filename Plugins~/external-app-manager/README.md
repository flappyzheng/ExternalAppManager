# External App Manager AI Skills

给 AI 编码助手用的 External App Manager 技能包，让任意 Agent 装上后能直接帮你安装、接入、排错和扩展这个 Unity 编辑器工具。适用于任何支持 `SKILL.md`（Agent Skills）的工具：Claude Code、Codex、Cursor、GitHub Copilot 等。

## 包含的 Skill

| Skill | 作用 |
| --- | --- |
| `external-app-manager` | External App Manager 完整知识：UPM 安装（Git URL / 本地路径 / 拷贝）、菜单与功能、数据存储（EditorPrefs + JSON 按工程隔离）、代码结构与 API、常见问题排查、新增功能的扩展点 |

## 方式一：让 AI 自动安装（推荐）

把下面这句话原样发给任意 AI 助手：

> 按照 https://github.com/flappyzheng/ExternalAppManager/blob/master/Plugins~/external-app-manager/README.md 里的说明，帮我安装 External App Manager 的 AI skill 和 Unity 包。

AI 会自行：拉取 `Plugins~/external-app-manager/skills/external-app-manager/` → 先问你是装到项目级还是用户级 → 删除同名旧版本 → 复制到对应 skills 目录 → 告诉你安装路径和是否需要重启。装好后直接提「External App Manager」或「外部应用管理」就会自动触发。

## 方式二：手动安装

下载仓库 ZIP（Code → Download ZIP）解压，或 sparse checkout 只拿技能目录：

```bash
git clone --depth 1 --filter=blob:none --sparse https://github.com/flappyzheng/ExternalAppManager.git
cd ExternalAppManager
git sparse-checkout set "Plugins~/external-app-manager/skills"
```

把 `Plugins~/external-app-manager/skills/external-app-manager`（整个文件夹）复制到你的工具 skills 目录：

| 工具 | 项目级 | 用户级（所有项目） |
| --- | --- | --- |
| Claude Code | `<项目>/.claude/skills/` | `~/.claude/skills/` |
| Codex | — | `~/.codex/skills/` |
| Cursor | `<项目>/.cursor/skills/` | 同时读取 `~/.claude/skills/`、`~/.codex/skills/` |
| GitHub Copilot | `<项目>/.github/skills/` | `~/.copilot/skills/` |

安装后目录应为 `skills/external-app-manager/SKILL.md`。重启工具生效。

## 更新

重新拉取/下载本仓库 → 删除旧的 `external-app-manager` 文件夹 → 复制新的进去 → 重启工具。

## 装好后怎么用（直接说需求）

- “帮我用 Git URL 把 External App Manager 装到这个 Unity 工程里。”
- “给 External App Manager 加一个功能：支持给每个应用配置环境变量 / 需要管理员权限启动。”
- “点了运行没反应 / 路径标红不存在 / 列表数据丢了，帮我排查。”
- “把应用列表导出成 JSON 文件，方便在团队里共享。”

技能会按 `SKILL.md` 的说明先看工程 `Packages/manifest.json` 当前引用方式，再改代码或排查。

## 本仓库里的 External App Manager 本体

- 包名 `com.flappy.external-app-manager`，命名空间 `ExternalAppManager.Editor`，仅 Editor 程序集；
- UPM 安装：`https://github.com/flappyzheng/ExternalAppManager.git`（可跟 `#v1.1.0` 或 commit hash 锁版本）；
- 使用文档见仓库根目录 `README.md`，变更见 `CHANGELOG.md`。
