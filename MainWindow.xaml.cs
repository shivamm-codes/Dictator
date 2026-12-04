using System.Windows;
using System.Windows.Media;
using System.IO;
using System.Windows.Controls;
using System.Windows.Input;
using Voxline.Audio;
using Voxline.Platform;
using Forms = System.Windows.Forms;
using MediaColor = System.Windows.Media.Color;

namespace Voxline;

public partial class MainWindow : Window
{
    private readonly PushToTalkHook _hook = new();
    private readonly MicrophoneRecorder _recorder = new();
    private readonly LocalWhisperEngine _transcriber = new();
    private readonly ListeningWidget _widget = new();
    private readonly Forms.NotifyIcon _tray = new();
    private bool _isRecording;
    private bool _exitRequested;
    private int _dictationCount;
    private Key _currentHotkey = Key.F9;
    private ModifierKeys _currentModifiers = ModifierKeys.None;
    private readonly VoxlineSettings _settings = new();

    public MainWindow()
    {
        InitializeComponent();
        var loadedSettings = SettingsStore.Load();
        _settings.Hotkey = loadedSettings.Hotkey;
        _settings.HotkeyModifiers = loadedSettings.HotkeyModifiers;
        _settings.Language = loadedSettings.Language;
        _settings.AppLanguage = loadedSettings.AppLanguage;
        _settings.ModelProvider = loadedSettings.ModelProvider;
        _settings.ApiModel = loadedSettings.ApiModel;
        _settings.CloudAudioAllowed = loadedSettings.CloudAudioAllowed;
        _settings.InstagramUrl = string.IsNullOrWhiteSpace(loadedSettings.InstagramUrl) ? "https://www.instagram.com/shivamm.codes/" : loadedSettings.InstagramUrl;
        _settings.LinkedInUrl = string.IsNullOrWhiteSpace(loadedSettings.LinkedInUrl) ? "https://www.linkedin.com/in/shivammcodes/" : loadedSettings.LinkedInUrl;
        _settings.GitHubUrl = string.IsNullOrWhiteSpace(loadedSettings.GitHubUrl) ? "https://github.com/shivamm-codes" : loadedSettings.GitHubUrl;
        _settings.EmailAddress = string.IsNullOrWhiteSpace(loadedSettings.EmailAddress) ? "shivamm.codes@gmail.com" : loadedSettings.EmailAddress;
        SettingsStore.Save(_settings);
        if (!Enum.TryParse(_settings.Hotkey, true, out _currentHotkey)) _currentHotkey = Key.F9;
        if (!Enum.TryParse(_settings.HotkeyModifiers, true, out _currentModifiers)) _currentModifiers = ModifierKeys.None;
        _currentModifiers &= ModifierKeys.Control | ModifierKeys.Alt | ModifierKeys.Shift;
        if (!ShortcutPickerWindow.IsAllowedBaseKey(_currentHotkey, _currentModifiers))
        {
            _currentHotkey = Key.F9;
            _currentModifiers = ModifierKeys.None;
        }
        _settings.Hotkey = _currentHotkey.ToString();
        _settings.HotkeyModifiers = _currentModifiers.ToString();
        _hook.VirtualKey = KeyInterop.VirtualKeyFromKey(_currentHotkey);
        _hook.Modifiers = _currentModifiers;
        _transcriber.Language = string.IsNullOrWhiteSpace(_settings.Language) ? "auto" : _settings.Language;
        var languageItem = LanguagePicker.Items.Cast<ComboBoxItem>()
            .FirstOrDefault(item => string.Equals(item.Tag?.ToString(), _settings.Language, StringComparison.OrdinalIgnoreCase));
        LanguagePicker.SelectedItem = languageItem ?? (ComboBoxItem)LanguagePicker.Items[0];
        _settings.Language = ((ComboBoxItem)LanguagePicker.SelectedItem).Tag?.ToString() ?? "auto";
        _transcriber.Language = _settings.Language;
        LanguagePicker.SelectionChanged += LanguagePicker_SelectionChanged;
        AppLanguageService.Apply(this, _settings.AppLanguage);
        var iconPath = Path.Combine(AppContext.BaseDirectory, "Assets", "voxline.ico");
        _tray.Icon = File.Exists(iconPath) ? new System.Drawing.Icon(iconPath) : System.Drawing.SystemIcons.Application;
        UpdateHotkeyLabels();
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("Open Dictator", null, (_, _) => Dispatcher.Invoke(ShowFromTray));
        menu.Items.Add("Exit", null, (_, _) => Dispatcher.Invoke(ExitApp));
        _tray.ContextMenuStrip = menu;
        _tray.DoubleClick += (_, _) => Dispatcher.Invoke(ShowFromTray);
        _tray.Visible = true;
        UpdateEngineLabel();
        _recorder.AudioLevelChanged += (_, level) => Dispatcher.InvokeAsync(() =>
        {
            MicLevelMeter.Value = level;
            if (_isRecording) _widget.SetLevel(level);
            MicLevelLabel.Text = Ui($"MIC LEVEL · {Math.Round(level * 100)}%", $"माइक स्तर · {Math.Round(level * 100)}%");
            MicLevelLabel.Foreground = new SolidColorBrush(level > 0.015f
                ? MediaColor.FromRgb(101, 240, 194)
                : MediaColor.FromRgb(112, 131, 156));
        });
        _hook.Pressed += (_, _) => Dispatcher.InvokeAsync(StartRecording);
        _hook.Released += (_, _) => Dispatcher.InvokeAsync(StopRecording);
        _hook.Start();
        if (!ShouldUseCloud && !_transcriber.ModelReady) _ = PrepareModelAsync();
        Closed += (_, _) => Cleanup();
    }

