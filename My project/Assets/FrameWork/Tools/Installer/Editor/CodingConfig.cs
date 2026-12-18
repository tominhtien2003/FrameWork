using System;
using System.Collections.Generic;
using System.Linq;

namespace FrameWork.Installer
{
    public static partial class Hub
    {
        [Serializable]
        public sealed class CodingConfig
        {
            public int version = 1;
            public string preset = "Default", prefix = "", rootNamespace = "Game", custom = "";
            public bool useNamespace = true, regions = true, privateUnderscore = true, serializedUnderscore;
            public bool vietnameseComments = true, vietnameseTooltips = true;
            public bool performance = true, pool = true, asyncSafety = true, data = true, tests = true, workflow = true, reuse = true;

            public static bool Identifier(string text)
            {
                const string keywords = " abstract as base bool break byte case catch char checked class const continue decimal default delegate do double else enum event explicit extern false finally fixed float for foreach goto if implicit in int interface internal is lock long namespace new null object operator out override params private protected public readonly ref return sbyte sealed short sizeof stackalloc static string struct switch this throw true try typeof uint ulong unchecked unsafe ushort using virtual void volatile while ";
                return text != null && System.Text.RegularExpressions.Regex.IsMatch(text, @"\A[A-Za-z_][A-Za-z0-9_]{0,119}\z")
                    && !keywords.Contains(" " + text + " ");
            }

            public void Validate()
            {
                if (!Presets.Contains(preset) || version != 1 || prefix == null || (prefix.Length > 0 && !Identifier(prefix + "Probe"))
                    || (useNamespace && (rootNamespace == null || !rootNamespace.Split('.').All(Identifier)))
                    || custom == null || custom.Contains("\0") || custom.Length > 32000)
                    throw new ArgumentException("Invalid coding profile, namespace, prefix or custom text.");
            }

#if UNITY_EDITOR
            public static CodingConfig Parse(string json)
            {
                var profile = new CodingConfig { version = 0 };
                UnityEngine.JsonUtility.FromJsonOverwrite(json, profile);
                profile.Validate();
                return profile;
            }

            public const string Location = "ProjectSettings/FrameWorkCoding.json";
            public static CodingConfig Load() => System.IO.File.Exists(Location)
                ? Parse(System.IO.File.ReadAllText(Location)) : new CodingConfig();

            public void Save(string path = Location)
            {
                Validate();
                var temp = path + "." + Guid.NewGuid().ToString("N");
                try
                {
                    System.IO.File.WriteAllText(temp, UnityEngine.JsonUtility.ToJson(this,true));
                    if (System.IO.File.Exists(path)) System.IO.File.Replace(temp,path,temp + ".bak");
                    else System.IO.File.Move(temp,path);
                }
                finally { if (System.IO.File.Exists(temp)) System.IO.File.Delete(temp); }
            }
#endif
        }
    }
}
