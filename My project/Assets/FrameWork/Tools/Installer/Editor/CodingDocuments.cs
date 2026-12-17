using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;

namespace FrameWork.Installer
{
    public static partial class Hub
    {
        public static Dictionary<string,string> Rules(CodingConfig p)
        {
            p.Validate();
            var rules = Standards();
            void Toggle(string file, bool enabled)
            {
                if (!enabled) rules[file + ".md"] = "Nhóm quy tắc này đã tắt trong cấu hình game.";
            }
            Toggle("PERFORMANCE",p.performance);
            Toggle("MEMORY_MANAGEMENT",p.pool);
            Toggle("ASYNC_RULES",p.asyncSafety);
            Toggle("DATA_RULES",p.data);
            Toggle("TESTING_RULES",p.tests);
            Toggle("AI_WORKFLOW",p.workflow);
            if (p.reuse) rules["ARCHITECTURE.md"] += " Tra MODULE_CATALOG và ASSET_CATALOG trước khi tạo hệ thống hoặc prefab.";
            rules["CODING_STANDARDS.md"] += "\n\n## " + p.preset + "\n" + PresetGuide(p.preset)
                + "\n\n- Region " + (p.regions ? "bật" : "tắt")
                + "\n- Comment " + (p.vietnameseComments ? "tiếng Việt" : "English")
                + "\n- Tooltip " + (p.vietnameseTooltips ? "tiếng Việt" : "English")
                + "\n\n## Quy tắc riêng của game\n" + p.custom;
            rules["NAMING_CONVENTIONS.md"] += "\n\n- Prefix class " + (p.prefix.Length == 0 ? "(trống)" : p.prefix)
                + "\n- Namespace " + (p.useNamespace ? p.rootNamespace : "(tắt)")
                + "\n- Private " + (p.privateUnderscore ? "_" : "") + "camelCase"
                + "\n- Serialized " + (p.serializedUnderscore ? "_" : "") + "camelCase";
            return rules.ToDictionary(k => "CodingRules/" + k.Key, k => "# " + k.Key.Replace(".md","") + "\n\n" + k.Value + "\n");
        }
    }
}
