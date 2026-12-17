using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using UnityEngine;
using UnityEditor;

namespace FrameWork.Installer
{
    public static partial class Hub
    {
        [Serializable] public sealed class Finding
        {
            public string path, id, message, severity;
            public int line;
        }
        [Serializable] sealed class Response { public Finding[] results = Array.Empty<Finding>(); }
        [Serializable] sealed class Input
        {
            public string[] paths, sources;
            public bool performance, asyncSafety, privateUnderscore, serializedUnderscore;
            public string prefix;
        }

        public static Finding[] Analyze(CodingConfig p, string[] paths, string[] sources)
        {
            p.Validate();
            if (paths.Length != sources.Length) throw new ArgumentException("Source count mismatch");
            string sdk = Path.Combine(EditorApplication.applicationContentsPath,"DotNetSdk",Application.platform == RuntimePlatform.WindowsEditor ? "dotnet.exe" : "dotnet");
            if (!File.Exists(sdk)) sdk = "dotnet";
            string dir = Path.GetFullPath("Library/FrameWorkCoding");
            Directory.CreateDirectory(dir);
            foreach (string file in new[] { "Rules.cs", "Rules.csproj" })
            {
                var content = AssetDatabase.LoadAssetAtPath<TextAsset>(Root + "/Tools/Installer/Analyzer/" + file + ".txt").text;
                string dest = Path.Combine(dir,file);
                if (!File.Exists(dest) || File.ReadAllText(dest) != content) File.WriteAllText(dest,content);
            }
            File.WriteAllText(Path.Combine(dir,"NuGet.Config"),"<configuration><packageSources><clear /></packageSources></configuration>");
            File.WriteAllText(Path.Combine(dir,"input.json"),JsonUtility.ToJson(new Input {
                paths = paths, sources = sources, prefix = p.prefix, performance = p.performance,
                asyncSafety = p.asyncSafety, privateUnderscore = p.privateUnderscore, serializedUnderscore = p.serializedUnderscore
            }));
            void Execute(string args)
            {
                var info = new ProcessStartInfo(sdk,args) { WorkingDirectory = dir, UseShellExecute = false,
                    RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true };
                info.EnvironmentVariables["DOTNET_CLI_HOME"] = dir;
                info.EnvironmentVariables["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";
                using var process = Process.Start(info);
                var output = process.StandardOutput.ReadToEndAsync();
                var error = process.StandardError.ReadToEndAsync();
                if (!process.WaitForExit(90000)) { process.Kill(); throw new TimeoutException(args); }
                if (process.ExitCode != 0) throw new InvalidOperationException(output.Result + error.Result);
            }
            try
            {
                Execute("build Rules.csproj -nologo -v:q -p:ImportDirectoryBuildProps=false -p:ImportDirectoryBuildTargets=false");
                Execute("bin/Debug/net8.0/Rules.dll");
                return JsonUtility.FromJson<Response>(File.ReadAllText(Path.Combine(dir,"result.json"))).results;
            }
            finally { File.Delete(Path.Combine(dir,"input.json")); }
        }

        public static Finding[] ValidateGame(CodingConfig p)
        {
            var paths = AssetDatabase.GetAllAssetPaths().Where(x => x.StartsWith("Assets/0_Game/") && x.EndsWith(".cs")).ToArray();
            return Analyze(p,paths,paths.Select(File.ReadAllText).ToArray());
        }

        // CI: -batchmode -quit -executeMethod FrameWork.Installer.Hub.ReviewGame
        public static void ReviewGame()
        {
            var findings = ValidateGame(CodingConfig.Load());
            var tables = GameConfigValidator.ValidateFiles(AssetDatabase.GetAllAssetPaths()
                .Where(path => path.StartsWith("Assets/", StringComparison.Ordinal)));
            var lines = findings.Select(item => item.path + ":" + item.line + " " + item.id + " " + item.message)
                .Concat(tables).ToArray();
            File.WriteAllLines("Library/FrameWorkReview.txt", lines);
            if (lines.Length > 0)
                throw new InvalidOperationException("Review game: " + lines.Length + " findings. See Library/FrameWorkReview.txt");
            UnityEngine.Debug.Log("FrameWork review passed.");
        }

        [MenuItem("Tools/FrameWork/Code Validator")]
        static void ValidateScripts()
        {
            var issues = ValidateGame(CodingConfig.Load());
            foreach (var item in issues) UnityEngine.Debug.LogWarning(item.path + ":" + item.line + " " + item.id + " " + item.message);
            UnityEngine.Debug.Log("FrameWork findings: " + issues.Length);
        }
    }
}
