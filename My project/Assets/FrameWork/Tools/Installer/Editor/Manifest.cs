using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;

namespace FrameWork.Installer
{
    public static partial class Hub
    {
        [Serializable] public class Group
        {
            public string id, assembly;
            public string[] requires, packages, folders;
        }
        [Serializable] public class Manifest
        {
            public string version;
            public Group[] groups;
        }
        public static Manifest Read() => JsonUtility.FromJson<Manifest>(
            AssetDatabase.LoadAssetAtPath<TextAsset>(Root + "/Tools/Installer/Modules.json").text);

        public static string[] Resolve(params string[] groups)
        {
            var map = Read().groups.ToDictionary(x => x.id);
            var result = new List<string>();
            var visiting = new HashSet<string>();
            void Add(string id)
            {
                if (result.Contains(id)) return;
                if (!map.TryGetValue(id, out var group)) throw new ArgumentException(id);
                if (!visiting.Add(id)) throw new InvalidOperationException("Dependency cycle " + id);
                foreach (var dependency in group.requires) Add(dependency);
                visiting.Remove(id);
                result.Add(id);
            }
            foreach (var id in groups) Add(id);
            return result.ToArray();
        }
    }
}
