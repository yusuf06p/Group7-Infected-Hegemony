#if UNITY_EDITOR_WIN
using System;
using System.Reflection;
using System.Runtime.InteropServices;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
internal static class FullscreenGameView
{
    const string Menu = "Hegemony/Tam ekran oyun görünümü (F11)";
    const BindingFlags Instance = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
    static readonly Type GameView = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
    static EditorWindow popup, previous;
    static bool held;

    static FullscreenGameView()
    {
        EditorApplication.update += Poll;
        EditorApplication.playModeStateChanged += state =>
        {
            if (state != PlayModeStateChange.ExitingPlayMode) return;
            held = false;
            Close();
        };
        AssemblyReloadEvents.beforeAssemblyReload += Close;
        EditorApplication.quitting += Close;
    }

    static void Poll()
    {
        if (!EditorApplication.isPlaying || EditorApplication.isCompiling) return;
        bool down = Input.GetKey(KeyCode.F11);
        if (down && !held) Toggle();
        held = down;
    }

    [MenuItem(Menu, true)]
    static bool CanToggle() => EditorApplication.isPlaying && !EditorApplication.isCompiling;

    [MenuItem(Menu)]
    static void Toggle()
    {
        if (!CanToggle()) return;
        var cursor = Cursor.lockState;
        bool visible = Cursor.visible;
        try
        {
            if (popup) { Close(); return; }
            var toolbar = GameView?.GetProperty("showToolbar", Instance);
            if (toolbar == null || !toolbar.CanWrite)
                throw new InvalidOperationException("Game View araç çubuğu bulunamadı.");

            previous = EditorWindow.focusedWindow;
            IntPtr owner = GetActiveWindow();
            var monitor = new MonitorInfo { size = Marshal.SizeOf<MonitorInfo>() };
            if (!GetMonitorInfo(MonitorFromWindow(owner, 2), ref monitor))
                throw new InvalidOperationException("Ekran boyutları okunamadı.");

            popup = (EditorWindow)ScriptableObject.CreateInstance(GameView);
            toolbar.SetValue(popup, false);
            // Free Aspect belongs to the temporary view. Leave the docked tab untouched.
            GameView.GetProperty("selectedSizeIndex", Instance)?.SetValue(popup, 0);
            var r = monitor.screen;
            float dpi = EditorGUIUtility.pixelsPerPoint;
            popup.position = new Rect(r.left / dpi, r.top / dpi, r.Width / dpi, r.Height / dpi);
            popup.ShowPopup();
            popup.Focus();
            // Unity can constrain a popup to the work area. Include the taskbar area too.
            IntPtr handle = GetActiveWindow();
            if (handle != IntPtr.Zero && handle != owner && EditorWindow.focusedWindow == popup)
                SetWindowPos(handle, IntPtr.Zero, r.left, r.top, r.Width, r.Height, 0x0040);
            popup.Repaint();
        }
        catch (Exception error)
        {
            Close();
            Debug.LogException(error);
        }
        finally
        {
            Cursor.lockState = cursor;
            Cursor.visible = visible;
        }
    }

    static void Close()
    {
        if (popup)
        {
            popup.Close();
            if (previous) previous.Focus();
        }
        popup = previous = null;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct Bounds
    {
        public int left, top, right, bottom;
        public int Width => right - left;
        public int Height => bottom - top;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct MonitorInfo
    {
        public int size;
        public Bounds screen, work;
        public uint flags;
    }

    [DllImport("user32.dll")] static extern IntPtr GetActiveWindow();
    [DllImport("user32.dll")] static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);
    [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW")]
    static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);
    [DllImport("user32.dll")]
    static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int w, int h, uint flags);
}
#endif
