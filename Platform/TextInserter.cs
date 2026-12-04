using System.Runtime.InteropServices;
using Clipboard = System.Windows.Clipboard;
using TextDataFormat = System.Windows.TextDataFormat;

namespace Voxline.Platform;

/// <summary>Pastes text into the currently focused app and restores the clipboard afterward.</summary>
public static class TextInserter
{
    private const uint InputKeyboard = 1;
    private const uint KeyUp = 0x0002;
    private const ushort VkControl = 0x11;
    private const ushort VkV = 0x56;

    public static async Task PasteAsync(string text, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        var previous = Clipboard.GetDataObject();
        Clipboard.SetText(text, TextDataFormat.UnicodeText);
        var inputs = new[]
        {
            Key(VkControl, 0), Key(VkV, 0), Key(VkV, KeyUp), Key(VkControl, KeyUp)
        };
        if (SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<Input>()) != inputs.Length)
        {
            if (previous is null) Clipboard.Clear(); else Clipboard.SetDataObject(previous, true);
            throw new InvalidOperationException("Windows could not paste into the active app.");
        }
        await Task.Delay(500, cancellationToken);
        if (previous is null) Clipboard.Clear(); else Clipboard.SetDataObject(previous, true);
    }

    private static Input Key(ushort key, uint flags) => new()
    {
        Type = InputKeyboard,
        Data = new InputUnion { Keyboard = new KeyboardInput { VirtualKey = key, Flags = flags } }
    };

    [StructLayout(LayoutKind.Sequential)]
    private struct Input { public uint Type; public InputUnion Data; }
    [StructLayout(LayoutKind.Explicit, Size = 32)]
    private struct InputUnion { [FieldOffset(0)] public KeyboardInput Keyboard; }
    [StructLayout(LayoutKind.Sequential)]
    private struct KeyboardInput { public ushort VirtualKey; public ushort Scan; public uint Flags; public uint Time; public IntPtr ExtraInfo; }
    [DllImport("user32.dll", SetLastError = true)] private static extern uint SendInput(uint count, Input[] inputs, int size);
}
