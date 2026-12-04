using System.Windows;
using System.Windows.Input;

namespace Voxline;

public partial class ShortcutPickerWindow : Window
{
    private const ModifierKeys SupportedModifiers = ModifierKeys.Control | ModifierKeys.Alt | ModifierKeys.Shift;
    public Key SelectedKey { get; private set; } = Key.F9;
    public ModifierKeys SelectedModifiers { get; private set; }

    public ShortcutPickerWindow(Key currentKey, ModifierKeys currentModifiers)
    {
        InitializeComponent();
        SelectedKey = currentKey;
        SelectedModifiers = currentModifiers & SupportedModifiers;
        UpdateKeyLabel();
    }

    private void CaptureSurface_Loaded(object sender, RoutedEventArgs e) => Keyboard.Focus(CaptureSurface);

    private void Window_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (key == Key.Escape && Keyboard.Modifiers == ModifierKeys.None)
        {
            DialogResult = false;
            e.Handled = true;
            return;
        }

        var modifiers = Keyboard.Modifiers & SupportedModifiers;
        if (IsModifierKey(key))
        {
            SelectedModifiers = modifiers;
            UpdateKeyLabel();
            e.Handled = true;
            return;
        }

        if (!IsAllowedBaseKey(key, modifiers))
        {
            CaptureHint.Text = "Use F6–F12 by themselves, or add Ctrl, Alt, or Shift to another key.";
            e.Handled = true;
            return;
        }

        SelectedKey = key;
        SelectedModifiers = modifiers;
        DialogResult = true;
        e.Handled = true;
    }

    private void UpdateKeyLabel()
    {
        var parts = new List<string>();
        if (SelectedModifiers.HasFlag(ModifierKeys.Control)) parts.Add("Ctrl");
        if (SelectedModifiers.HasFlag(ModifierKeys.Alt)) parts.Add("Alt");
        if (SelectedModifiers.HasFlag(ModifierKeys.Shift)) parts.Add("Shift");
        parts.Add(SelectedKey.ToString());
        SelectedKeyLabel.Text = string.Join(" + ", parts);
    }

    public static bool IsAllowedBaseKey(Key key, ModifierKeys modifiers)
    {
        if (key is >= Key.F6 and <= Key.F12) return true;
        if (modifiers == ModifierKeys.None) return false;
        return key is not (Key.Escape or Key.Tab or Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt
            or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin or Key.System or Key.ImeProcessed or Key.DeadCharProcessed);
    }

    private static bool IsModifierKey(Key key) => key is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt or Key.LeftShift or Key.RightShift;
}
