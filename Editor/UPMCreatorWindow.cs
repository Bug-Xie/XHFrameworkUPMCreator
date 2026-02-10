using System.IO;
using UnityEditor;
using UnityEngine;

namespace XFramework.UPMCreator.Editor
{
    /// <summary>
    /// 源文件夹结构分析结果
    /// </summary>
    public class SourceStructure
    {
        public int TotalFiles;
        public bool HasEditorFolder;
        public bool HasRuntimeFolder;
        public bool HasSamplesFolder;
        public bool HasTestsFolder;
    }

    /// <summary>
    /// UPM 包创建工具的 Editor 窗口
    /// </summary>
    public class UPMCreatorWindow : EditorWindow
    {
        private UPMCreatorSettings _settings = new UPMCreatorSettings();
        private Vector2 _scrollPosition;
        private SourceStructure _analyzedStructure;
        private bool _showDependencies = false;
        private bool _showKeywords = false;
        private bool _showSamples = false;
        private bool _showAnalysis = false;

        // 样式
        private GUIStyle _headerStyle;
        private GUIStyle _boxStyle;
        private GUIStyle _foldoutStyle;
        private bool _stylesInitialized;

        [MenuItem("Tools/XFramework/UPM Package Creator", false, 100)]
        public static void ShowWindow()
        {
            var window = GetWindow<UPMCreatorWindow>();
            window.titleContent = new GUIContent("UPM Creator", EditorGUIUtility.IconContent("d_Package Manager").image);
            window.minSize = new Vector2(500, 600);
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

            _foldoutStyle = new GUIStyle(EditorStyles.foldout)
            {
                fontStyle = FontStyle.Bold
            };

            _stylesInitialized = true;
        }

        private void OnGUI()
        {
            InitStyles();

            _scrollPosition = EditorGUILayout.BeginScrollView(_scrollPosition);

            DrawHeader();
            DrawSourceSettings();
            DrawPackageInfo();
            DrawAuthorInfo();
            DrawKeywords();
            DrawDependencies();
            DrawSamples();
            DrawOutputSettings();
            DrawAnalysis();
            DrawActions();

            EditorGUILayout.EndScrollView();
        }

        private void DrawHeader()
        {
            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("UPM Package Creator", _headerStyle);
            EditorGUILayout.HelpBox(
                "将 Assets 文件夹中的插件或代码转换为标准的 UPM 包格式。\n" +
                "支持自动生成 package.json、asmdef 文件和文档模板。",
                MessageType.Info);
            EditorGUILayout.Space(5);
        }

