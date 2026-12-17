using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;

namespace FrameWork.Installer
{
    public static partial class Hub
    {
        const string AgentStart = "<!-- FRAMEWORK_AGENTS_START -->";
        const string AgentEnd = "<!-- FRAMEWORK_AGENTS_END -->";

        public static string MergeDelegation(string original, string[] selected)
        {
            var ids = new HashSet<string>(selected);
            if (ids.Count == 0 || ids.Except(AgentNames).Any()) throw new ArgumentException("Select known agents.");
            int start = original.IndexOf(AgentStart, StringComparison.Ordinal);
            int end = original.IndexOf(AgentEnd, StringComparison.Ordinal);
            if ((start < 0) != (end < 0) || end < start ||
                start != original.LastIndexOf(AgentStart,StringComparison.Ordinal) ||
                end != original.LastIndexOf(AgentEnd,StringComparison.Ordinal))
                throw new InvalidOperationException("Invalid FRAMEWORK_AGENTS markers");

            // Refuse nested or overlapping managed sections instead of deleting coding rules.
            if (start >= 0)
            {
                const string rulesStart = "<!-- FRAMEWORK_RULES_START -->";
                const string rulesEnd = "<!-- FRAMEWORK_RULES_END -->";
                int ruleOpen = original.IndexOf(rulesStart, StringComparison.Ordinal);
                int ruleClose = original.IndexOf(rulesEnd, StringComparison.Ordinal);
                bool malformed = (ruleOpen < 0) != (ruleClose < 0) || ruleClose < ruleOpen ||
                    ruleOpen != original.LastIndexOf(rulesStart, StringComparison.Ordinal) ||
                    ruleClose != original.LastIndexOf(rulesEnd, StringComparison.Ordinal);
                if (malformed || (ruleOpen >= 0 && ruleOpen < end && ruleClose > start))
                    throw new InvalidOperationException("Overlapping or invalid FRAMEWORK_RULES markers");
            }

            var rules = AssetDatabase.LoadAssetAtPath<TextAsset>(Root + "/Tools/Installer/Agents/Delegation.txt");
            var lines = new List<string> { AgentStart, "## Điều phối agent game", "" };
            foreach (string line in rules.text.Replace("\r\n","\n").TrimEnd().Split('\n'))
            {
                if (!line.StartsWith("| ") || line.StartsWith("| Nhiệm vụ ") || line.StartsWith("| --- ")) { lines.Add(line); continue; }
                var cells = line.Split('|');
                var roles = cells[2].Split('→').Select(s => s.Trim()).Where(ids.Contains).ToArray();
                lines.Add("|" + cells[1] + "| " + (roles.Length == 0 ? "Lead" : string.Join(" → ",roles)) + " |");
            }
            lines.Add(AgentEnd);
            string nl = original.Contains("\r\n") ? "\r\n" : "\n";
            string block = string.Join(nl,lines);
            return start < 0 ? original + (original.Length > 0 ? nl + nl : "") + block + nl
                : original.Substring(0,start) + block + original.Substring(end + AgentEnd.Length);
        }
    }
}
