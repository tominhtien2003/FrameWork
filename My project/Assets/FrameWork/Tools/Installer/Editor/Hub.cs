using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace FrameWork.Installer
{
    public static partial class Hub
    {
        public static string Root => AssetDatabase.IsValidFolder("Assets/FrameWork")
            ? "Assets/FrameWork" : "Packages/com.framework.game";

        public static string[] Catalog() => AssetDatabase.FindAssets("", new[] { Root })
            .Select(AssetDatabase.GUIDToAssetPath).Where(p => !AssetDatabase.IsValidFolder(p))
            .Distinct().OrderBy(p => p, StringComparer.Ordinal).ToArray();

        [MenuItem("Tools/FrameWork/Asset Catalog")]
        static void ShowCatalog() => Debug.Log(string.Join("\n", Catalog().Select(path =>
            AssetDatabase.AssetPathToGUID(path) + "  " + path)));
    }
}
