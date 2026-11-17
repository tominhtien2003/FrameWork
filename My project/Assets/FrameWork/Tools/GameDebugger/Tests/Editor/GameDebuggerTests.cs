using FrameWork;
using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.EventSystems;

public sealed class DebuggerTestProvider : GameDebugProvider
{
    public int Executions;
    protected override void RegisterDebugCommands()
    {
        GameDebug.Command(this, "test", "Kiểm thử", "Tăng bộ đếm", () => Executions++);
    }
}

public sealed class GameDebuggerTests
{
    private GameObject root;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        yield return new EnterPlayMode();
        root = new GameObject("Đối tượng kiểm thử");
        GameDebug.ClearHistory();
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        if (root != null) UnityEngine.Object.Destroy(root);
        yield return null;
        yield return new ExitPlayMode();
    }

    private DebugCommand Find(string id)
    {
        foreach (var command in GameDebug.Commands)
            if (command.Id == id && command.Owner != null &&
                (command.Owner == root || command.Owner is Component component && component.gameObject == root)) return command;
        Assert.Fail("Không tìm thấy lệnh: " + id);
        return null;
    }

    [UnityTest]
    public IEnumerator ProviderRegistersDisablesAndReplacesCommands()
    {
        var provider = root.AddComponent<DebuggerTestProvider>();
        var old = Find("test");
        Assert.IsTrue(GameDebug.TryExecute(old, "", out _));
        Assert.AreEqual(1, provider.Executions);
        provider.enabled = false;
        Assert.IsFalse(GameDebug.TryExecute(old, "", out _));
        provider.enabled = true;
        var current = Find("test");
        Assert.AreNotSame(old, current);
        Assert.IsFalse(GameDebug.TryExecute(old, "", out _));
        provider.RefreshDebugCommands();
        Assert.IsFalse(GameDebug.TryExecute(current, "", out _));
        Assert.IsTrue(GameDebug.TryExecute(Find("test"), "", out _));
        UnityEngine.Object.Destroy(provider);
        yield return null;
        Assert.IsFalse(GameDebug.CanExecute(FindOrNull("test"), out _));
    }

    private DebugCommand FindOrNull(string id)
    {
        foreach (var command in GameDebug.Commands)
            if (command.Id == id && command.Owner != null && command.Owner is Component c && c.gameObject == root) return command;
        return null;
    }

    [UnityTest]
    public IEnumerator HistoryPreservesInputOwnerAndExceptionAndStaysBounded()
    {
        GameDebug.CommandInt(root, "throw", "Kiểm thử", "Lệnh lỗi", value => throw new InvalidOperationException("Lỗi thử nghiệm"));
        Assert.IsFalse(GameDebug.TryExecute(Find("throw"), "42", out _));
        var entry = GameDebug.History[0];
        Assert.AreEqual("42", entry.Input);
        Assert.AreEqual(root.name, entry.OwnerName);
        StringAssert.Contains("InvalidOperationException", entry.StackTrace);
        StringAssert.Contains("42", GameDebug.ExportHistory());
        GameDebug.Command(root, "ok", "Kiểm thử", "Lệnh thường", () => { });
        for (int i = 0; i < 105; i++) Assert.IsTrue(GameDebug.TryExecute(Find("ok"), "", out _));
        Assert.AreEqual(100, GameDebug.History.Count);
        GameDebug.ClearHistory();
        Assert.AreEqual(0, GameDebug.History.Count);
        yield return null;
    }

    [UnityTest]
    public IEnumerator InvalidInputAndMissingConfirmationDoNotRunCommands()
    {
        int count = 0;
        GameDebug.CommandFloat(root, "number", "Kiểm thử", "Giá trị", _ => count++, 1, 0, 2, requiresConfirmation: true);
        var command = Find("number");
        Assert.IsFalse(GameDebug.TryExecute(command, "1", out _));
        Assert.IsFalse(GameDebug.TryExecute(command, "NaN", out _, true));
        Assert.IsFalse(GameDebug.TryExecute(command, "3", out _, true));
        Assert.AreEqual(0, count);
        Assert.IsTrue(GameDebug.TryExecute(command, "1.5", out _, true));
        Assert.AreEqual(1, count);
        yield return null;
    }

    [UnityTest]
    public IEnumerator SessionResetRestoresActiveProvidersWithoutSceneReload()
    {
        root.AddComponent<DebuggerTestProvider>();
        var old = Find("test");
        typeof(GameDebug).GetMethod("ResetSession", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);
        Assert.IsFalse(GameDebug.CanExecute(old, out _));
        typeof(GameDebugProvider).GetMethod("RestoreProviders", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);
        Assert.IsTrue(GameDebug.TryExecute(Find("test"), "", out _));
        Assert.AreNotSame(old, Find("test"));
        yield return null;
    }

    [UnityTest]
    public IEnumerator WatchCanUnregisterDuringPollingWithoutReadingStaleEntries()
    {
        int staleReads = 0;
        GameDebug.Watch(root, "first", "Kiểm thử", "Giá trị đầu", () => { GameDebug.Unregister(root); return "xong"; });
        GameDebug.Watch(root, "second", "Kiểm thử", "Giá trị sau", () => { staleReads++; return "không được đọc"; });
        yield return new WaitForSecondsRealtime(0.3f);
        GameDebug.Poll();
        Assert.AreEqual(0, staleReads);
        foreach (var watch in GameDebug.Watches) Assert.AreNotEqual(root, watch.Owner);
    }

    [UnityTest]
    public IEnumerator DisabledOverlayCannotLockInputAndHideReleasesImmediately()
    {
        var overlay = root.AddComponent<GameDebugOverlay>();
        overlay.enabled = false;
        overlay.Show();
        Assert.IsFalse(GameDebug.IsInputBlocked);
        overlay.enabled = true;
        overlay.Show();
        Assert.IsTrue(GameDebug.IsInputBlocked);
        overlay.Hide();
        Assert.IsFalse(GameDebug.IsInputBlocked);
        root.SetActive(false);
        overlay.Show();
        Assert.IsFalse(GameDebug.IsInputBlocked);
        yield return null;
    }

    [UnityTest]
    public IEnumerator NewlyCreatedEventSystemIsBlockedWithoutScanningTheWholeScene()
    {
        var overlay = root.AddComponent<GameDebugOverlay>();
        overlay.Show();
        var host = new GameObject("EventSystem tạo sau khi mở debug");
        host.transform.SetParent(root.transform);
        var system = host.AddComponent<EventSystem>();
        EventSystem.current = system;
        var module = host.AddComponent<StandaloneInputModule>();
        yield return null;
        Assert.IsFalse(module.enabled);
        overlay.Hide();
        Assert.IsTrue(module.enabled);
    }

    [UnityTest]
    public IEnumerator OverlayRestoresInputOnlyAfterLastOverlayCloses()
    {
        var target = root.AddComponent<AudioListener>();
        var inactive = root.AddComponent<Light>();
        inactive.enabled = false;
        var first = root.AddComponent<GameDebugOverlay>();
        var secondHost = new GameObject("Bảng debug thứ hai");
        secondHost.transform.SetParent(root.transform);
        var second = secondHost.AddComponent<GameDebugOverlay>();
        secondHost.AddComponent<EventSystem>();
        var module = secondHost.AddComponent<StandaloneInputModule>();
        var field = typeof(GameDebugOverlay).GetField("gameplayInputTargets", BindingFlags.Instance | BindingFlags.NonPublic);
        field.SetValue(first, new Behaviour[] { target, inactive });
        field.SetValue(second, new Behaviour[] { target });
        first.Show(); second.Show();
        Assert.IsTrue(GameDebug.IsInputBlocked);
        Assert.IsFalse(target.enabled);
        Assert.IsFalse(module.enabled);
        first.Hide();
        yield return null;
        Assert.IsFalse(target.enabled);
        Assert.IsTrue(GameDebug.IsInputBlocked);
        second.enabled = false;
        Assert.IsTrue(target.enabled);
        Assert.IsFalse(inactive.enabled);
        Assert.IsFalse(GameDebug.IsInputBlocked);
        Assert.IsTrue(module.enabled);
    }
}
