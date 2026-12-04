using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows.Input;

namespace Voxline.Platform;

/// <summary>Listens for a configurable function key down/up globally.</summary>
public sealed class PushToTalkHook : IDisposable
{
    private const int WhKeyboardLl = 13;
    private const int WmKeyDown = 0x0100, WmKeyUp = 0x0101, WmSysKeyDown = 0x0104, WmSysKeyUp = 0x0105;
    private int _virtualKey = 0x78;
    private ModifierKeys _modifiers;
    private readonly HookProc _callback;
    private IntPtr _hook;
    private bool _pressed;
    public event EventHandler? Pressed;
    public event EventHandler? Released;
    public int VirtualKey { get => _virtualKey; set => _virtualKey = value; }
    public ModifierKeys Modifiers { get => _modifiers; set => _modifiers = value; }

    public PushToTalkHook() => _callback = HookCallback;
    public void Start()
    {
        if (_hook != IntPtr.Zero) return;
        _hook = SetWindowsHookEx(WhKeyboardLl, _callback, GetModuleHandle(null), 0);
        if (_hook == IntPtr.Zero) throw new Win32Exception(Marshal.GetLastWin32Error(), "Could not register the global shortcut.");
    }
    public void Stop()
    {
        if (_pressed) { _pressed = false; Released?.Invoke(this, EventArgs.Empty); }
        if (_hook != IntPtr.Zero) { UnhookWindowsHookEx(_hook); _hook = IntPtr.Zero; }
    }
    private IntPtr HookCallback(int code, IntPtr wParam, IntPtr lParam)
    {
        if (code >= 0)
        {
            var key = Marshal.ReadInt32(lParam);
            var msg = wParam.ToInt32();
            var isDown = msg == WmKeyDown || msg == WmSysKeyDown;
            var isUp = msg == WmKeyUp || msg == WmSysKeyUp;
            if (key == _virtualKey && isDown && !_pressed && HasRequiredModifiers())
            {
                _pressed = true;
                Pressed?.Invoke(this, EventArgs.Empty);
            }
            else if (key == _virtualKey && isUp && _pressed)
            {
                _pressed = false;
                Released?.Invoke(this, EventArgs.Empty);
            }
            else if (_pressed && isUp && IsRequiredModifier(key))
            {
                _pressed = false;
                Released?.Invoke(this, EventArgs.Empty);
            }
        }
        return CallNextHookEx(_hook, code, wParam, lParam);
    }
    public void Dispose()
    {
        Stop();
    }
    private delegate IntPtr HookProc(int code, IntPtr wParam, IntPtr lParam);
    private bool HasRequiredModifiers()
    {
        var current = ModifierKeys.None;
        if (IsKeyDown(0x11)) current |= ModifierKeys.Control;
        if (IsKeyDown(0x12)) current |= ModifierKeys.Alt;
        if (IsKeyDown(0x10)) current |= ModifierKeys.Shift;
        return ModifiersMatch(_modifiers, current);
    }
    public static bool ModifiersMatch(ModifierKeys required, ModifierKeys down) => (down & required) == required;
    private bool IsRequiredModifier(int key) =>
        (_modifiers.HasFlag(ModifierKeys.Control) && key is 0x11 or 0xA2 or 0xA3) ||
        (_modifiers.HasFlag(ModifierKeys.Alt) && key is 0x12 or 0xA4 or 0xA5) ||
        (_modifiers.HasFlag(ModifierKeys.Shift) && key is 0x10 or 0xA0 or 0xA1);
    private static bool IsKeyDown(int key) => (GetAsyncKeyState(key) & 0x8000) != 0;
    [DllImport("user32.dll", SetLastError = true)] private static extern IntPtr SetWindowsHookEx(int idHook, HookProc callback, IntPtr module, uint threadId);
    [DllImport("user32.dll")] private static extern bool UnhookWindowsHookEx(IntPtr hook);
    [DllImport("user32.dll")] private static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr wParam, IntPtr lParam);
    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)] private static extern IntPtr GetModuleHandle(string? moduleName);
    [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int virtualKey);
}
