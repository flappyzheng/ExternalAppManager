#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using System.Collections.Generic;
using System.IO;
using System;

public class ExternalAppManagerWindow : EditorWindow
{
    private List<ExternalAppData> _appList = new List<ExternalAppData>();
    private Vector2 _scrollPosition;
    private bool _showAddAppSection = false;
    private string _newAppCustomName = "";
    private string _currentSelectedPath = "";
    // 用于标记是否需要重新绘制窗口
    private bool _needsRepaint = false;

    [MenuItem("Tools/External App Manager")]
    public static void ShowWindow()
    {
       var win= GetWindow<ExternalAppManagerWindow>("External App Manager");
       win.minSize = new Vector2(600, 400);
    }

    private void OnEnable()
    {
        _appList = ExternalAppCore.LoadAppList();
    }

    private void OnGUI()
    {
        // 确保所有布局操作在try-finally块中，保证End方法能执行
        try
        {
            GUILayout.BeginVertical();
            
            DrawToolbar();
            DrawAppList();
            DrawAddAppSection();
            
            // 如果需要重新绘制，触发窗口重绘
            if (_needsRepaint)
            {
                Repaint();
                _needsRepaint = false;
            }
        }
        finally
        {
            GUILayout.EndVertical(); // 确保最终会关闭最外层布局
        }
    }

    private void DrawToolbar()
    {
        GUILayout.BeginHorizontal(EditorStyles.toolbar);
        try
        {
            GUILayout.Label($"应用总数: {_appList.Count}", EditorStyles.toolbar);
            
            GUILayout.FlexibleSpace();
            
            if (GUILayout.Button(_showAddAppSection ? "隐藏添加" : "添加应用", EditorStyles.toolbarButton))
            {
                _showAddAppSection = !_showAddAppSection;
                _currentSelectedPath = "";
                _newAppCustomName = "";
            }
            
            if (GUILayout.Button("清除所有", EditorStyles.toolbarButton))
            {
                if (EditorUtility.DisplayDialog("确认清除", "确定要删除所有应用吗？", "确认", "取消"))
                {
                    _appList.Clear();
                    ExternalAppCore.SaveAppList(_appList);
                    _needsRepaint = true;
                }
            }
        }
        finally
        {
            GUILayout.EndHorizontal();
        }
    }

    private void DrawAppList()
    {
        GUILayout.Space(10);
        
        if (_appList.Count == 0)
        {
            GUILayout.Label("没有添加任何应用程序", EditorStyles.centeredGreyMiniLabel);
            return;
        }
        
        _scrollPosition = EditorGUILayout.BeginScrollView(_scrollPosition);
        try
        {
            for (int i = 0; i < _appList.Count; i++)
            {
                var app = _appList[i];
                // 使用单独的方法绘制，避免嵌套过深导致的布局问题
                bool wasDeleted = DrawAppItem(app);
                
                // 如果当前项被删除，跳过后续绘制
                if (wasDeleted)
                {
                    // 处理剩余的分隔线
                    if (i < _appList.Count)
                    {
                        EditorGUILayout.Space();
                        if (i < _appList.Count - 1)
                        {
                            EditorGUILayout.LabelField("", GUI.skin.horizontalSlider);
                            EditorGUILayout.Space();
                        }
                    }
                    continue;
                }
                
                EditorGUILayout.Space();
                if (i < _appList.Count - 1)
                {
                    EditorGUILayout.LabelField("", GUI.skin.horizontalSlider);
                    EditorGUILayout.Space();
                }
            }
        }
        finally
        {
            EditorGUILayout.EndScrollView();
        }
    }

