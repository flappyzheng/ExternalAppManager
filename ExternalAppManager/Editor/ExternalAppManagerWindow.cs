#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ExternalAppManager.Editor
{
    /// <summary>
    /// 外部应用管理器窗口：列表展示、搜索、添加（按钮/拖拽）、运行、排序与删除。
    /// </summary>
    public class ExternalAppManagerWindow : EditorWindow
    {
        private const string WindowTitle = "External App Manager";
        private const string NameControlName = "ExternalAppManager_NewAppName";
        private const float RowLabelWidth = 56f;

        private List<ExternalAppData> _appList = new List<ExternalAppData>();
        private Vector2 _scrollPosition;

        // 添加区域
        private bool _showAddSection;
        private string _newAppPath = "";
        private string _newAppName = "";
        private bool _focusNameField;

        // 搜索与底部状态
        private string _searchText = "";
        private string _statusMessage = "";
        private MessageType _statusType = MessageType.None;

        // 缓存的样式与图标（避免每帧重复创建）
        private bool _stylesReady;
        private GUIStyle _pathStyle;
        private GUIStyle _pathMissingStyle;
        private GUIStyle _statusStyle;
        private Color _baseTextColor;
        private Color _statusErrorColor;
        private Color _statusWarnColor;
        private GUIContent _runIcon;
        private GUIContent _missingIcon;
        private GUIContent _runButtonContent;

        [MenuItem("Tools/External App Manager")]
        public static void ShowWindow()
        {
            var win = GetWindow<ExternalAppManagerWindow>(WindowTitle);
            win.minSize = new Vector2(620, 420);
        }

        private void OnEnable()
        {
            _appList = ExternalAppCore.LoadAppList();
        }

        private void OnGUI()
        {
            EnsureStyles();
            HandleDragAndDrop();

            DrawToolbar();

            if (_showAddSection)
            {
                DrawAddSection();
            }

            DrawAppList();
            DrawStatusBar();

            if (_focusNameField)
            {
                EditorGUI.FocusTextInControl(NameControlName);
                _focusNameField = false;
            }
        }

        private void EnsureStyles()
        {
            if (_stylesReady) return;
            _stylesReady = true;

            bool pro = EditorGUIUtility.isProSkin;

            _pathStyle = new GUIStyle(EditorStyles.label)
            {
                wordWrap = false,
                clipping = TextClipping.Clip,
                richText = false
            };
            _pathMissingStyle = new GUIStyle(_pathStyle);
            _pathMissingStyle.normal.textColor = pro ? new Color(1f, 0.45f, 0.45f) : new Color(0.8f, 0.1f, 0.1f);

            _statusStyle = new GUIStyle(EditorStyles.miniLabel);
            _baseTextColor = _statusStyle.normal.textColor;
            _statusErrorColor = pro ? new Color(1f, 0.45f, 0.45f) : new Color(0.8f, 0.1f, 0.1f);
            _statusWarnColor = pro ? new Color(1f, 0.78f, 0.3f) : new Color(0.6f, 0.4f, 0f);

            var playIcon = EditorGUIUtility.IconContent("PlayButton");
            _runIcon = playIcon ?? new GUIContent("▶");
            var errorIcon = EditorGUIUtility.IconContent("console.erroricon.sml");
            _missingIcon = errorIcon ?? new GUIContent("!");
            _runButtonContent = new GUIContent(" 运行", playIcon != null ? playIcon.image : null, "启动应用");
        }

        private void DrawToolbar()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                GUILayout.Label($"应用 ({_appList.Count})", EditorStyles.miniLabel, GUILayout.Height(16));
                GUILayout.Space(8);

                GUILayout.Label("搜索", EditorStyles.miniLabel, GUILayout.Height(16));
                _searchText = EditorGUILayout.TextField(_searchText, EditorStyles.toolbarTextField, GUILayout.Width(180));
                using (new EditorGUI.DisabledScope(string.IsNullOrEmpty(_searchText)))
                {
                    if (GUILayout.Button("×", EditorStyles.toolbarButton, GUILayout.Width(22)))
                    {
                        _searchText = "";
                        GUI.FocusControl(null);
                    }
                }

                GUILayout.FlexibleSpace();

                if (GUILayout.Button(_showAddSection ? "收起添加" : "＋ 添加应用", EditorStyles.toolbarButton, GUILayout.Width(90)))
                {
                    ToggleAddSection();
                }

                using (new EditorGUI.DisabledScope(_appList.Count == 0))
                {
                    if (GUILayout.Button("清除全部", EditorStyles.toolbarButton, GUILayout.Width(70)))
                    {
                        ConfirmClearAll();
                    }
                }
            }
        }

        private void DrawAddSection()
        {
            GUILayout.Space(6);
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                GUILayout.Label("添加新应用", EditorStyles.boldLabel);
                GUILayout.Space(2);

                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label("文件/程序", GUILayout.Width(64));
                    _newAppPath = EditorGUILayout.TextField(_newAppPath);
                    if (GUILayout.Button("选择文件…", GUILayout.Width(90)))
                    {
                        string picked = EditorUtility.OpenFilePanel("选择要管理的文件", GetInitialDir(_newAppPath), "");
                        if (!string.IsNullOrEmpty(picked))
                        {
                            _newAppPath = picked;
                            if (string.IsNullOrWhiteSpace(_newAppName))
                            {
                                _newAppName = GetDefaultName(picked);
                            }
                            _focusNameField = true;
                        }
                    }
                }

                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label("显示名称", GUILayout.Width(64));
                    GUI.SetNextControlName(NameControlName);
                    _newAppName = EditorGUILayout.TextField(_newAppName);
                    if (GUILayout.Button("添加", GUILayout.Width(90)))
                    {
                        AddNewApp();
                    }
                }

                EditorGUILayout.LabelField(
                    "支持任意文件或文件夹（.exe / .bat / .ps1 / .lnk / .app / 目录），也可以直接把文件拖进窗口。",
                    EditorStyles.miniLabel);
            }
        }

        private void DrawAppList()
        {
            GUILayout.Space(6);

            int pendingDeleteIndex = -1;
            int visibleCount = 0;
            string filter = (_searchText ?? "").Trim();

            using (var scroll = new EditorGUILayout.ScrollViewScope(_scrollPosition))
            {
                _scrollPosition = scroll.scrollPosition;

                if (_appList.Count == 0)
                {
                    DrawEmptyState("还没有添加任何应用", "＋ 添加第一个应用");
                }
                else
                {
                    for (int i = 0; i < _appList.Count; i++)
                    {
                        ExternalAppData app = _appList[i];
                        if (filter.Length > 0 && !MatchesFilter(app, filter)) continue;

                        if (visibleCount > 0) GUILayout.Space(4);
                        visibleCount++;

                        bool deleteRequested;
                        DrawAppItem(i, app, out deleteRequested);
                        if (deleteRequested)
                        {
                            pendingDeleteIndex = i;
                        }
                    }

                    if (visibleCount == 0)
                    {
                        GUILayout.Space(20);
                        EditorGUILayout.LabelField($"没有匹配 \"{filter}\" 的应用", EditorStyles.centeredGreyMiniLabel);
                    }
                }
            }

            // 列表绘制结束后再删除，避免遍历过程中修改集合
            if (pendingDeleteIndex >= 0 && pendingDeleteIndex < _appList.Count)
            {
                string removedName = _appList[pendingDeleteIndex].DisplayName;
                _appList.RemoveAt(pendingDeleteIndex);
                if (Save())
                {
                    SetStatus($"已删除: {removedName}", MessageType.Info);
                }
            }
        }

        private void DrawEmptyState(string title, string buttonText)
        {
            GUILayout.Space(28);
            GUILayout.Label(title, EditorStyles.centeredGreyMiniLabel);
            GUILayout.Space(8);

            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.FlexibleSpace();
                if (GUILayout.Button(buttonText, GUILayout.Width(150), GUILayout.Height(26)))
                {
                    _showAddSection = true;
                    _newAppPath = "";
                    _newAppName = "";
                }
                GUILayout.FlexibleSpace();
            }
        }

        private void DrawAppItem(int index, ExternalAppData app, out bool deleteRequested)
        {
            deleteRequested = false;
            bool exists = ExternalAppCore.PathExists(app.Path);

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                // 第一行：状态图标 + 名称 + 排序/删除
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label(exists ? _runIcon : _missingIcon, GUILayout.Width(20), GUILayout.Height(18));

                    EditorGUI.BeginChangeCheck();
                    string newName = EditorGUILayout.DelayedTextField(app.DisplayName, GUILayout.MinWidth(120));
                    if (EditorGUI.EndChangeCheck())
                    {
                        string trimmed = (newName ?? "").Trim();
                        if (!string.IsNullOrEmpty(trimmed))
                        {
                            app.DisplayName = trimmed;
                            Save();
                        }
                    }

                    GUILayout.FlexibleSpace();

                    using (new EditorGUI.DisabledScope(index == 0))
                    {
                        if (GUILayout.Button("▲", EditorStyles.miniButtonLeft, GUILayout.Width(22)))
                        {
                            SwapApps(index, index - 1);
                        }
                    }
                    using (new EditorGUI.DisabledScope(index == _appList.Count - 1))
                    {
                        if (GUILayout.Button("▼", EditorStyles.miniButtonRight, GUILayout.Width(22)))
                        {
                            SwapApps(index, index + 1);
                        }
                    }

                    if (GUILayout.Button("删除", EditorStyles.miniButton, GUILayout.Width(44)))
                    {
                        if (EditorUtility.DisplayDialog("删除应用", $"确定要删除「{app.DisplayName}」吗？", "删除", "取消"))
                        {
                            deleteRequested = true;
                        }
                    }
                }

                // 第二行：路径 + 浏览 + 打开所在目录
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label("路径", GUILayout.Width(RowLabelWidth));

                    string pathText = string.IsNullOrEmpty(app.Path) ? "未设置" : app.Path;
                    if (!exists && !string.IsNullOrEmpty(app.Path))
                    {
                        pathText += "  （不存在）";
                    }
                    GUILayout.Label(
                        new GUIContent(pathText, string.IsNullOrEmpty(app.Path) ? "未设置路径" : app.Path),
                        exists ? _pathStyle : _pathMissingStyle,
                        GUILayout.Height(18),
                        GUILayout.ExpandWidth(true));

                    if (GUILayout.Button("浏览…", EditorStyles.miniButton, GUILayout.Width(52)))
                    {
                        string picked = EditorUtility.OpenFilePanel(
                            $"选择 {app.DisplayName} 的文件",
                            GetInitialDir(app.Path),
                            "");
                        if (!string.IsNullOrEmpty(picked))
                        {
                            app.Path = picked;
                            Save();
                        }
                    }

                    using (new EditorGUI.DisabledScope(!exists))
                    {
                        if (GUILayout.Button("所在目录", EditorStyles.miniButton, GUILayout.Width(60)))
                        {
                            if (!ExternalAppCore.RevealInFinder(app.Path))
                            {
                                SetStatus("无法打开所在目录", MessageType.Warning);
                            }
                        }
                    }
                }

                // 第三行：启动参数 + 运行
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label("参数", GUILayout.Width(RowLabelWidth));

                    EditorGUI.BeginChangeCheck();
                    string newArgs = EditorGUILayout.DelayedTextField(app.Arguments ?? "");
                    if (EditorGUI.EndChangeCheck())
                    {
                        app.Arguments = newArgs ?? "";
                        Save();
                    }

                    using (new EditorGUI.DisabledScope(!exists))
                    {
                        if (GUILayout.Button(_runButtonContent, GUILayout.Width(80)))
                        {
                            RunApp(app);
                        }
                    }
                }
            }
        }

        private void DrawStatusBar()
        {
            if (string.IsNullOrEmpty(_statusMessage)) return;

            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                if (_statusType == MessageType.Error) _statusStyle.normal.textColor = _statusErrorColor;
                else if (_statusType == MessageType.Warning) _statusStyle.normal.textColor = _statusWarnColor;
                else _statusStyle.normal.textColor = _baseTextColor;

                GUILayout.Label(_statusMessage, _statusStyle, GUILayout.Height(18));
                GUILayout.FlexibleSpace();

                if (GUILayout.Button("×", EditorStyles.toolbarButton, GUILayout.Width(20)))
                {
                    _statusMessage = "";
                }
            }
        }

        private void ToggleAddSection()
        {
            _showAddSection = !_showAddSection;
            _newAppPath = "";
            _newAppName = "";
        }

        private void AddNewApp()
        {
            string path = (_newAppPath ?? "").Trim().Trim('"');
            string name = (_newAppName ?? "").Trim();

            if (string.IsNullOrEmpty(path) || !ExternalAppCore.PathExists(path))
            {
                SetStatus("请先选择有效的文件或文件夹", MessageType.Error);
                return;
            }

            if (string.IsNullOrEmpty(name))
            {
                name = GetDefaultName(path);
            }
            if (string.IsNullOrEmpty(name))
            {
                SetStatus("请输入应用名称", MessageType.Error);
                return;
            }

            if (_appList.Exists(a => IsSamePath(a.Path, path)))
            {
                SetStatus("该文件已经在列表中", MessageType.Warning);
                return;
            }

            _appList.Add(new ExternalAppData(ExternalAppCore.GenerateId(), name, path));
            if (Save())
            {
                SetStatus($"已添加: {name}", MessageType.Info);
                _newAppPath = "";
                _newAppName = "";
                _showAddSection = false;
            }
        }

        private void ConfirmClearAll()
        {
            if (!EditorUtility.DisplayDialog(
                    "清除全部应用",
                    $"确定要删除全部 {_appList.Count} 个应用吗？此操作不可撤销。",
                    "删除",
                    "取消"))
            {
                return;
            }

            _appList.Clear();
            if (Save())
            {
                SetStatus("已清空应用列表", MessageType.Info);
            }
        }

        private void RunApp(ExternalAppData app)
        {
            string error;
            if (ExternalAppCore.TryRunApp(app, out error))
            {
                SetStatus($"已启动: {app.DisplayName}", MessageType.Info);
            }
            else
            {
                SetStatus($"启动失败: {error}", MessageType.Error);
                EditorUtility.DisplayDialog("启动失败", error ?? "无法启动应用程序", "确定");
            }
        }

        private void SwapApps(int a, int b)
        {
            if (a < 0 || b < 0 || a >= _appList.Count || b >= _appList.Count) return;

            ExternalAppData tmp = _appList[a];
            _appList[a] = _appList[b];
            _appList[b] = tmp;
            Save();
        }

        private bool Save()
        {
            if (ExternalAppCore.SaveAppList(_appList))
            {
                return true;
            }

            SetStatus("保存失败，请查看 Console", MessageType.Error);
            return false;
        }

        private void SetStatus(string message, MessageType type)
        {
            _statusMessage = message ?? "";
            _statusType = type;
            Repaint();
        }

        private void HandleDragAndDrop()
        {
            Event evt = Event.current;
            if (evt == null) return;
            if (evt.type != EventType.DragUpdated && evt.type != EventType.DragPerform) return;
            if (!new Rect(0f, 0f, position.width, position.height).Contains(evt.mousePosition)) return;

            string droppedPath = GetFirstDroppedPath();
            if (string.IsNullOrEmpty(droppedPath)) return;

            DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
            if (evt.type != EventType.DragPerform) return;

            DragAndDrop.AcceptDrag();
            _showAddSection = true;
            _newAppPath = droppedPath;
            _newAppName = GetDefaultName(droppedPath);
            _focusNameField = true;
            SetStatus($"已拖入: {Path.GetFileName(droppedPath.TrimEnd('/', '\\'))}，确认名称后点击「添加」", MessageType.Info);
            evt.Use();
        }

        private static string GetFirstDroppedPath()
        {
            string[] paths = DragAndDrop.paths;
            if (paths == null) return null;
            foreach (string path in paths)
            {
                if (!string.IsNullOrEmpty(path) && ExternalAppCore.PathExists(path))
                {
                    return path;
                }
            }
            return null;
        }

        private static bool MatchesFilter(ExternalAppData app, string filter)
        {
            if (app == null) return false;
            if (!string.IsNullOrEmpty(app.DisplayName) &&
                app.DisplayName.IndexOf(filter, System.StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (!string.IsNullOrEmpty(app.Path) &&
                app.Path.IndexOf(filter, System.StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (!string.IsNullOrEmpty(app.Arguments) &&
                app.Arguments.IndexOf(filter, System.StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return false;
        }

        private static string GetDefaultName(string path)
        {
            if (string.IsNullOrEmpty(path)) return "";
            string trimmed = path.TrimEnd('/', '\\');
            string name = Path.GetFileNameWithoutExtension(trimmed);
            if (string.IsNullOrEmpty(name)) name = Path.GetFileName(trimmed);
            return name ?? "";
        }

        private static string GetInitialDir(string path)
        {
            if (string.IsNullOrEmpty(path)) return "";
            string dir = Directory.Exists(path) ? path : Path.GetDirectoryName(path);
            return !string.IsNullOrEmpty(dir) && Directory.Exists(dir) ? dir : "";
        }

        private static bool IsSamePath(string a, string b)
        {
            if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b)) return false;
            return string.Equals(a.TrimEnd('/', '\\'), b.TrimEnd('/', '\\'), System.StringComparison.OrdinalIgnoreCase);
        }
    }
}
#endif
