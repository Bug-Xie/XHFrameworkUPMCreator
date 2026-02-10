using System;
using System.Collections.Generic;

namespace XFramework.UPMCreator.Editor
{
    /// <summary>
    /// UPM 包的配置信息，对应 package.json 的结构
    /// </summary>
    [Serializable]
    public class UPMPackageConfig
    {
        public string name = "com.company.package-name";
        public string version = "1.0.0";
        public string displayName = "Package Display Name";
        public string description = "Package description";
        public string unity = "2021.3";
        public string unityRelease = "";
        public string documentationUrl = "";
        public string changelogUrl = "";
        public string licensesUrl = "";
        public List<string> keywords = new List<string>();
        public AuthorInfo author = new AuthorInfo();
        public List<Dependency> dependencies = new List<Dependency>();
        public List<Sample> samples = new List<Sample>();

        [Serializable]
        public class AuthorInfo
        {
            public string name = "";
            public string email = "";
            public string url = "";
        }

        [Serializable]
        public class Dependency
        {
            public string name;
            public string version;
        }

        [Serializable]
        public class Sample
        {
            public string displayName;
            public string description;
            public string path;
        }
    }

    /// <summary>
    /// UPM 包创建的设置
    /// </summary>
    [Serializable]
    public class UPMCreatorSettings
    {
        public string sourcePath = "";           // 源文件夹路径
        public string outputPath = "";           // 输出路径
        public UPMPackageConfig packageConfig = new UPMPackageConfig();
    }
}