    /// <summary>
    /// 绘制应用项，返回是否被删除
    /// </summary>
    private bool DrawAppItem(ExternalAppData app)
    {
        GUILayout.BeginVertical("box");
        try
        {
            // 应用名称（可编辑）
            GUILayout.BeginHorizontal();
            try
            {
                GUILayout.Label("应用名称:", GUILayout.Width(70));
                
                string newName = EditorGUILayout.TextField(app.DisplayName);
                if (newName != app.DisplayName && !string.IsNullOrWhiteSpace(newName))
                {
                    app.DisplayName = newName;
                    ExternalAppCore.SaveAppList(_appList);
                }
                
                GUILayout.FlexibleSpace();
                
                if (GUILayout.Button("删除", EditorStyles.miniButton, GUILayout.Width(60)))
                {
                    if (EditorUtility.DisplayDialog("确认删除", $"确定要删除 {app.DisplayName} 吗?", "删除", "取消"))
                    {
                        _appList.Remove(app);
                        ExternalAppCore.SaveAppList(_appList);
                        _needsRepaint = true;
                        return true; // 标记为已删除
                    }
                }
            }
            finally
            {
                GUILayout.EndHorizontal(); // 确保水平布局关闭
            }
            
            EditorGUILayout.Space();
            
            // 应用路径
            GUILayout.BeginHorizontal();
            try
            {
                GUILayout.Label("应用路径:", GUILayout.Width(70));
                
                string displayPath = app.Path;
                if (displayPath.Length > 50)
                {
                    displayPath = "..." + displayPath.Substring(displayPath.Length - 47);
                }
                
                EditorGUILayout.LabelField(displayPath, EditorStyles.textField);
                
                if (GUILayout.Button("浏览", GUILayout.Width(60)))
                {
                    string newPath = EditorUtility.OpenFilePanel(
                        $"选择 {app.DisplayName} 的文件", 
                        string.IsNullOrEmpty(app.Path) ? "" : Path.GetDirectoryName(app.Path), 
                        ""
                    );
                    
                    if (!string.IsNullOrEmpty(newPath))
                    {
                        app.Path = newPath;
                        ExternalAppCore.SaveAppList(_appList);
                    }
                }
            }
            finally
            {
                GUILayout.EndHorizontal(); // 确保水平布局关闭
            }
            
            EditorGUILayout.Space();
            
            // 操作按钮
            GUILayout.BeginHorizontal();
            try
            {
                GUILayout.FlexibleSpace();
                
                if (GUILayout.Button("运行应用", GUILayout.Width(100)))
                {
                    if (string.IsNullOrEmpty(app.Path) || !File.Exists(app.Path))
                    {
                        EditorUtility.DisplayDialog("错误", "文件路径无效或未设置", "确定");
                        return false;
                    }
                    
                    ExternalAppCore.RunApp(app.Path);
                }
            }
            finally
            {
                GUILayout.EndHorizontal(); // 确保水平布局关闭
            }
        }
        finally
        {
            GUILayout.EndVertical(); // 确保垂直布局关闭
        }
        
        return false; // 未被删除
    }

    private void DrawAddAppSection()
    {
        if (!_showAddAppSection) return;
        
        GUILayout.Space(10);
        GUILayout.BeginVertical("box");
        try
        {
            GUILayout.Label("添加新应用", EditorStyles.boldLabel);
            GUILayout.Space(5);
            
            // 选择文件路径
            GUILayout.BeginHorizontal();
            try
            {
                GUILayout.Label("文件路径:", GUILayout.Width(80));
                
                EditorGUILayout.LabelField(
                    string.IsNullOrEmpty(_currentSelectedPath) ? "未选择文件" : 
                    _currentSelectedPath.Length > 40 ? "..." + _currentSelectedPath.Substring(_currentSelectedPath.Length - 37) : 
                    _currentSelectedPath, 
                    EditorStyles.textField
                );
                
                if (GUILayout.Button("选择文件", GUILayout.Width(80)))
                {
                    string path = EditorUtility.OpenFilePanel(
                        "选择任意文件", 
                        "", 
                        ""
                    );
                    
                    if (!string.IsNullOrEmpty(path) && File.Exists(path))
                    {
                        _currentSelectedPath = path;
                        if (string.IsNullOrEmpty(_newAppCustomName))
                        {
                            _newAppCustomName = Path.GetFileNameWithoutExtension(path);
                        }
                    }
                }
            }
            finally
            {
                GUILayout.EndHorizontal();
            }
            
            // 自定义名称输入
            GUILayout.BeginHorizontal();
            try
            {
                GUILayout.Label("自定义名称:", GUILayout.Width(80));
                
                _newAppCustomName = EditorGUILayout.TextField(_newAppCustomName);
                
                if (GUILayout.Button("添加", GUILayout.Width(80)))
                {
                    AddNewApp();
                }
            }
            finally
            {
                GUILayout.EndHorizontal();
            }
            
            GUILayout.Space(5);
            GUILayout.Label("支持添加任意类型的文件，名称可自定义以便区分", EditorStyles.miniLabel);
        }
        finally
        {
            GUILayout.EndVertical();
        }
    }

    private void AddNewApp()
    {
        if (string.IsNullOrEmpty(_currentSelectedPath) || !File.Exists(_currentSelectedPath))
        {
            EditorUtility.DisplayDialog("错误", "请先选择有效的文件", "确定");
            return;
        }
        
        if (string.IsNullOrWhiteSpace(_newAppCustomName))
        {
            EditorUtility.DisplayDialog("错误", "请输入应用名称", "确定");
            return;
        }
        
        if (_appList.Exists(a => a.Path.Equals(_currentSelectedPath, StringComparison.OrdinalIgnoreCase)))
        {
            EditorUtility.DisplayDialog("提示", "此文件已添加到列表中", "确定");
            return;
        }
        
        try
        {
            string id = GenerateUniqueId(_currentSelectedPath);
            _appList.Add(new ExternalAppData(id, _newAppCustomName, _currentSelectedPath));
            ExternalAppCore.SaveAppList(_appList);
            
            _currentSelectedPath = "";
            _newAppCustomName = "";
            _needsRepaint = true;
            
            EditorUtility.DisplayDialog("成功", $"已添加应用: {_newAppCustomName}", "确定");
        }
        catch (Exception e)
        {
            EditorUtility.DisplayDialog("错误", $"添加应用失败: {e.Message}", "确定");
        }
    }

    private string GenerateUniqueId(string path)
    {
        int hash = path.ToLower().GetHashCode();
        return "app_" + hash.ToString("X").Replace("-", "");
    }
}
#endif