    private async Task PrepareModelAsync()
    {
        try
        {
            await Task.Run(() => _transcriber.EnsureModelAsync());
            UpdateEngineLabel();
            if (!_isRecording && StateLabel.Text == "READY WHEN YOU ARE")
                FooterStatus.Text = Ui("Ready · local speech recognition · audio stays on this device", "तैयार · लोकल स्पीच पहचान · ऑडियो इसी डिवाइस पर रहता है");
        }
        catch (Exception ex)
        {
            EngineLabel.Text = Ui("MODEL DOWNLOAD ISSUE", "मॉडल डाउनलोड में समस्या");
            if (!_isRecording && StateLabel.Text == "READY WHEN YOU ARE")
                FooterStatus.Text = $"Couldn’t prepare the local model. Connect to the internet and retry: {ex.Message}";
        }
    }

    private void StartRecording()
    {
        if (_isRecording) return;
        try
        {
            _recorder.Start();
            _isRecording = true;
            StateLabel.Text = Ui($"RECORDING · RELEASE {FormatHotkey()} TO FINISH", $"रिकॉर्डिंग · समाप्त करने के लिए {FormatHotkey()} छोड़ें");
            StateLabel.Foreground = new SolidColorBrush(MediaColor.FromRgb(101, 240, 194));
            MicHalo.Fill = new SolidColorBrush(MediaColor.FromRgb(25, 74, 69));
            MicOuterRing.Stroke = new SolidColorBrush(MediaColor.FromRgb(101, 240, 194));
            MicOuterRing.StrokeThickness = 3;
            MicLevelMeter.Value = 0;
            MicLevelLabel.Text = Ui("MIC LEVEL · LISTENING", "माइक स्तर · सुन रहा है");
            FooterStatus.Text = Ui("Recording from your default microphone…", "डिफ़ॉल्ट माइक से रिकॉर्ड हो रहा है…");
            _widget.ShowListening(FormatHotkey());
        }
        catch (Exception ex)
        {
            FooterStatus.Text = Ui($"Couldn’t start microphone: {ex.Message}", $"माइक शुरू नहीं हो सका: {ex.Message}");
        }
    }

