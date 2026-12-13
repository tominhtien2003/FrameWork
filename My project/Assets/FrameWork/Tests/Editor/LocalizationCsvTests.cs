using System;
using FrameWork.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace FrameWork.Tests
{
    public sealed class LocalizationCsvTests
    {
        private const string Header = "key,English,Vietnamese\r\n";
        private LocalizationTable table;
        private int group;

        [SetUp]
        public void SetUp()
        {
            table = ScriptableObject.CreateInstance<LocalizationTable>();
            Undo.IncrementCurrentGroup();
            group = Undo.GetCurrentGroup();
        }

        [TearDown]
        public void TearDown()
        {
            Undo.FlushUndoRecordObjects();
            Undo.RevertAllDownToGroup(group);
            UnityEngine.Object.DestroyImmediate(table);
        }

        private void AssertTranslation(SystemLanguage language, string key, string expected)
        {
            using var serialized = new SerializedObject(table);
            var languages = serialized.FindProperty("languages");
            Assert.AreEqual(2, languages.arraySize);
            for (int i = 0; i < languages.arraySize; i++)
            {
                var column = languages.GetArrayElementAtIndex(i);
                if (column.FindPropertyRelative("language").intValue != (int)language) continue;
                var entries = column.FindPropertyRelative("entries");
                for (int row = 0; row < entries.arraySize; row++)
                {
                    var entry = entries.GetArrayElementAtIndex(row);
                    if (entry.FindPropertyRelative("key").stringValue != key) continue;
                    Assert.AreEqual(expected, entry.FindPropertyRelative("text").stringValue);
                    return;
                }
            }
            Assert.Fail($"Missing translation for {language} / {key}");
        }

        [Test]
        public void ImportPreservesEscapedQuotesCommasMultilineTextAndFollowingRows()
        {
            LocalizationCsv.Import(table, Header +
                "ui.intro,\"Hello, \"\"Hero\"\"\",\"Chào bạn\nMời chơi\"\r\n" +
                "ui.play,Play,Chơi\r\n");
            AssertTranslation(SystemLanguage.English, "ui.intro", "Hello, \"Hero\"");
            AssertTranslation(SystemLanguage.Vietnamese, "ui.intro", "Chào bạn\nMời chơi");
            AssertTranslation(SystemLanguage.English, "ui.play", "Play");
            AssertTranslation(SystemLanguage.Vietnamese, "ui.play", "Chơi");
        }

        [Test]
        public void UndoRestoresBothLanguageColumns()
        {
            LocalizationCsv.Import(table, Header + "ui.play,Play,Chơi");
            Undo.FlushUndoRecordObjects();
            Undo.IncrementCurrentGroup();
            int replacement = Undo.GetCurrentGroup();
            LocalizationCsv.Import(table, Header + "ui.play,Continue,Tiếp tục");
            Undo.FlushUndoRecordObjects();
            AssertTranslation(SystemLanguage.Vietnamese, "ui.play", "Tiếp tục");
            Undo.RevertAllDownToGroup(replacement);
            AssertTranslation(SystemLanguage.English, "ui.play", "Play");
            AssertTranslation(SystemLanguage.Vietnamese, "ui.play", "Chơi");
        }

        [TestCase(Header + "ui.play,Play,Chơi\r\nui.play,Again,Lại")]
        [TestCase(Header + "ui.play,\"Unterminated,Chơi")]
        [TestCase(Header + "ui.play,Missing column")]
        [TestCase("key,English,key\r\nui.play,Play,again")]
        [TestCase("key,English,English\r\nui.play,Play,Play")]
        public void InvalidCsvPreservesExistingTable(string csv)
        {
            LocalizationCsv.Import(table, Header + "ui.exit,Exit,Thoát");
            var before = EditorJsonUtility.ToJson(table);
            Assert.Throws<FormatException>(() => LocalizationCsv.Import(table, csv));
            Assert.AreEqual(before, EditorJsonUtility.ToJson(table));
            AssertTranslation(SystemLanguage.Vietnamese, "ui.exit", "Thoát");
        }
    }
}