        private void DrawSourceSettings()
        {
            EditorGUILayout.LabelField("源文件设置", _headerStyle);
            EditorGUILayout.BeginVertical(_boxStyle);

            // 源文件夹
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PrefixLabel("源文件夹");
            _settings.sourcePath = EditorGUILayout.TextField(_settings.sourcePath);
            if (GUILayout.Button("浏览", GUILayout.Width(60)))
            {
                var path = EditorUtility.OpenFolderPanel("选择源文件夹", "Assets", "");
                if (!string.IsNullOrEmpty(path))
                {
                    _settings.sourcePath = path;
                    AnalyzeSource();
                }
            }
            EditorGUILayout.EndHorizontal();

            // 快速选择当前选中的文件夹
            if (Selection.activeObject != null)
            {
                var selectedPath = AssetDatabase.GetAssetPath(Selection.activeObject);
                if (!string.IsNullOrEmpty(selectedPath) && AssetDatabase.IsValidFolder(selectedPath))
                {
                    EditorGUILayout.BeginHorizontal();
                    EditorGUILayout.PrefixLabel(" ");
                    if (GUILayout.Button($"使用选中: {selectedPath}", EditorStyles.miniButton))
                    {
                        _settings.sourcePath = Path.GetFullPath(selectedPath);
                        AnalyzeSource();
                    }
                    EditorGUILayout.EndHorizontal();
                }
            }

            // 分析按钮
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PrefixLabel(" ");
            if (GUILayout.Button("分析文件夹结构", GUILayout.Width(120)))
            {
                AnalyzeSource();
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.EndVertical();
        }

        private void DrawPackageInfo()
        {
            EditorGUILayout.LabelField("包信息", _headerStyle);
            EditorGUILayout.BeginVertical(_boxStyle);

            var config = _settings.packageConfig;

            // 包名
            EditorGUILayout.BeginHorizontal();
            config.name = EditorGUILayout.TextField("包名 (name)", config.name);
            var isValidName = UPMPackageGenerator.IsValidPackageName(config.name, out var nameError);
            if (!isValidName)
            {
                EditorGUILayout.LabelField("⚠", GUILayout.Width(20));
            }
            else
            {
                EditorGUILayout.LabelField("✓", GUILayout.Width(20));
            }
            EditorGUILayout.EndHorizontal();

            // 显示包名验证结果
            if (!isValidName && !string.IsNullOrEmpty(config.name))
            {
                EditorGUILayout.HelpBox(nameError, MessageType.Error);
            }
            else
            {
                EditorGUILayout.HelpBox("格式: com.company.package-name\n只能使用: 小写字母、数字、点(.)、连字符(-)\n注意: 不能使用下划线(_)", MessageType.None);
            }

            // 版本
            EditorGUILayout.BeginHorizontal();
            config.version = EditorGUILayout.TextField("版本 (version)", config.version);
            var isValidVersion = UPMPackageGenerator.IsValidVersion(config.version, out var versionError);
            if (!isValidVersion)
            {
                EditorGUILayout.LabelField("⚠", GUILayout.Width(20));
            }
            else
            {
                EditorGUILayout.LabelField("✓", GUILayout.Width(20));
            }
            EditorGUILayout.EndHorizontal();

            // 显示版本验证结果
            if (!isValidVersion && !string.IsNullOrEmpty(config.version))
            {
                EditorGUILayout.HelpBox(versionError, MessageType.Error);
            }
            else
            {
                EditorGUILayout.HelpBox("必须是三段式 SemVer 格式: 主版本.次版本.补丁版本 (如 1.0.0)", MessageType.None);
            }

            // 显示名称
            config.displayName = EditorGUILayout.TextField("显示名称 (displayName)", config.displayName);

            // 描述
            EditorGUILayout.LabelField("描述 (description)");
            config.description = EditorGUILayout.TextArea(config.description, GUILayout.Height(60));

            // Unity 版本
            EditorGUILayout.BeginHorizontal();
            config.unity = EditorGUILayout.TextField("最低 Unity 版本", config.unity);
            var isValidUnity = UPMPackageGenerator.IsValidUnityVersion(config.unity, out var unityError);
            if (!isValidUnity)
            {
                EditorGUILayout.LabelField("⚠", GUILayout.Width(20));
            }
            else
            {
                EditorGUILayout.LabelField("✓", GUILayout.Width(20));
            }
            EditorGUILayout.EndHorizontal();

            // 显示 Unity 版本验证结果
            if (!isValidUnity && !string.IsNullOrEmpty(config.unity))
            {
                EditorGUILayout.HelpBox(unityError, MessageType.Error);
            }
            else
            {
                EditorGUILayout.HelpBox("必须是两段式: 主版本.次版本 (如 2021.3)\n注意: 不要写成 2021.3.0", MessageType.None);
            }

            EditorGUILayout.EndVertical();
        }

        private void DrawAuthorInfo()
        {
            EditorGUILayout.LabelField("作者信息", _headerStyle);
            EditorGUILayout.BeginVertical(_boxStyle);

            var author = _settings.packageConfig.author;
            author.name = EditorGUILayout.TextField("作者名称", author.name);
            author.email = EditorGUILayout.TextField("邮箱", author.email);
            author.url = EditorGUILayout.TextField("网址", author.url);

            EditorGUILayout.EndVertical();
        }

        private void DrawKeywords()
        {
            _showKeywords = EditorGUILayout.Foldout(_showKeywords, "关键词 (Keywords)", true, _foldoutStyle);
            if (_showKeywords)
            {
                EditorGUILayout.BeginVertical(_boxStyle);

                var keywords = _settings.packageConfig.keywords;
                for (int i = 0; i < keywords.Count; i++)
                {
                    EditorGUILayout.BeginHorizontal();
                    keywords[i] = EditorGUILayout.TextField(keywords[i]);
                    if (GUILayout.Button("-", GUILayout.Width(25)))
                    {
                        keywords.RemoveAt(i);
                        i--;
                    }
                    EditorGUILayout.EndHorizontal();
                }

                if (GUILayout.Button("+ 添加关键词", EditorStyles.miniButton))
                {
                    keywords.Add("");
                }

                EditorGUILayout.EndVertical();
            }
        }

        private void DrawDependencies()
        {
            _showDependencies = EditorGUILayout.Foldout(_showDependencies, "依赖项 (Dependencies)", true, _foldoutStyle);
            if (_showDependencies)
            {
                EditorGUILayout.BeginVertical(_boxStyle);

                var deps = _settings.packageConfig.dependencies;
                for (int i = 0; i < deps.Count; i++)
                {
                    EditorGUILayout.BeginHorizontal();
                    deps[i].name = EditorGUILayout.TextField(deps[i].name, GUILayout.MinWidth(200));
                    deps[i].version = EditorGUILayout.TextField(deps[i].version, GUILayout.Width(80));
                    if (GUILayout.Button("-", GUILayout.Width(25)))
                    {
                        deps.RemoveAt(i);
                        i--;
                    }
                    EditorGUILayout.EndHorizontal();
                }

                if (GUILayout.Button("+ 添加依赖", EditorStyles.miniButton))
                {
                    deps.Add(new UPMPackageConfig.Dependency { name = "com.unity.package", version = "1.0.0" });
                }

                EditorGUILayout.EndVertical();
            }
        }

        private void DrawSamples()
        {
            _showSamples = EditorGUILayout.Foldout(_showSamples, "示例 (Samples)", true, _foldoutStyle);
            if (_showSamples)
            {
                EditorGUILayout.BeginVertical(_boxStyle);

                var samples = _settings.packageConfig.samples;
                for (int i = 0; i < samples.Count; i++)
                {
                    EditorGUILayout.BeginVertical("box");
                    EditorGUILayout.BeginHorizontal();
                    EditorGUILayout.LabelField($"示例 {i + 1}", EditorStyles.boldLabel);
                    if (GUILayout.Button("-", GUILayout.Width(25)))
                    {
                        samples.RemoveAt(i);
                        i--;
                        EditorGUILayout.EndHorizontal();
                        EditorGUILayout.EndVertical();
                        continue;
                    }
                    EditorGUILayout.EndHorizontal();

                    samples[i].displayName = EditorGUILayout.TextField("显示名称", samples[i].displayName);
                    samples[i].description = EditorGUILayout.TextField("描述", samples[i].description);
                    samples[i].path = EditorGUILayout.TextField("路径", samples[i].path);
                    EditorGUILayout.EndVertical();
                }

                if (GUILayout.Button("+ 添加示例", EditorStyles.miniButton))
                {
                    samples.Add(new UPMPackageConfig.Sample
                    {
                        displayName = "Example",
                        description = "Example description",
                        path = "Samples~/Example"
                    });
                }

                EditorGUILayout.EndVertical();
            }
        }

        private void DrawOutputSettings()
        {
            EditorGUILayout.LabelField("输出设置", _headerStyle);
            EditorGUILayout.BeginVertical(_boxStyle);

            // 输出路径
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PrefixLabel("输出路径");
            _settings.outputPath = EditorGUILayout.TextField(_settings.outputPath);
            if (GUILayout.Button("浏览", GUILayout.Width(60)))
            {
                var path = EditorUtility.SaveFolderPanel("选择输出路径", "", _settings.packageConfig.name);
                if (!string.IsNullOrEmpty(path))
                {
                    _settings.outputPath = path;
                }
            }
            EditorGUILayout.EndHorizontal();

            // 快速设置输出路径
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PrefixLabel(" ");
            if (GUILayout.Button("设为 Packages 目录", EditorStyles.miniButton))
            {
                _settings.outputPath = Path.GetFullPath(Path.Combine("Packages", _settings.packageConfig.name));
            }
            if (GUILayout.Button("设为外部目录", EditorStyles.miniButton))
            {
                var projectRoot = Path.GetDirectoryName(Application.dataPath);
                _settings.outputPath = Path.GetFullPath(Path.Combine(projectRoot, "..", _settings.packageConfig.name));
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.EndVertical();
        }

        private void DrawAnalysis()
        {
            if (_analyzedStructure == null) return;

            _showAnalysis = EditorGUILayout.Foldout(_showAnalysis, "源文件夹分析结果", true, _foldoutStyle);
            if (_showAnalysis)
            {
                EditorGUILayout.BeginVertical(_boxStyle);

                EditorGUILayout.LabelField($"文件总数: {_analyzedStructure.TotalFiles} 个");

                EditorGUILayout.Space(5);
                EditorGUILayout.LabelField("检测到的文件夹:", EditorStyles.boldLabel);
                EditorGUILayout.LabelField($"  Editor: {(_analyzedStructure.HasEditorFolder ? "✓" : "✗")}");
                EditorGUILayout.LabelField($"  Runtime: {(_analyzedStructure.HasRuntimeFolder ? "✓" : "✗")}");
                EditorGUILayout.LabelField($"  Samples: {(_analyzedStructure.HasSamplesFolder ? "✓" : "✗")}");
                EditorGUILayout.LabelField($"  Tests: {(_analyzedStructure.HasTestsFolder ? "✓" : "✗")}");

                EditorGUILayout.EndVertical();
            }
        }

        private void DrawActions()
        {
            EditorGUILayout.Space(10);

            EditorGUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();

            GUI.backgroundColor = new Color(0.4f, 0.8f, 0.4f);
            if (GUILayout.Button("创建 UPM 包", GUILayout.Width(150), GUILayout.Height(35)))
            {
                CreatePackage();
            }
            GUI.backgroundColor = Color.white;

            GUILayout.FlexibleSpace();
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(10);
        }

        private void AnalyzeSource()
        {
            if (string.IsNullOrEmpty(_settings.sourcePath) || !Directory.Exists(_settings.sourcePath))
            {
                EditorUtility.DisplayDialog("错误", "请先选择有效的源文件夹", "确定");
                return;
            }

            _analyzedStructure = AnalyzeSourceStructure(_settings.sourcePath);
            _showAnalysis = true;

            // 自动填充一些信息
            if (string.IsNullOrEmpty(_settings.packageConfig.displayName))
            {
                _settings.packageConfig.displayName = Path.GetFileName(_settings.sourcePath);
            }

            Debug.Log($"[UPM Creator] 分析完成: {_analyzedStructure.TotalFiles} 个文件");
        }

        /// <summary>
        /// 分析源文件夹结构
        /// </summary>
        private SourceStructure AnalyzeSourceStructure(string sourcePath)
        {
            var structure = new SourceStructure();

            var allFiles = Directory.GetFiles(sourcePath, "*.*", SearchOption.AllDirectories);
            structure.TotalFiles = allFiles.Length;

            var allDirs = Directory.GetDirectories(sourcePath, "*", SearchOption.AllDirectories);
            foreach (var dir in allDirs)
            {
                var dirName = Path.GetFileName(dir).ToLower();
                if (dirName == "editor") structure.HasEditorFolder = true;
                else if (dirName == "runtime") structure.HasRuntimeFolder = true;
                else if (dirName == "samples" || dirName == "examples") structure.HasSamplesFolder = true;
                else if (dirName == "tests") structure.HasTestsFolder = true;
            }

            return structure;
        }

        private void CreatePackage()
        {
            if (UPMPackageGenerator.CreatePackage(_settings, out var error))
            {
                // 显示成功选项
                var choice = EditorUtility.DisplayDialogComplex(
                    "创建成功",
                    $"UPM 包创建成功！\n\n路径: {_settings.outputPath}\n\n下一步操作：",
                    "打开 Git 发布助手",
                    "打开文件夹",
                    "关闭");

                switch (choice)
                {
                    case 0: // Git 发布助手
                        GitPublishWindow.ShowWithPackage(_settings.outputPath, _settings.packageConfig.version);
                        break;
                    case 1: // 打开文件夹
                        EditorUtility.RevealInFinder(_settings.outputPath);
                        break;
                }

                // 刷新 AssetDatabase
                AssetDatabase.Refresh();
            }
            else
            {
                EditorUtility.DisplayDialog("错误", $"创建失败：{error}", "确定");
            }
        }
    }
}