    private async void StopRecording()
    {
        if (!_isRecording) return;
        _isRecording = false;
        try
        {
            var wav = _recorder.Stop();
            MicLevelMeter.Value = 0;
            MicLevelLabel.Text = Ui("MIC LEVEL · PAUSED", "माइक स्तर · रुका हुआ");
            StateLabel.Text = Ui("TRANSCRIBING ON THIS DEVICE", "इस डिवाइस पर ट्रांसक्राइब हो रहा है");
            StateLabel.Foreground = new SolidColorBrush(MediaColor.FromRgb(246, 200, 106));
            MicHalo.Fill = new SolidColorBrush(MediaColor.FromRgb(32, 54, 74));
            _widget.ShowTranscribing();
            string transcript;
            if (ShouldUseCloud && _settings.ModelProvider != "claude")
            {
                var provider = _settings.ModelProvider;
                var apiKey = ApiKeyVault.LoadFor(provider);
                if (string.IsNullOrWhiteSpace(apiKey)) throw new InvalidOperationException($"The {provider} API key is missing. Open Settings and save a key.");
                StateLabel.Text = $"SENDING TO {provider.ToUpperInvariant()}";
                FooterStatus.Text = $"Sending this recording to {provider} for transcription…";
                transcript = await CloudProviderService.TranscribeAsync(provider, apiKey, _settings.ApiModel, _settings.Language, wav);
            }
            else
            {
                FooterStatus.Text = _transcriber.ModelReady
                    ? Ui("Working locally on your recording…", "रिकॉर्डिंग पर इसी डिवाइस में काम हो रहा है…")
                    : Ui("First use: downloading the local speech model (about 150 MB)…", "पहली बार लोकल स्पीच मॉडल डाउनलोड हो रहा है (लगभग 150 MB)…");
                transcript = await Task.Run(() => _transcriber.TranscribeAsync(wav));
                if (ShouldUseCloud && _settings.ModelProvider == "claude" && !string.IsNullOrWhiteSpace(transcript))
                {
                    var key = ApiKeyVault.LoadFor("claude");
                    if (!string.IsNullOrWhiteSpace(key)) { FooterStatus.Text = "Sending transcript text to Claude for cleanup…"; try { transcript = await CloudProviderService.PolishWithClaudeAsync(key, transcript); } catch (Exception cleanupError) { FooterStatus.Text = $"Claude cleanup unavailable; keeping local transcript. {cleanupError.Message}"; } }
                }
            }
            TranscriptPreview.Text = string.IsNullOrWhiteSpace(transcript)
                ? string.Empty
                : transcript;
            TranscriptHint.Text = string.IsNullOrWhiteSpace(transcript)
                ? Ui("No speech detected. Try speaking a little closer to the mic.", "बोलना सुनाई नहीं दिया। माइक के थोड़ा पास बोलें।")
                : Ui("Transcript inserted. You can edit it here too.", "ट्रांसक्रिप्ट जोड़ दिया गया। आप इसे यहाँ बदल सकते हैं।");
            if (!string.IsNullOrWhiteSpace(transcript))
            {
                await TextInserter.PasteAsync(transcript);
                _dictationCount++;
                UpdateEngineLabel();
                FooterStatus.Text = ShouldUseCloud
                    ? (_settings.ModelProvider == "claude" ? "Transcript pasted. Audio was processed locally; text was sent to Claude." : $"Transcript pasted. The recording was sent to {_settings.ModelProvider} for transcription.")
                    : Ui("Transcript pasted into the active app. Audio was discarded.", "ट्रांसक्रिप्ट सक्रिय ऐप में पेस्ट किया। ऑडियो हटा दिया गया।");
            }
            else
            {
                FooterStatus.Text = Ui("No words were recognized. Audio was discarded.", "कोई शब्द पहचान में नहीं आए। ऑडियो हटा दिया गया।");
            }
            StateLabel.Text = Ui("READY WHEN YOU ARE", "जब आप तैयार हों");
            StateLabel.Foreground = new SolidColorBrush(MediaColor.FromRgb(147, 164, 188));
            MicOuterRing.Stroke = new SolidColorBrush(MediaColor.FromRgb(44, 70, 86));
            MicOuterRing.StrokeThickness = 1;
        }
        catch (Exception ex)
        {
            FooterStatus.Text = Ui($"Couldn’t transcribe: {ex.Message}", $"ट्रांसक्राइब नहीं हो सका: {ex.Message}");
            StateLabel.Text = Ui("READY WHEN YOU ARE", "जब आप तैयार हों");
            StateLabel.Foreground = new SolidColorBrush(MediaColor.FromRgb(147, 164, 188));
        }
        finally { _widget.HideWidget(); }
    }

    private void Dashboard_Click(object sender, RoutedEventArgs e) =>
        FooterStatus.Text = Ui($"Dashboard · {_dictationCount} dictation{(_dictationCount == 1 ? "" : "s")} this session.", $"डैशबोर्ड · इस सत्र में {_dictationCount} डिक्टेशन।");
    private void Shortcut_Click(object sender, RoutedEventArgs e)
    {
        var picker = new ShortcutPickerWindow(_currentHotkey, _currentModifiers) { Owner = this };
        AppLanguageService.Apply(picker, _settings.AppLanguage);
        _hook.Stop();
        bool? result;
        try { result = picker.ShowDialog(); }
        finally { _hook.Start(); }
        if (result != true) return;
        _currentHotkey = picker.SelectedKey;
        _currentModifiers = picker.SelectedModifiers;
        _settings.Hotkey = _currentHotkey.ToString();
        _settings.HotkeyModifiers = _currentModifiers.ToString();
        _hook.VirtualKey = KeyInterop.VirtualKeyFromKey(_currentHotkey);
        _hook.Modifiers = _currentModifiers;
        SettingsStore.Save(_settings);
        UpdateHotkeyLabels();
        FooterStatus.Text = Ui($"Push-to-talk key saved as {_currentHotkey}.", $"पुश-टू-टॉक कुंजी {_currentHotkey} सहेजी गई।");
    }

