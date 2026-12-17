# External App Manager

一个轻量的 Unity 编辑器工具：在编辑器里集中管理、一键启动任意外部应用 / 脚本 / 文件。

例如：一键启动本地服务器脚本（`.bat` / `.ps1`）、常用工具（`.exe`）、项目文档、打包目录、Git 客户端等，不用每次去文件夹里翻。

> **使用 AI 助手开发？** 可以把 [`Plugins~/external-app-manager/README.md`](Plugins~/external-app-manager/README.md) 里的一句话发给任意 Agent（Claude Code / Codex / Cursor / Copilot 等）自动安装 External App Manager skill，随后直接用自然语言让它帮你安装、扩展或排查。

## 功能

- **管理任意文件 / 文件夹**：`.exe`、`.bat`、`.ps1`、`.lnk`、`.app`、文档、目录都可以添加，名称可自定义；
- **一键运行**：支持可选启动参数，Windows 下以文件所在目录为工作目录启动（Shell 启动，脚本类文件也能直接跑）；
- **拖拽添加**：把文件或文件夹直接拖进窗口即可填充添加表单；
- **搜索过滤**：按名称 / 路径 / 参数实时过滤列表；
- **排序与编辑**：`▲` / `▼` 调整顺序，名称、路径、参数随时修改并自动保存；
- **路径状态提示**：文件被移动或删除后，卡片会标红提示「不存在」，并可随时重新「浏览…」指定路径；
- **打开所在目录**：一键在系统文件管理器中定位应用；
- **按工程隔离持久化**：数据以 JSON 存于 `EditorPrefs`（key 按工程路径哈希隔离），不会串工程，也不依赖已废弃的 `BinaryFormatter` / `PlayerPrefs`；
- **仅编辑器编译**：程序集限定 `Editor` 平台，不会进入打包产物。

## 安装

要求 Unity 2020.3 及以上。

### 方式一：UPM Git URL（推荐）

在工程 `Packages/manifest.json` 的 `dependencies` 中加入：

```json
{
  "dependencies": {
    "com.flappy.external-app-manager": "https://github.com/flappyzheng/ExternalAppManager.git"
  }
}
```

也可以直接在 Unity 的 **Package Manager → + → Add package from git URL…** 中填入上面的仓库地址。

### 方式二：本地路径引用

把仓库克隆到工程的上级目录，然后在 `Packages/manifest.json` 中引用：

```json
{
  "dependencies": {
    "com.flappy.external-app-manager": "file:../../../ExternalAppManager"
  }
}
```

### 方式三：拷进工程

把整个仓库文件夹复制为 `<你的 Unity 工程>/Packages/com.flappy.external-app-manager`（保留 `.meta` 文件），Unity 打开工程后会自动加载。

## 使用

1. 菜单栏打开 **Tools → External App Manager**；
2. 点击工具栏 **＋ 添加应用**（或直接把文件拖进窗口）；
3. 选择文件 / 文件夹，填写显示名称（留空会默认用文件名），点击 **添加**；
4. 在列表中点击 **运行** 即可启动；需要时可在「参数」栏填写命令行参数。

## AI 助手安装（Agent Skills）

本仓库内置了给 AI 编码助手用的技能包 [`Plugins~/external-app-manager/`](Plugins~/external-app-manager/README.md)。把下面这句话原样发给任意 AI 助手即可自动安装：

> 按照 https://github.com/flappyzheng/ExternalAppManager/blob/master/Plugins~/external-app-manager/README.md 里的说明，帮我安装 External App Manager 的 AI skill 和 Unity 包。

## 数据存储位置

应用列表按工程独立保存在 `EditorPrefs` 中（Windows 为当前用户注册表 `Unity\UnityEditor\<Company>\<Product>` 下的 `ExternalAppManager.Apps.<工程路径哈希>`），换机器或换工程互不影响。如需清空，使用工具栏的 **清除全部**。

## 目录结构

```
ExternalAppManager/
├── package.json                      # UPM 包清单
├── ExternalAppManager.asmdef         # 编辑器程序集定义（Editor only）
├── README.md
├── CHANGELOG.md
├── LICENSE
├── Plugins~/                        # 给 AI 助手的技能包（~ 结尾，Unity 忽略）
│   └── external-app-manager/
│       ├── README.md                # Agent 自动安装说明
│       └── skills/external-app-manager/SKILL.md
└── ExternalAppManager/
    └── Editor/
        ├── ExternalAppCore.cs        # 数据模型、持久化、启动/定位逻辑
        └── ExternalAppManagerWindow.cs  # EditorWindow 界面
```

## License

[MIT](LICENSE)
