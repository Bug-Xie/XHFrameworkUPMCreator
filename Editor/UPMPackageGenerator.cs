using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace XFramework.UPMCreator.Editor
{
    /// <summary>
    /// UPM 包生成器核心类
    /// 负责将源文件夹转换为标准的 UPM 包结构
    /// </summary>
    public static class UPMPackageGenerator
    {
        /// <summary>
        /// 创建 UPM 包
        /// </summary>
        public static bool CreatePackage(UPMCreatorSettings settings, out string errorMessage)
        {
            errorMessage = "";

            try
            {
                // 验证设置
                if (!ValidateSettings(settings, out errorMessage))
                    return false;

                // 创建输出目录
                if (Directory.Exists(settings.outputPath))
                {
                    var choice = EditorUtility.DisplayDialogComplex("目录已存在",
                        $"输出目录已存在：\n{settings.outputPath}\n\n请选择操作：",
                        "删除并重建", "覆盖更新", "取消");

                    switch (choice)
                    {
                        case 0: // 删除并重建
                            if (!SafeDeleteDirectory(settings.outputPath, out var deleteError))
                            {
                                errorMessage = $"无法删除目录：{deleteError}\n\n" +
                                              "请尝试：\n" +
                                              "1. 关闭可能占用该文件夹的程序（Git、文件管理器等）\n" +
                                              "2. 手动删除该文件夹后重试\n" +
                                              "3. 选择一个新的输出路径";
                                return false;
                            }
                            Directory.CreateDirectory(settings.outputPath);
                            break;
                        case 1: // 覆盖更新（不删除，直接覆盖）
                            // 继续执行，文件会被覆盖
                            break;
                        case 2: // 取消
                            errorMessage = "用户取消操作";
                            return false;
                    }
                }
                else
                {
                    Directory.CreateDirectory(settings.outputPath);
                }

                // 复制文件
                CopyFiles(settings);

                // 生成 package.json
                GeneratePackageJson(settings);

                Debug.Log($"<color=green>[UPM Creator]</color> 包创建成功：{settings.outputPath}");
                return true;
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
                Debug.LogError($"[UPM Creator] 创建包失败：{ex}");
                return false;
            }
        }

        /// <summary>
        /// 安全删除目录（处理只读文件和被锁定的文件）
        /// </summary>
        private static bool SafeDeleteDirectory(string path, out string error)
        {
            error = "";
            try
            {
                // 首先尝试移除所有文件的只读属性
                var files = Directory.GetFiles(path, "*", SearchOption.AllDirectories);
                foreach (var file in files)
                {
                    try
                    {
                        var attr = File.GetAttributes(file);
                        if ((attr & FileAttributes.ReadOnly) == FileAttributes.ReadOnly)
                        {
                            File.SetAttributes(file, attr & ~FileAttributes.ReadOnly);
                        }
                    }
                    catch
                    {
                        // 忽略单个文件的属性修改失败
                    }
                }

                // 尝试删除目录
                Directory.Delete(path, true);
                return true;
            }
            catch (UnauthorizedAccessException ex)
            {
                error = $"权限不足：{ex.Message}";
                return false;
            }
            catch (IOException ex)
            {
                error = $"文件被占用：{ex.Message}";
                return false;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        /// <summary>
        /// 验证设置
        /// </summary>
        private static bool ValidateSettings(UPMCreatorSettings settings, out string error)
        {
            error = "";

            if (string.IsNullOrEmpty(settings.sourcePath))
            {
                error = "源文件夹路径不能为空";
                return false;
            }

            if (!Directory.Exists(settings.sourcePath))
            {
                error = $"源文件夹不存在：{settings.sourcePath}";
                return false;
            }

            if (string.IsNullOrEmpty(settings.outputPath))
            {
                error = "输出路径不能为空";
                return false;
            }

            if (string.IsNullOrEmpty(settings.packageConfig.name))
            {
                error = "包名不能为空";
                return false;
            }

            if (!IsValidPackageName(settings.packageConfig.name, out var nameError))
            {
                error = nameError;
                return false;
            }

            if (!IsValidVersion(settings.packageConfig.version, out var versionError))
            {
                error = versionError;
                return false;
            }

            if (!IsValidUnityVersion(settings.packageConfig.unity, out var unityError))
            {
                error = unityError;
                return false;
            }

            return true;
        }

        /// <summary>
        /// 验证 Unity 版本格式（必须是两段式）
        /// </summary>
        public static bool IsValidUnityVersion(string version, out string error)
        {
            error = "";

            if (string.IsNullOrEmpty(version))
            {
                error = "Unity 版本不能为空";
                return false;
            }

            var parts = version.Split('.');
            if (parts.Length != 2)
            {
                // 如果是三段式，给出修正建议
                if (parts.Length == 3)
                {
                    error = $"Unity 版本必须是两段式。\n" +
                            $"当前: \"{version}\"\n" +
                            $"正确格式: \"{parts[0]}.{parts[1]}\"";
                }
                else
                {
                    error = $"Unity 版本格式不正确。\n" +
                            $"当前: \"{version}\"\n" +
                            $"正确格式: \"2021.3\" (主版本.次版本)";
                }
                return false;
            }

            // 验证每一段是数字
            foreach (var part in parts)
            {
                if (!int.TryParse(part, out var num) || num < 0)
                {
                    error = $"Unity 版本每一段必须是非负整数。\n" +
                            $"当前: \"{version}\"\n" +
                            $"正确示例: \"2021.3\", \"2022.1\"";
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// 验证 Unity 版本格式（简单版本）
        /// </summary>
        public static bool IsValidUnityVersion(string version)
        {
            return IsValidUnityVersion(version, out _);
        }

        /// <summary>
        /// 验证版本号格式（必须是 SemVer 三段式）
        /// </summary>
        public static bool IsValidVersion(string version, out string error)
        {
            error = "";

            if (string.IsNullOrEmpty(version))
            {
                error = "版本号不能为空";
                return false;
            }

            var parts = version.Split('.');
            if (parts.Length != 3)
            {
                error = $"版本号必须是三段式 (SemVer 格式)。\n" +
                        $"当前: \"{version}\"\n" +
                        $"正确格式: \"{version}.0\" 或 \"主版本.次版本.补丁版本\"";
                return false;
            }

            foreach (var part in parts)
            {
                if (!int.TryParse(part, out var num) || num < 0)
                {
                    error = $"版本号每一段必须是非负整数。\n" +
                            $"当前: \"{version}\"\n" +
                            $"正确示例: \"1.0.0\", \"2.3.1\"";
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// 验证版本号格式（简单版本）
        /// </summary>
        public static bool IsValidVersion(string version)
        {
            return IsValidVersion(version, out _);
        }

        /// <summary>
        /// 验证包名格式（带详细错误信息）
        /// </summary>
        public static bool IsValidPackageName(string name, out string error)
        {
            error = "";

            if (string.IsNullOrEmpty(name))
            {
                error = "包名不能为空";
                return false;
            }

            // 检查是否包含下划线（常见错误）
            if (name.Contains("_"))
            {
                error = "包名不能包含下划线 '_'，请使用连字符 '-' 代替。\n" +
                        $"例如: {name.Replace("_", "-")}";
                return false;
            }

            // 检查是否包含大写字母
            if (name.Any(char.IsUpper))
            {
                error = "包名必须全部小写，不能包含大写字母。\n" +
                        $"例如: {name.ToLower()}";
                return false;
            }

            // 检查是否包含空格
            if (name.Contains(" "))
            {
                error = "包名不能包含空格，请使用连字符 '-' 代替。";
                return false;
            }

            // UPM 包名规则：小写字母、数字、点、连字符
            var parts = name.Split('.');
            if (parts.Length < 2)
            {
                error = "包名格式不正确，至少需要两段。\n" +
                        "正确格式: com.company.package-name";
                return false;
            }

            foreach (var part in parts)
            {
                if (string.IsNullOrEmpty(part))
                {
                    error = "包名中不能有连续的点 '..'";
                    return false;
                }

                if (!part.All(c => char.IsLower(c) || char.IsDigit(c) || c == '-'))
                {
                    var invalidChars = new string(part.Where(c => !char.IsLower(c) && !char.IsDigit(c) && c != '-').Distinct().ToArray());
                    error = $"包名包含非法字符: '{invalidChars}'\n" +
                            "只能使用: 小写字母(a-z)、数字(0-9)、连字符(-)、点(.)";
                    return false;
                }

                if (part.StartsWith("-") || part.EndsWith("-"))
                {
                    error = "包名的每一段不能以连字符 '-' 开头或结尾";
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// 验证包名格式（简单版本，用于 UI 实时检查）
        /// </summary>
        public static bool IsValidPackageName(string name)
        {
            return IsValidPackageName(name, out _);
        }

        /// <summary>
        /// 复制文件
        /// </summary>
        private static void CopyFiles(UPMCreatorSettings settings)
        {
            var sourcePath = settings.sourcePath;
            var outputPath = settings.outputPath;

            // 获取所有文件
            var allFiles = Directory.GetFiles(sourcePath, "*.*", SearchOption.AllDirectories);

            foreach (var sourceFile in allFiles)
            {
                var relativePath = GetRelativePath(sourcePath, sourceFile);
                var targetPath = Path.Combine(outputPath, relativePath);

                // 确保目标目录存在
                var targetDir = Path.GetDirectoryName(targetPath);
                if (!string.IsNullOrEmpty(targetDir) && !Directory.Exists(targetDir))
                    Directory.CreateDirectory(targetDir);

                File.Copy(sourceFile, targetPath, true);
            }
        }

        /// <summary>
        /// 生成 package.json
        /// </summary>
        private static void GeneratePackageJson(UPMCreatorSettings settings)
        {
            var config = settings.packageConfig;
            var sb = new StringBuilder();

            sb.AppendLine("{");
            sb.AppendLine($"  \"name\": \"{config.name}\",");
            sb.AppendLine($"  \"version\": \"{config.version}\",");
            sb.AppendLine($"  \"displayName\": \"{EscapeJson(config.displayName)}\",");
            sb.AppendLine($"  \"description\": \"{EscapeJson(config.description)}\",");
            sb.AppendLine($"  \"unity\": \"{config.unity}\",");

            // Author
            if (!string.IsNullOrEmpty(config.author.name))
            {
                sb.AppendLine("  \"author\": {");
                sb.AppendLine($"    \"name\": \"{EscapeJson(config.author.name)}\"");
                if (!string.IsNullOrEmpty(config.author.email))
                    sb.Insert(sb.Length - 1, $",\n    \"email\": \"{config.author.email}\"");
                if (!string.IsNullOrEmpty(config.author.url))
                    sb.Insert(sb.Length - 1, $",\n    \"url\": \"{config.author.url}\"");
                sb.AppendLine("  },");
            }

            // Keywords
            if (config.keywords.Count > 0)
            {
                sb.AppendLine("  \"keywords\": [");
                for (int i = 0; i < config.keywords.Count; i++)
                {
                    var comma = i < config.keywords.Count - 1 ? "," : "";
                    sb.AppendLine($"    \"{config.keywords[i]}\"{comma}");
                }
                sb.AppendLine("  ],");
            }

            // Dependencies
            if (config.dependencies.Count > 0)
            {
                sb.AppendLine("  \"dependencies\": {");
                for (int i = 0; i < config.dependencies.Count; i++)
                {
                    var dep = config.dependencies[i];
                    var comma = i < config.dependencies.Count - 1 ? "," : "";
                    sb.AppendLine($"    \"{dep.name}\": \"{dep.version}\"{comma}");
                }
                sb.AppendLine("  },");
            }

            // Samples
            if (config.samples.Count > 0)
            {
                sb.AppendLine("  \"samples\": [");
                for (int i = 0; i < config.samples.Count; i++)
                {
                    var sample = config.samples[i];
                    var comma = i < config.samples.Count - 1 ? "," : "";
                    sb.AppendLine("    {");
                    sb.AppendLine($"      \"displayName\": \"{EscapeJson(sample.displayName)}\",");
                    sb.AppendLine($"      \"description\": \"{EscapeJson(sample.description)}\",");
                    sb.AppendLine($"      \"path\": \"{sample.path}\"");
                    sb.AppendLine($"    }}{comma}");
                }
                sb.AppendLine("  ],");
            }

            // URLs
            if (!string.IsNullOrEmpty(config.documentationUrl))
                sb.AppendLine($"  \"documentationUrl\": \"{config.documentationUrl}\",");
            if (!string.IsNullOrEmpty(config.changelogUrl))
                sb.AppendLine($"  \"changelogUrl\": \"{config.changelogUrl}\",");
            if (!string.IsNullOrEmpty(config.licensesUrl))
                sb.AppendLine($"  \"licensesUrl\": \"{config.licensesUrl}\",");

            // 移除最后一个逗号
            var json = sb.ToString().TrimEnd('\r', '\n', ' ');
            if (json.EndsWith(","))
                json = json.Substring(0, json.Length - 1);

            json += "\n}";

            var packageJsonPath = Path.Combine(settings.outputPath, "package.json");
            File.WriteAllText(packageJsonPath, json, Encoding.UTF8);

            // 生成 package.json 的 .meta 文件（使用包名生成唯一 GUID）
            GenerateMetaFile(packageJsonPath, settings.packageConfig.name);
        }

        /// <summary>
        /// 为文件生成 .meta 文件
        /// </summary>
        /// <param name="filePath">文件路径</param>
        /// <param name="uniqueIdentifier">唯一标识符（如包名），用于生成唯一 GUID</param>
        private static void GenerateMetaFile(string filePath, string uniqueIdentifier)
        {
            var metaPath = filePath + ".meta";
            var guid = GenerateGuid(uniqueIdentifier + "_" + Path.GetFileName(filePath));

            var metaContent = $@"fileFormatVersion: 2
guid: {guid}
TextScriptImporter:
  externalObjects: {{}}
  userData:
  assetBundleName:
  assetBundleVariant:
";
            File.WriteAllText(metaPath, metaContent, Encoding.UTF8);
        }

        /// <summary>
        /// 根据唯一标识符生成稳定的 GUID
        /// 使用标识符的哈希值确保同一标识符始终生成相同的 GUID
        /// </summary>
        /// <param name="identifier">唯一标识符（如：包名_文件名）</param>
        private static string GenerateGuid(string identifier)
        {
            // 使用 MD5 从唯一标识符生成稳定的 GUID
            using (var md5 = System.Security.Cryptography.MD5.Create())
            {
                var inputBytes = Encoding.UTF8.GetBytes(identifier.ToLowerInvariant());
                var hashBytes = md5.ComputeHash(inputBytes);
                var sb = new StringBuilder();
                foreach (var b in hashBytes)
                {
                    sb.Append(b.ToString("x2"));
                }
                return sb.ToString();
            }
        }

        /// <summary>
        /// 获取相对路径
        /// </summary>
        private static string GetRelativePath(string basePath, string fullPath)
        {
            var baseUri = new Uri(basePath.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar);
            var fullUri = new Uri(fullPath);
            return Uri.UnescapeDataString(baseUri.MakeRelativeUri(fullUri).ToString())
                .Replace('/', Path.DirectorySeparatorChar);
        }

        /// <summary>
        /// JSON 字符串转义
        /// </summary>
        private static string EscapeJson(string str)
        {
            if (string.IsNullOrEmpty(str)) return str;
            return str.Replace("\\", "\\\\")
                     .Replace("\"", "\\\"")
                     .Replace("\n", "\\n")
                     .Replace("\r", "\\r")
                     .Replace("\t", "\\t");
        }
    }
}
