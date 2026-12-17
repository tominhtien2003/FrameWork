using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;

namespace FrameWork.Installer
{
    public static partial class Hub
    {
        public enum ScriptKind { Component, Config, Service, Plain }

        public static string Template(CodingConfig p, string name, ScriptKind kind, out string file)
        {
            p.Validate();
            if (!CodingConfig.Identifier(name)) throw new ArgumentException("Invalid class name");
            string id = p.prefix + name;
            if (kind == ScriptKind.Config && !id.EndsWith("Config")) id += "Config";
            if (kind == ScriptKind.Service && !id.EndsWith("Service")) id += "Service";
            if (!CodingConfig.Identifier(id) || System.Text.RegularExpressions.Regex.IsMatch(id, @"^(CON|AUX|NUL|PRN|LPT[1-9]|COM[1-9])$", System.Text.RegularExpressions.RegexOptions.IgnoreCase))
                throw new ArgumentException("Invalid file name");
            file = id + ".cs";
            string parent = "", body = "", label = "Fields";
            switch (kind)
            {
                case ScriptKind.Component:
                    parent = " : UnityEngine.MonoBehaviour";
                    string field = (p.serializedUnderscore ? "_" : "") + "visual";
                    body = "[UnityEngine.Tooltip(\"" + (p.vietnameseTooltips ? "Đối tượng hiển thị." : "Visual root.") + "\")]\n"
                        + "[UnityEngine.SerializeField] private UnityEngine.Transform " + field + ";\n"
                        + "public UnityEngine.Transform Visual => " + field + ";";
                    break;
                case ScriptKind.Config:
                    parent = " : UnityEngine.ScriptableObject";
                    break;
                case ScriptKind.Service:
                    parent = " : UnityEngine.MonoBehaviour, global::FrameWork.IGameService";
                    label = "Lifecycle";
                    body = "public void Init() { }\npublic void StartService() { }\npublic void Release() { }";
                    break;
                case ScriptKind.Plain: break;
                default: throw new ArgumentException(nameof(kind));
            }
            if (body.Length == 0) body = p.vietnameseComments ? "// Thêm dữ liệu riêng của game tại đây." : "// Add game data here.";
            if (p.regions) body = "#region " + label + "\n" + body + "\n#endregion";
            string source = (kind == ScriptKind.Config ? "[UnityEngine.CreateAssetMenu(menuName = \"Game/" + id + "\")]\n" : "")
                + "public sealed class " + id + parent + "\n{\n    " + body.Replace("\n","\n    ") + "\n}";
            if (p.useNamespace) source = "namespace " + p.rootNamespace + "\n{\n    " + source.Replace("\n","\n    ") + "\n}";
            return source + "\n";
        }

        public static void CreateScript(CodingConfig p,string name,ScriptKind kind)
        {
            const string folder = "Assets/0_Game/Scripts";
            if (kind == ScriptKind.Service && !Installed().Contains("Core")) throw new InvalidOperationException("Install Core first.");
            string source = Template(p,name,kind,out var file);
            string path = folder + "/" + file;
            foreach (string dir in new[] { "Assets", "Assets/0_Game", folder })
            {
                if (!System.IO.Directory.Exists(dir)) System.IO.Directory.CreateDirectory(dir);
                if ((System.IO.File.GetAttributes(dir) & System.IO.FileAttributes.ReparsePoint) != 0)
                    throw new InvalidOperationException("Linked folder " + dir);
            }
            if (System.IO.File.Exists(path + ".meta")) throw new InvalidOperationException("Existing asset " + path);
            using (var writer = new System.IO.StreamWriter(new System.IO.FileStream(path,System.IO.FileMode.CreateNew)))
                writer.Write(source);
            AssetDatabase.Refresh();
        }
    }
}
