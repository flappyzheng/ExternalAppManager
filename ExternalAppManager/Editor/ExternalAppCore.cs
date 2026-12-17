#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace ExternalAppManager.Editor
{
    /// <summary>
    /// 外部应用数据模型（同时用于 JsonUtility 序列化，字段名即 JSON key）。
    /// </summary>
    [Serializable]
    public class ExternalAppData
    {
        public string Id;          // 唯一标识
        public string DisplayName; // 显示名称
        public string Path;        // 应用路径（文件或文件夹）
        public string Arguments;   // 启动参数（可选）

        public ExternalAppData()
        {
            Id = "";
            DisplayName = "";
            Path = "";
            Arguments = "";
        }

        public ExternalAppData(string id, string displayName, string path, string arguments = "")
        {
            Id = id ?? "";
            DisplayName = displayName ?? "";
            Path = path ?? "";
            Arguments = arguments ?? "";
        }
    }

    [Serializable]
    internal class ExternalAppList
    {
        public List<ExternalAppData> Apps = new List<ExternalAppData>();
    }

    /// <summary>
    /// 外部应用管理核心：数据持久化（EditorPrefs + JSON）、路径校验、启动与定位。
    /// </summary>
    public static class ExternalAppCore
    {
        private const string PrefsKeyPrefix = "ExternalAppManager.Apps.";

        /// <summary>
        /// 按工程隔离存储 key，避免同一台机器上多个 Unity 工程互相覆盖。
        /// </summary>
        private static string GetStorageKey()
        {
            string projectPath = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, ".."));
            unchecked
            {
                uint hash = 2166136261; // FNV-1a，结果稳定，不依赖运行时
                foreach (char c in projectPath.ToLowerInvariant())
                {
                    hash ^= c;
                    hash *= 16777619;
                }
                return PrefsKeyPrefix + hash.ToString("X8");
            }
        }

        public static string GenerateId()
        {
            return Guid.NewGuid().ToString("N");
        }

        /// <summary>
        /// 判断路径是否可用（文件或文件夹都算，支持 macOS 的 .app 包）。
        /// </summary>
        public static bool PathExists(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return false;
            return File.Exists(path) || Directory.Exists(path);
        }

        /// <summary>
        /// 加载应用列表。数据损坏时回退为空列表并告警，不影响工具打开。
        /// </summary>
        public static List<ExternalAppData> LoadAppList()
        {
            try
            {
                string json = EditorPrefs.GetString(GetStorageKey(), "");
                if (string.IsNullOrEmpty(json))
                {
                    return new List<ExternalAppData>();
                }

                var container = JsonUtility.FromJson<ExternalAppList>(json);
                var apps = container != null && container.Apps != null
                    ? container.Apps
                    : new List<ExternalAppData>();

                apps.RemoveAll(a => a == null);
                foreach (var app in apps)
                {
                    if (string.IsNullOrEmpty(app.Id)) app.Id = GenerateId();
                    if (app.DisplayName == null) app.DisplayName = "";
                    if (app.Path == null) app.Path = "";
                    if (app.Arguments == null) app.Arguments = "";
                }
                return apps;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[ExternalAppManager] 加载应用列表失败: {e.Message}");
                return new List<ExternalAppData>();
            }
        }

        /// <summary>
        /// 保存应用列表，返回是否成功。
        /// </summary>
        public static bool SaveAppList(List<ExternalAppData> appList)
        {
            try
            {
                var container = new ExternalAppList
                {
                    Apps = appList ?? new List<ExternalAppData>()
                };
                string json = JsonUtility.ToJson(container, true);
                EditorPrefs.SetString(GetStorageKey(), json);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"[ExternalAppManager] 保存应用列表失败: {e.Message}");
                return false;
            }
        }

        /// <summary>
        /// 启动外部应用。失败时通过 error 返回原因，不弹窗，由界面层决定如何提示。
        /// </summary>
        public static bool TryRunApp(ExternalAppData app, out string error)
        {
            error = null;
            if (app == null || string.IsNullOrWhiteSpace(app.Path))
            {
                error = "未设置应用路径";
                return false;
            }

            if (!PathExists(app.Path))
            {
                error = "路径不存在: " + app.Path;
                return false;
            }

            try
            {
#if UNITY_EDITOR_WIN
                string workingDir;
                if (Directory.Exists(app.Path))
                {
                    workingDir = app.Path;
                }
                else
                {
                    workingDir = System.IO.Path.GetDirectoryName(app.Path);
                }

                var startInfo = new ProcessStartInfo
                {
                    FileName = app.Path,
                    Arguments = app.Arguments ?? "",
                    WorkingDirectory = string.IsNullOrEmpty(workingDir) ? "" : workingDir,
                    UseShellExecute = true // 交给系统 Shell，.bat / .ps1 / .lnk 等都能打开
                };
                Process.Start(startInfo);
#elif UNITY_EDITOR_OSX
                string openArgs = Quote(app.Path);
                if (!string.IsNullOrWhiteSpace(app.Arguments)) openArgs += " " + app.Arguments;
                Process.Start("open", openArgs);
#else
                string openArgs = Quote(app.Path);
                if (!string.IsNullOrWhiteSpace(app.Arguments)) openArgs += " " + app.Arguments;
                Process.Start("xdg-open", openArgs);
#endif
                Debug.Log($"[ExternalAppManager] 已启动应用程序: {app.Path}");
                return true;
            }
            catch (Exception e)
            {
                error = e.Message;
                Debug.LogError($"[ExternalAppManager] 启动应用程序失败: {e.Message}");
                return false;
            }
        }

        /// <summary>
        /// 在系统文件管理器中定位应用。
        /// </summary>
        public static bool RevealInFinder(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return false;

            string target = path;
            if (!PathExists(target))
            {
                target = System.IO.Path.GetDirectoryName(path);
                if (string.IsNullOrEmpty(target) || !Directory.Exists(target)) return false;
            }

            try
            {
                EditorUtility.RevealInFinder(target);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[ExternalAppManager] 无法打开所在目录: {e.Message}");
                return false;
            }
        }

        private static string Quote(string value)
        {
            return "\"" + (value ?? "").Replace("\"", "\\\"") + "\"";
        }
    }
}
#endif
