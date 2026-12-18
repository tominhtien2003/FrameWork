using System;
using System.Collections.Generic;
using System.Linq;
#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
#endif

namespace FrameWork.Installer
{
    public static partial class Hub
    {
        public static readonly string[] AgentNames =
        {
            "framework_architect",
            "framework_reviewer",
            "performance_engineer",
            "qa_engineer",
            "game_designer",
            "gameplay_engineer",
            "game_balance_engineer",
            "ui_ux_designer",
            "technical_artist",
            "game_feel_designer",
            "data_engineer",
            "framework_reuse_agent",
            "bug_investigator",
            "build_engineer",
            "project_memory_agent"
        };

        public static string AgentFile(string id) => id.Replace('_','-') + ".toml";

#if UNITY_EDITOR
        public static Dictionary<string,string> AgentCatalog()
        {
            var result = new Dictionary<string,string>();
            foreach (string id in AgentNames)
            {
                var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(Root + "/Tools/Installer/Agents/" + AgentFile(id) + ".txt");
                string body = asset ? asset.text.Replace("\r\n","\n") : "";
                if (!body.StartsWith("name = \"" + id + "\"\ndescription = \"",StringComparison.Ordinal)
                    || !body.Contains("\ndeveloper_instructions = \"\"\"\n") || !body.TrimEnd().EndsWith("\"\"\""))
                    throw new InvalidOperationException("Invalid agent template " + id);
                result.Add(id,body);
            }
            return result;
        }
#endif
    }
}
