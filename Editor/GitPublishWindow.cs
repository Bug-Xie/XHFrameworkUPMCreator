using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace XFramework.UPMCreator.Editor
{
    /// <summary>
    /// Git 发布辅助窗口
    /// 帮助用户将 UPM 包发布到 Git 仓库并管理版本
    /// </summary>
    public class GitPublishWindow : EditorWindow
    {
        private string _packagePath = "";
        private string _gitRemoteUrl = "";
        private string _version = "1.0.0";
        private string _commitMessage = "";
        private bool _isNewRepo = true;
        private Vector2 _scrollPosition;
        private string _generatedCommands = "";

        // 样式
        private GUIStyle _headerStyle;
        private GUIStyle _boxStyle;
        private GUIStyle _commandStyle;
        private bool _stylesInitialized;

        [MenuItem("Tools/XFramework/Git Publish Helper", false, 101)]
        public static void ShowWindow()
        {
            var window = GetWindow<GitPublishWindow>();
            window.titleContent = new GUIContent("Git Publish", EditorGUIUtility.IconContent("d_UnityEditor.VersionControl").image);
            window.minSize = new Vector2(550, 500);
            window.Show();
        }

        /// <summary>
        /// 从 UPM Creator 窗口打开并预填充信息
        /// </summary>
        public static void ShowWithPackage(string packagePath, string version)
        {
            var window = GetWindow<GitPublishWindow>();
            window._packagePath = packagePath;
            window._version = version;
            window._isNewRepo = !Directory.Exists(Path.Combine(packagePath, ".git"));
            window.GenerateCommands();
            window.Show();
        }

        private void InitStyles()
        {
            if (_stylesInitialized) return;

            _headerStyle = new GUIStyle(EditorStyles.boldLabel)
            {
                fontSize = 14,
                margin = new RectOffset(0, 0, 10, 5)
            };

            _boxStyle = new GUIStyle("box")
            {
                padding = new RectOffset(10, 10, 10, 10),
                margin = new RectOffset(0, 0, 5, 5)
            };

            _commandStyle = new GUIStyle(EditorStyles.textArea)
            {
                fontStyle = FontStyle.Normal,
                wordWrap = true,
                richText = false
            };

            _stylesInitialized = true;
        }

        private void OnGUI()
        {
            InitStyles();

            _scrollPosition = EditorGUILayout.BeginScrollView(_scrollPosition);

            DrawHeader();
            DrawPackageSettings();
            DrawGitSettings();
            DrawGeneratedCommands();
            DrawManifestExample();
            DrawVersioningGuide();

            EditorGUILayout.EndScrollView();
        }

        private void DrawHeader()
        {
            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("Git 发布辅助工具", _headerStyle);
            EditorGUILayout.HelpBox(
                "帮助你将 UPM 包发布到 Git 仓库（码云/GitHub）并管理版本。\n" +
                "通过 Git Tag 实现版本控制，在 manifest.json 中可以指定不同版本。",
                MessageType.Info);
            EditorGUILayout.Space(5);
        }

        private void DrawPackageSettings()
        {
            EditorGUILayout.LabelField("包设置", _headerStyle);
            EditorGUILayout.BeginVertical(_boxStyle);

            // 包路径
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PrefixLabel("UPM 包路径");
            _packagePath = EditorGUILayout.TextField(_packagePath);
            if (GUILayout.Button("浏览", GUILayout.Width(60)))
            {
                var path = EditorUtility.OpenFolderPanel("选择 UPM 包文件夹", "", "");
                if (!string.IsNullOrEmpty(path))
                {
                    _packagePath = path;
                    LoadPackageInfo();
                }
            }
            EditorGUILayout.EndHorizontal();

            // 版本号
            EditorGUILayout.BeginHorizontal();
            _version = EditorGUILayout.TextField("版本号", _version);
            if (GUILayout.Button("v+", GUILayout.Width(30)))
            {
                _version = IncrementVersion(_version, 2); // patch
            }
            if (GUILayout.Button("m+", GUILayout.Width(30)))
            {
                _version = IncrementVersion(_version, 1); // minor
            }
            if (GUILayout.Button("M+", GUILayout.Width(30)))
            {
                _version = IncrementVersion(_version, 0); // major
            }
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.HelpBox("v+: 补丁版本 | m+: 次版本 | M+: 主版本", MessageType.None);

            // 提交信息
            _commitMessage = EditorGUILayout.TextField("提交信息",
                string.IsNullOrEmpty(_commitMessage) ? $"v{_version}: Update package" : _commitMessage);

            EditorGUILayout.EndVertical();
        }

        private void DrawGitSettings()
        {
            EditorGUILayout.LabelField("Git 设置", _headerStyle);
            EditorGUILayout.BeginVertical(_boxStyle);

            _isNewRepo = EditorGUILayout.Toggle("新建仓库", _isNewRepo);

            _gitRemoteUrl = EditorGUILayout.TextField("远程仓库 URL", _gitRemoteUrl);
            EditorGUILayout.HelpBox("例如: https://gitee.com/username/package-name.git", MessageType.None);

            EditorGUILayout.Space(5);

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("生成命令", GUILayout.Height(30)))
            {
                GenerateCommands();
            }
            if (GUILayout.Button("复制命令", GUILayout.Height(30)))
            {
                GUIUtility.systemCopyBuffer = _generatedCommands;
                Debug.Log("[Git Publish] 命令已复制到剪贴板");
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.EndVertical();
        }

        private void DrawGeneratedCommands()
        {
            if (string.IsNullOrEmpty(_generatedCommands)) return;

            EditorGUILayout.LabelField("生成的 Git 命令", _headerStyle);
            EditorGUILayout.BeginVertical(_boxStyle);

            EditorGUILayout.TextArea(_generatedCommands, _commandStyle, GUILayout.MinHeight(150));

            EditorGUILayout.HelpBox(
                "将上述命令复制到终端（PowerShell/Git Bash）中执行。\n" +
                "注意：首次推送需要先在码云/GitHub 上创建空仓库。",
                MessageType.Warning);

            EditorGUILayout.EndVertical();
        }

        private void DrawManifestExample()
        {
            EditorGUILayout.LabelField("manifest.json 引用示例", _headerStyle);
            EditorGUILayout.BeginVertical(_boxStyle);

            var packageName = GetPackageNameFromPath();
            var exampleUrl = string.IsNullOrEmpty(_gitRemoteUrl)
                ? "https://gitee.com/username/package.git"
                : _gitRemoteUrl;

            var example = $@"{{
  ""dependencies"": {{
    ""{packageName}"": ""{exampleUrl}#v{_version}""
  }}
}}";

            EditorGUILayout.TextArea(example, _commandStyle, GUILayout.Height(80));

            EditorGUILayout.Space(5);
            EditorGUILayout.LabelField("版本指定方式:", EditorStyles.boldLabel);
            EditorGUILayout.LabelField($"  指定版本:  {exampleUrl}#v{_version}");
            EditorGUILayout.LabelField($"  指定分支:  {exampleUrl}#main");
            EditorGUILayout.LabelField($"  最新版本:  {exampleUrl} (不推荐)");

            EditorGUILayout.EndVertical();
        }

        private void DrawVersioningGuide()
        {
            EditorGUILayout.LabelField("版本管理指南", _headerStyle);
            EditorGUILayout.BeginVertical(_boxStyle);

            EditorGUILayout.HelpBox(
                "语义化版本 (Semantic Versioning):\n\n" +
                "• 主版本号 (Major): 不兼容的 API 修改\n" +
                "• 次版本号 (Minor): 向下兼容的功能新增\n" +
                "• 补丁版本 (Patch): 向下兼容的问题修复\n\n" +
                "示例: 1.2.3 → Major=1, Minor=2, Patch=3",
                MessageType.Info);

            EditorGUILayout.Space(5);
            EditorGUILayout.LabelField("发布新版本的流程:", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("1. 修改代码并测试");
            EditorGUILayout.LabelField("2. 更新 package.json 中的 version");
            EditorGUILayout.LabelField("3. 更新 CHANGELOG.md");
            EditorGUILayout.LabelField("4. 提交并创建新的 Git Tag");
            EditorGUILayout.LabelField("5. 推送到远程仓库");

            EditorGUILayout.EndVertical();
        }

        private void GenerateCommands()
        {
            var sb = new StringBuilder();
            var escapedPath = _packagePath.Replace("\\", "/");

            sb.AppendLine($"# 进入包目录");
            sb.AppendLine($"cd \"{escapedPath}\"");
            sb.AppendLine();

            if (_isNewRepo)
            {
                sb.AppendLine("# 初始化 Git 仓库");
                sb.AppendLine("git init");
                sb.AppendLine();
            }

            sb.AppendLine("# 添加所有文件");
            sb.AppendLine("git add .");
            sb.AppendLine();

            sb.AppendLine($"# 提交更改");
            sb.AppendLine($"git commit -m \"{_commitMessage}\"");
            sb.AppendLine();

            sb.AppendLine($"# 创建版本标签");
            sb.AppendLine($"git tag v{_version}");
            sb.AppendLine();

            if (_isNewRepo && !string.IsNullOrEmpty(_gitRemoteUrl))
            {
                sb.AppendLine("# 添加远程仓库");
                sb.AppendLine($"git remote add origin {_gitRemoteUrl}");
                sb.AppendLine();

                sb.AppendLine("# 推送到远程仓库");
                sb.AppendLine("git push -u origin master");
                sb.AppendLine("git push --tags");
            }
            else
            {
                sb.AppendLine("# 推送到远程仓库");
                sb.AppendLine("git push");
                sb.AppendLine("git push --tags");
            }

            _generatedCommands = sb.ToString();
        }

        private void LoadPackageInfo()
        {
            var packageJsonPath = Path.Combine(_packagePath, "package.json");
            if (File.Exists(packageJsonPath))
            {
                var json = File.ReadAllText(packageJsonPath);
                // 简单解析 version
                var versionMatch = System.Text.RegularExpressions.Regex.Match(json, "\"version\"\\s*:\\s*\"([^\"]+)\"");
                if (versionMatch.Success)
                {
                    _version = versionMatch.Groups[1].Value;
                }

                _isNewRepo = !Directory.Exists(Path.Combine(_packagePath, ".git"));
                GenerateCommands();
            }
        }

        private string GetPackageNameFromPath()
        {
            var packageJsonPath = Path.Combine(_packagePath, "package.json");
            if (File.Exists(packageJsonPath))
            {
                var json = File.ReadAllText(packageJsonPath);
                var nameMatch = System.Text.RegularExpressions.Regex.Match(json, "\"name\"\\s*:\\s*\"([^\"]+)\"");
                if (nameMatch.Success)
                {
                    return nameMatch.Groups[1].Value;
                }
            }
            return "com.company.package-name";
        }

        private string IncrementVersion(string version, int position)
        {
            var parts = version.Split('.');
            if (parts.Length != 3) return version;

            if (int.TryParse(parts[position], out int num))
            {
                parts[position] = (num + 1).ToString();

                // 重置后面的版本号
                for (int i = position + 1; i < 3; i++)
                {
                    parts[i] = "0";
                }
            }

            return string.Join(".", parts);
        }
    }
}
