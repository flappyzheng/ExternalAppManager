---
name: external-app-manager
description: External App Manager 是 Unity 编辑器工具（UPM 包 com.flappy.external-app-manager）：在 Tools → External App Manager 面板集中管理并一键启动任意外部应用/脚本/文件（.exe/.bat/.ps1/.lnk/.app/文件夹），支持自定义名称、启动参数、拖拽添加、搜索过滤、排序、打开所在目录、按工程隔离持久化。只要项目引用了 com.flappy.external-app-manager，或用户提到 External App Manager、外部应用管理器、编辑器里管理/启动外部程序/脚本，或要安装、接入、改界面、加功能、排查数据丢失/启动失败时使用。
---

# External App Manager

Unity 编辑器里的「外部应用启动器」：把常用的 `.exe`、`.bat`、`.ps1`、`.lnk`、`.app`、文档、目录收集到一个窗口里，填个显示名称，点一下「运行」即可启动。纯 Editor 工具，不进入打包产物。

## 1. 核心事实（先记住）

1. **包信息**：包名 `com.flappy.external-app-manager`，程序集 `ExternalAppManager`，根命名空间 `ExternalAppManager.Editor`，`includePlatforms: ["Editor"]`，`autoReferenced: false`。
2. **入口**：菜单 `Tools → External App Manager` → `ExternalAppManagerWindow`（`EditorWindow`）。
3. **两个代码文件**（都在 `ExternalAppManager/Editor/`）：
   - `ExternalAppCore.cs`：`ExternalAppData` 数据模型 + `ExternalAppCore` 静态类（存储、路径校验、启动、定位）；
   - `ExternalAppManagerWindow.cs`：纯 IMGUI 界面（工具栏、添加表单、卡片列表、状态栏、拖拽）。
4. **存储**：`JsonUtility` 序列化 `ExternalAppList` 写入 `EditorPrefs`，key 为 `"ExternalAppManager.Apps." + FNV1a(工程路径小写)`，**按工程隔离**，不用 `PlayerPrefs` / `BinaryFormatter`。
5. **启动**：Windows 用 `ProcessStartInfo { FileName, Arguments, WorkingDirectory = 文件所在目录, UseShellExecute = true }`；macOS/Linux 用 `open` / `xdg-open`。启动失败只返回 error 字符串，由窗口层弹窗提示。
6. **路径有效性**：`ExternalAppCore.PathExists` 同时认 `File.Exists` 和 `Directory.Exists`（兼容文件夹和 `.app`）；路径失效时卡片标红「（不存在）」并禁用运行/所在目录按钮。

## 2. 安装 / 接入

要求 Unity 2020.3+（C# 8+）。以下任选其一：

### 方式一：Git URL（推荐）

`Packages/manifest.json` 的 `dependencies` 加：

```json
"com.flappy.external-app-manager": "https://github.com/flappyzheng/ExternalAppManager.git"
```

可锁版本：`"https://github.com/flappyzheng/ExternalAppManager.git#v1.1.0"`（或 commit hash）。

或在 Unity **Package Manager → + → Add package from git URL…** 填 `https://github.com/flappyzheng/ExternalAppManager.git`。

### 方式二：本地路径

```json
"com.flappy.external-app-manager": "file:../../../ExternalAppManager"
```

（相对 `Packages/` 目录；改了本地代码立刻生效。）

### 方式三：拷进工程

把仓库文件夹复制到 `<Unity工程>/Packages/com.flappy.external-app-manager`（保留全部 `.meta`）。

> 安装/更新后如 `packages-lock.json` 里有旧条目，让 Unity 自动 Resolve 即可；改完 `manifest.json` 若编辑器没反应，点 Package Manager 的 Refresh 或重启 Unity。
> 不需要改任何 asmdef 引用：`MenuItem` 在编辑器程序集编译后自动注册。

## 3. 使用（界面元素对应关系）

- **工具栏**：`应用 (N)` 计数、搜索框（按名称/路径/参数忽略大小写过滤）、`＋ 添加应用`（展开/收起添加表单）、`清除全部`（带确认弹窗）。
- **添加表单**：`文件/程序` 可手填或 `选择文件…`（也可把文件/文件夹**拖进窗口**自动填充）、`显示名称`（留空默认取文件名，不显示扩展名）、`添加`。添加成功自动收起并写状态栏；路径重复会提示「该文件已经在列表中」。
- **应用卡片**（三行）：
  1. 状态图标（正常 PlayButton / 失效红色错误图标）+ 名称 `DelayedTextField` + `▲` `▼` 排序 + `删除`（带确认）；
  2. 路径（只读展示，带 tooltip，失效标红）+ `浏览…` + `所在目录`（`EditorUtility.RevealInFinder`）；
  3. `参数`（`DelayedTextField`，即启动参数）+ `运行`（禁用态当路径失效）。
