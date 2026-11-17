using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

public sealed class ToolWindowSmokeTests
{
    [UnityTest]
    public IEnumerator AllToolMenusOpenAndRepaintWithoutExceptions()
    {
        var existing = new HashSet<int>(Resources.FindObjectsOfTypeAll<EditorWindow>().Select(window => window.GetInstanceID()));
        try
        {
            foreach (string name in new[] { "Game Debugger", "Reference Finder", "Missing Reference Scanner", "Collider Viewer",
                "Asset Size Viewer", "Pivot Preview & Wrapper", "Allocation Callsite Report", "UI Tools", "Quick Actions" })
            {
                Assert.IsTrue(EditorApplication.ExecuteMenuItem("Tools/FrameWork/" + name), "Không mở được menu: " + name);
                yield return null;
                foreach (var window in Resources.FindObjectsOfTypeAll<EditorWindow>())
                    if (!existing.Contains(window.GetInstanceID())) window.Repaint();
                yield return null;
                LogAssert.NoUnexpectedReceived();
            }
        }
        finally
        {
            foreach (var window in Resources.FindObjectsOfTypeAll<EditorWindow>())
                if (!existing.Contains(window.GetInstanceID())) window.Close();
        }
    }
}
