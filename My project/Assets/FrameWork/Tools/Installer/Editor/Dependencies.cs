using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;

namespace FrameWork.Installer
{
    public static partial class Hub
    {
        public static string[] Installed()
        {
            var assemblies = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetName().Name).ToArray();
            return Read().groups.Where(g => assemblies.Contains(g.assembly)).Select(g => g.id).ToArray();
        }

        public static string[] MissingPackages(string[] selected, string[] installed)
        {
            var ids = new HashSet<string>(installed.Select(p => p.Split('@')[0]));
            var required = Resolve(selected);
            return Read().groups.Where(g => required.Contains(g.id)).SelectMany(g => g.packages)
                .Distinct().Where(p => !ids.Contains(p)).ToArray();
        }

        public static string[] Dependencies(Snapshot scan)
        {
            var available = scan.packages.ToList();
            if (scan.assemblies.Contains("UniTask")) available.Add("com.cysharp.unitask");
            if (scan.assemblies.Contains("PrimeTween.Runtime")) available.Add("com.kyrylokuzyk.primetween");
            var selected = Installed();
            var report = MissingPackages(selected, available.ToArray()).Select(p => "Missing package " + p).ToList();
            report.AddRange(Resolve(selected).Except(selected).Select(id => "Missing group " + id));
            if (selected.Contains("Base"))
            {
                if (!scan.assemblies.Contains("Unity.TextMeshPro")) report.Add("Missing TMP assembly");
                if (!scan.packages.Any(p => p.StartsWith("com.cysharp.zstring@"))) report.Add("Optional ZString fallback");
                if (!AssetDatabase.FindAssets("t:TMP_Settings", new[] { "Assets" }).Any()) report.Add("Check TMP Essential Resources");
            }
            return report.ToArray();
        }
    }
}