    private void LanguagePicker_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (LanguagePicker.SelectedItem is not ComboBoxItem item || item.Tag is not string language) return;
        _settings.Language = language;
        _transcriber.Language = language;
        SettingsStore.Save(_settings);
        if (!_isRecording) FooterStatus.Text = language == "auto"
            ? Ui("Language set to automatic detection. Audio stays on this device.", "भाषा स्वतः पहचानने के लिए सेट हुई। ऑडियो इसी डिवाइस पर रहता है।")
            : Ui($"Language set to {item.Content}. Audio stays on this device.", $"भाषा {item.Content} पर सेट हुई। ऑडियो इसी डिवाइस पर रहता है।");
    }

    private void TranscriptPreview_TextChanged(object sender, TextChangedEventArgs e) =>
        TranscriptPlaceholder.Visibility = string.IsNullOrWhiteSpace(TranscriptPreview.Text)
            ? Visibility.Visible
            : Visibility.Collapsed;

    private void Model_Click(object sender, RoutedEventArgs e) => Settings_Click(sender, e);

    private void Settings_Click(object sender, RoutedEventArgs e)
    {
        var settingsWindow = new SettingsWindow(_settings) { Owner = this };
        _hook.Stop();
        bool? result;
        try { result = settingsWindow.ShowDialog(); }
        finally { _hook.Start(); }
        if (result != true)
        {
            UpdateEngineLabel();
            UpdateHotkeyLabels();
            if (!ShouldUseCloud && !_transcriber.ModelReady) _ = PrepareModelAsync();
            return;
        }

        _settings.AppLanguage = settingsWindow.SelectedAppLanguage;
        _settings.ModelProvider = settingsWindow.SelectedModelProvider;
        _settings.CloudAudioAllowed = settingsWindow.SelectedModelProvider != "local";
        _settings.ApiModel = settingsWindow.SelectedModelProvider switch { "openai" => "gpt-transcribe", "gemini" => "gemini-3.5-transcribe", "deepseek" => "asr", _ => "" };
        SettingsStore.Save(_settings);
        AppLanguageService.Apply(this, _settings.AppLanguage);
        UpdateEngineLabel();
        UpdateHotkeyLabels();
        if (!ShouldUseCloud && !_transcriber.ModelReady) _ = PrepareModelAsync();
        FooterStatus.Text = Ui("Settings saved on this device.", "सेटिंग्स इसी डिवाइस पर सहेजी गईं।");
    }

    private void UpdateHotkeyLabels()
    {
        var hotkey = FormatHotkey();
        _widget.SetAppLanguage(_settings.AppLanguage);
        HotkeyHint.Text = Ui($"Hold {hotkey} while you speak · release to paste", $"बोलते समय {hotkey} दबाकर रखें · पेस्ट करने के लिए छोड़ें");
        HotkeyBadge.Text = hotkey;
        _tray.Text = Ui($"Dictator · hold {hotkey} to dictate", $"Dictator · डिक्टेशन के लिए {hotkey} दबाकर रखें");
    }

    private string FormatHotkey()
    {
        var parts = new List<string>();
        if (_currentModifiers.HasFlag(ModifierKeys.Control)) parts.Add("Ctrl");
        if (_currentModifiers.HasFlag(ModifierKeys.Alt)) parts.Add("Alt");
        if (_currentModifiers.HasFlag(ModifierKeys.Shift)) parts.Add("Shift");
        parts.Add(_currentHotkey.ToString());
        return string.Join(" + ", parts);
    }

    private bool ShouldUseCloud => !string.Equals(_settings.ModelProvider, "local", StringComparison.OrdinalIgnoreCase)
        && _settings.CloudAudioAllowed && ApiKeyVault.HasKeyFor(_settings.ModelProvider);
    private string Ui(string english, string hindi) => AppLanguageService.IsHindi(_settings.AppLanguage) ? hindi : english;
    private void UpdateEngineLabel() => EngineLabel.Text = ShouldUseCloud
        ? $"{_settings.ModelProvider.ToUpperInvariant()} READY"
        : _transcriber.ModelReady ? Ui("LOCAL MODEL READY", "लोकल मॉडल तैयार") : Ui("PREPARING LOCAL MODEL", "लोकल मॉडल तैयार हो रहा है");

    private void HideToTray_Click(object sender, RoutedEventArgs e) => Hide();
    private void ShowFromTray() { Show(); WindowState = WindowState.Normal; Activate(); }
    private void ExitApp() { _exitRequested = true; Close(); }
    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        if (!_exitRequested) { e.Cancel = true; Hide(); }
        base.OnClosing(e);
    }
    private void Cleanup() { _hook.Dispose(); _recorder.Dispose(); _widget.Close(); _tray.Visible = false; _tray.Dispose(); }
}
