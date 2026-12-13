using UnityEngine.Scripting.APIUpdating;
using System;
using System.Runtime.CompilerServices;
using UnityEngine;

[assembly: InternalsVisibleTo("FrameWork.Localization.Editor")]

namespace FrameWork
{
    [CreateAssetMenu(menuName = "FrameWork/Localization Table", fileName = ResourceName)]
    [MovedFrom(true, sourceNamespace: "FrameWork", sourceAssembly: "FrameWork.Localization")]
    public sealed class LocalizationTable : ScriptableObject
    {
        public const string ResourceName = "FrameWorkLocalization";

        [Serializable]
        internal struct Entry
        {
            public string key;
            [TextArea] public string text;
        }

        [Serializable]
        internal sealed class Language
        {
            public SystemLanguage language;
            public TMPro.TMP_FontAsset font;
            public Entry[] entries = Array.Empty<Entry>();
        }

        [SerializeField] internal SystemLanguage defaultLanguage = SystemLanguage.English;
        [SerializeField] internal bool useSystemLanguage = true;
        [SerializeField] internal Language[] languages = Array.Empty<Language>();
    }
}
