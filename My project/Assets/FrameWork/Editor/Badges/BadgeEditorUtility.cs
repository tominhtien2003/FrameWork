using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using FrameWork.Badges;
using UnityEditor;
using UnityEngine;

namespace FrameWork.Editor.Badges
{
    internal static class BadgeEditorUtility
    {
        internal const string CatalogPath = "Assets/FrameWork/Badges/Resources/BadgeCatalog.asset";
        internal const string KeysPath = "Assets/FrameWork/Badges/Generated/BadgeKeys.cs";

        private static readonly HashSet<string> Keywords = new HashSet<string>(StringComparer.Ordinal)
        {
            "abstract", "as", "base", "bool", "break", "byte", "case", "catch", "char", "checked", "class",
            "const", "continue", "decimal", "default", "delegate", "do", "double", "else", "enum", "event",
            "explicit", "extern", "false", "finally", "fixed", "float", "for", "foreach", "goto", "if",
            "implicit", "in", "int", "interface", "internal", "is", "lock", "long", "namespace", "new",
            "null", "object", "operator", "out", "override", "params", "private", "protected", "public",
            "readonly", "ref", "return", "sbyte", "sealed", "short", "sizeof", "stackalloc", "static",
            "string", "struct", "switch", "this", "throw", "true", "try", "typeof", "uint", "ulong",
            "unchecked", "unsafe", "ushort", "using", "virtual", "void", "volatile", "while",
            "__arglist", "__makeref", "__reftype", "__refvalue"
        };

        internal static BadgeCatalog DefaultCatalog => Resources.Load<BadgeCatalog>(BadgeCatalog.ResourcePath);

        [MenuItem("Tools/FrameWork/Badges/Setup Catalog")]
        internal static void SetupCatalog()
        {
            BadgeCatalog catalog = DefaultCatalog;
            if (catalog == null)
            {
                EnsureFolder("Assets/FrameWork/Badges/Resources");
                if (AssetDatabase.LoadMainAssetAtPath(CatalogPath) != null)
                {
                    EditorUtility.DisplayDialog("Badge Catalog", "Another asset already exists at " + CatalogPath, "OK");
                    return;
                }

                catalog = ScriptableObject.CreateInstance<BadgeCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
                Undo.RegisterCreatedObjectUndo(catalog, "Create Badge Catalog");
                AssetDatabase.SaveAssets();
            }

            Selection.activeObject = catalog;
            EditorGUIUtility.PingObject(catalog);
        }

        internal static void EnsureFolder(string path)
        {
            string[] parts = path.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }

        internal static string BuildKeysSource(IEnumerable<string> paths)
        {
            string[] keys = BadgeCatalog.GetAllKeys(paths);
            var identifiers = new Dictionary<string, string>(StringComparer.Ordinal);
            var body = new StringBuilder();
            foreach (string key in keys)
            {
                string identifier = key.Replace("/", "");
                if (identifier.Length == 0 || !IsIdentifierStart(identifier[0]))
                    throw new ArgumentException("Cannot generate a C# identifier from badge key: " + key);
                for (int i = 1; i < identifier.Length; i++)
                    if (!IsIdentifierPart(identifier[i]))
                        throw new ArgumentException("Use letters, digits and underscores in badge key segments: " + key);
                if (identifier == "BadgeKeys")
                    throw new ArgumentException("Badge key '" + key + "' conflicts with the generated BadgeKeys class name.");
                if (identifiers.TryGetValue(identifier, out string existing))
                    throw new ArgumentException("Badge keys '" + existing + "' and '" + key + "' both generate '" + identifier + "'. Rename one key.");
                identifiers.Add(identifier, key);
                body.Append("        public const string ");
                if (Keywords.Contains(identifier)) body.Append('@');
                body.Append(identifier).Append(" = \"").Append(key).Append("\";\n");
            }

            return "// Generated from the default BadgeCatalog. Use Generate Keys in its Inspector.\n" +
                   "namespace FrameWork.Badges\n{\n    public static class BadgeKeys\n    {\n" + body + "    }\n}\n";
        }

        internal static void GenerateKeys(BadgeCatalog catalog)
        {
            try
            {
                if (catalog != DefaultCatalog)
                    throw new InvalidOperationException("Generate keys from the default Resources/BadgeCatalog asset.");
                string source = BuildKeysSource(catalog.Paths);
                EnsureFolder("Assets/FrameWork/Badges/Generated");
                if (!File.Exists(KeysPath) || File.ReadAllText(KeysPath) != source)
                {
                    File.WriteAllText(KeysPath, source, new UTF8Encoding(false));
                    AssetDatabase.ImportAsset(KeysPath);
                }
                Debug.Log("BadgeKeys generated: " + KeysPath, catalog);
            }
            catch (Exception exception)
            {
                EditorUtility.DisplayDialog("Cannot Generate Badge Keys", exception.Message, "OK");
            }
        }

        private static bool IsIdentifierStart(char character) => character == '_' || char.IsLetter(character);
        private static bool IsIdentifierPart(char character) => IsIdentifierStart(character) || char.IsDigit(character);
    }
}
