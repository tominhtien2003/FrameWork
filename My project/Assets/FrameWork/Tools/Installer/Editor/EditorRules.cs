using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;

namespace FrameWork.Installer
{
    public static partial class Hub
    {
        public static string MergeEditorConfig(string original, CodingConfig p)
        {
            p.Validate();
            const string start = "# FRAMEWORK_STYLE_START", end = "# FRAMEWORK_STYLE_END";
            int a = original.IndexOf(start,StringComparison.Ordinal), b = original.IndexOf(end,StringComparison.Ordinal);
            if ((a < 0) != (b < 0) || a > b || a != original.LastIndexOf(start,StringComparison.Ordinal) ||
                b != original.LastIndexOf(end,StringComparison.Ordinal)) throw new InvalidOperationException("Invalid .editorconfig markers");
            string nl = original.Contains("\r\n") ? "\r\n" : "\n";
            var lines = new List<string> { start, "[Assets/0_Game/**/*.cs]", "indent_style = space", "indent_size = 4",
                "csharp_new_line_before_open_brace = all", "dotnet_naming_symbols.fw_methods.applicable_kinds = method, property",
                "dotnet_naming_style.fw_pascal.capitalization = pascal_case", "dotnet_naming_rule.fw_public.symbols = fw_methods",
                "dotnet_naming_rule.fw_public.style = fw_pascal", "dotnet_naming_rule.fw_public.severity = suggestion" };
            // EditorConfig cannot distinguish SerializeField from other private fields.
            if (p.privateUnderscore == p.serializedUnderscore)
                lines.AddRange(new[] { "dotnet_naming_symbols.fw_fields.applicable_kinds = field",
                    "dotnet_naming_symbols.fw_fields.applicable_accessibilities = private",
                    "dotnet_naming_style.fw_field.capitalization = camel_case",
                    "dotnet_naming_style.fw_field.required_prefix = " + (p.privateUnderscore ? "_" : ""),
                    "dotnet_naming_rule.fw_field.symbols = fw_fields","dotnet_naming_rule.fw_field.style = fw_field",
                    "dotnet_naming_rule.fw_field.severity = suggestion" });
            var block = string.Join(nl,lines) + nl + end;
            if (a >= 0) return original.Substring(0,a) + block + original.Substring(b + end.Length);
            int first = System.Text.RegularExpressions.Regex.Match(original, @"(?m)^[ \t]*\[").Index;
            if (first == 0 && !original.TrimStart().StartsWith("[")) first = original.Length;
            return original.Insert(first, (first > 0 && original[first-1] != '\n' ? nl : "") + block + nl);
        }
    }
}