- **底部状态栏**：最近一次操作结果（Info / Warning / Error 三色），可点 `×` 关闭。

## 4. 常见排查

| 现象 | 原因 / 处理 |
| --- | --- |
| 菜单里没有 `Tools/External App Manager` | 包未加载：检查 `manifest.json` 依赖与 `Packages/` 路径；看 Console 编译错误；确认用的是 Unity 编辑器（不是打包产物）。 |
| 窗口打开但列表为空 | 正常：数据按工程路径哈希存在 `EditorPrefs`，换工程/换机器不会带过去。首次使用需重新添加；检查 Console 是否有 `[ExternalAppManager] 加载应用列表失败`。 |
| 卡片路径标红「不存在」 | 文件被移动/删除；点 `浏览…` 重新指定，或改 `_appList[i].Path` 后 `Save`。 |
| 点运行没反应 / 弹「启动失败」 | 看错误弹窗和 Console `[ExternalAppManager] 启动应用程序失败`：常见于 `.bat` 路径含中文/空格（`UseShellExecute = true` 已走 Shell，一般没问题）、文件无执行权限（Linux/macOS）、或者在 macOS 对 `.app` 用了文件路径（支持目录）。 |
| `.bat/.ps1/.lnk` 启动不了 | 确认 Windows 分支是 `UseShellExecute = true`，不要改成 `false`（`false` 无法通过 Shell 打开脚本/快捷方式）。 |
| 修改名称/参数没保存 | 用的是 `DelayedTextField`，需回车或失焦才触发 `EndChangeCheck`；立刻点 `运行` 不会先保存，先回车/点空白处。 |
| 列表数据「丢失」 | 确认是不是换了工程路径/改了大小写（key 用工程全路径小写哈希）；`EditorPrefs` 在 Windows 注册表 `Unity\UnityEditor\<Company>\<Product>` 下。 |
| 编译报找不到 `ExternalAppManager.Editor` | 程序集 `autoReferenced: false`，其他程序集要用 `ExternalAppCore`/`ExternalAppData` 需在 asmdef `references` 里手动加 `ExternalAppManager`（仅编辑器程序集可引用）。 |

## 5. 扩展点（加功能改哪里）

- **数据加字段**：给 `ExternalAppData` 加 `public` 字段 + 在构造函数/`LoadAppList` 里补默认值（`JsonUtility` 字段名即 JSON key，旧数据缺字段自动用默认值）。
- **启动方式**（如管理员权限、隐藏窗口、环境变量）：改 `ExternalAppCore.TryRunApp`；保持失败走 `out string error` 返回。
- **界面加行/按钮**：`ExternalAppManagerWindow.DrawAppItem`（卡片三行 `HorizontalScope`）；加全局操作放 `DrawToolbar`；新样式放 `EnsureStyles`（避免每帧 `new GUIStyle`）。
- **改持久化位置**：只改 `ExternalAppCore.GetStorageKey` / `LoadAppList` / `SaveAppList`；注意 `EditorWindow` 里所有修改完成后调用私有 `Save()`（内部会失败时写状态栏）。
- **新增右键菜单/快捷键**：给 `DrawAppItem` 行加 `GenericMenu`，或给 `ShowWindow` 的 `[MenuItem]` 加第二参数快捷键（如 `[MenuItem("Tools/External App Manager %#e")]`）。
- **约束**：UI 是纯 IMGUI，**不要把 `_appList.RemoveAt` 放进遍历循环里**（现状是遍历时记 `pendingDeleteIndex`，滚动视图结束后统一删除）；所有布局用 `using (new EditorGUILayout.*Scope())` 包裹，不要抛异常导致 Begin/End 不配对；改动后可用 Unity 2022.3 引用程序集离线编译校验（`csc` + `UnityEditor*.dll` + `UnityEngine*.dll` + `netstandard.dll`，定义 `UNITY_EDITOR;UNITY_EDITOR_WIN`）。
