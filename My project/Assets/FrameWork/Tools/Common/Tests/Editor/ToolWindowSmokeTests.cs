using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

public sealed class ToolWindowSmokeTests
{
    [UnityTest]
    public IEnumerator AllToolMenusOpenAndRepaintWithoutExceptions()
    {
        var existing = new HashSet<EditorWindow>(Resources.FindObjectsOfTypeAll<EditorWindow>());
        try
        {
            foreach (string name in new[] { "Reference Finder", "Missing Reference Scanner", "Collider Viewer",
                "Asset Size Viewer", "Pivot Preview & Wrapper", "Allocation Callsite Report", "Replace Font", "Quick Actions" })
            {
                Assert.IsTrue(EditorApplication.ExecuteMenuItem("Tools/FrameWork/" + name), "Không mở được menu: " + name);
                yield return null;
                foreach (var window in Resources.FindObjectsOfTypeAll<EditorWindow>())
                    if (!existing.Contains(window)) window.Repaint();
                yield return null;
                LogAssert.NoUnexpectedReceived();
            }
        }
        finally
        {
            foreach (var window in Resources.FindObjectsOfTypeAll<EditorWindow>())
                if (!existing.Contains(window)) window.Close();
        }
    }
}
