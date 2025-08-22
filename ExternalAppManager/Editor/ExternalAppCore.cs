# if UNITY_EDITOR
using UnityEditor;
using System.Collections.Generic;
using System.IO;
using System;
using System.Diagnostics;
using System.Runtime.Serialization.Formatters.Binary;
using UnityEngine;
using Debug = UnityEngine.Debug;

/// <summary>
/// 外部应用数据类
/// </summary>
[Serializable]
public class ExternalAppData
{
    public string Identifier; // 唯一标识
    public string DisplayName; // 显示名称
    public string Path; // 应用路径

    public ExternalAppData(string identifier, string displayName, string path)
    {
        Identifier = identifier;
        DisplayName = displayName;
        Path = path;
    }
}

/// <summary>
/// 外部应用管理核心类，处理数据存储和应用运行
/// </summary>
public static class ExternalAppCore
{
    private const string AppListPrefKey = "ExternalAppManager_AppList";

    /// <summary>
    /// 加载应用列表
    /// </summary>
    public static List<ExternalAppData> LoadAppList()
    {
        try
        {
            string data = PlayerPrefs.GetString(AppListPrefKey, "");
            if (string.IsNullOrEmpty(data))
            {
                return new List<ExternalAppData>();
            }

            // 反序列化
            byte[] bytes = Convert.FromBase64String(data);
            using (var memoryStream = new System.IO.MemoryStream(bytes))
            {
                var formatter = new BinaryFormatter();
                return (List<ExternalAppData>)formatter.Deserialize(memoryStream);
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"加载应用列表失败: {e.Message}");
            return new List<ExternalAppData>();
        }
    }

    /// <summary>
    /// 保存应用列表
    /// </summary>
    public static void SaveAppList(List<ExternalAppData> appList)
    {
        try
        {
            // 序列化
            using (var memoryStream = new System.IO.MemoryStream())
            {
                var formatter = new BinaryFormatter();
                formatter.Serialize(memoryStream, appList);
                byte[] bytes = memoryStream.ToArray();
                string data = Convert.ToBase64String(bytes);
                PlayerPrefs.SetString(AppListPrefKey, data);
                PlayerPrefs.Save();
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"保存应用列表失败: {e.Message}");
            EditorUtility.DisplayDialog("错误", $"保存设置失败: {e.Message}", "确定");
        }
    }

    /// <summary>
    /// 运行应用程序
    /// </summary>
    public static void RunApp(string path)
    {
        if (string.IsNullOrEmpty(path) || !File.Exists(path))
        {
            EditorUtility.DisplayDialog("错误", "应用程序路径无效或不存在", "确定");
            return;
        }

        try
        {
#if UNITY_EDITOR_WIN
            var startInfo = new ProcessStartInfo(path);
            string workingDir = Path.GetDirectoryName(path); // 批处理所在目录（关键）
            startInfo.WorkingDirectory = workingDir; // 强制工作目录为批处理所在目录
            Process.Start(startInfo);
#elif UNITY_EDITOR_OSX
            System.Diagnostics.Process.Start("open", $"\"{path}\"");
#else
            System.Diagnostics.Process.Start("xdg-open", $"\"{path}\"");
#endif
            Debug.Log($"已启动应用程序: {path}");
        }
        catch (Exception e)
        {
            Debug.LogError($"启动应用程序失败: {e.Message}");
            EditorUtility.DisplayDialog("启动失败", $"无法启动应用程序: {e.Message}", "确定");
        }
    }

    /// <summary>
    /// 清除所有应用数据
    /// </summary>
    public static void ClearAllData()
    {
        PlayerPrefs.DeleteKey(AppListPrefKey);
        PlayerPrefs.Save();
    }
}

#endif
