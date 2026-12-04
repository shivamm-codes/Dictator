using System.Windows;
using System.Windows.Controls;
using Voxline.Audio;
using Voxline.Platform;

namespace Voxline;

public partial class SettingsWindow : Window
{
    private readonly VoxlineSettings _settings;

    public SettingsWindow(VoxlineSettings settings)
    {
        InitializeComponent();
        _settings = settings;
        AppLanguagePicker.SelectedItem = AppLanguagePicker.Items.Cast<ComboBoxItem>()
            .FirstOrDefault(item => string.Equals(item.Tag?.ToString(), settings.AppLanguage, StringComparison.OrdinalIgnoreCase))
            ?? AppLanguagePicker.Items.Cast<ComboBoxItem>().First();
        ModelProviderPicker.SelectedItem = ModelProviderPicker.Items.Cast<ComboBoxItem>()
            .FirstOrDefault(item => string.Equals(item.Tag?.ToString(), settings.ModelProvider, StringComparison.OrdinalIgnoreCase))
            ?? ModelProviderPicker.Items.Cast<ComboBoxItem>().First();
        CloudConsent.IsChecked = settings.CloudAudioAllowed;
        ApiKeyStatus.Text = ApiKeyVault.HasKeyFor(settings.ModelProvider) ? "A key is encrypted and saved for this Windows account." : "No key saved for this provider.";
        AppLanguageService.Apply(this, settings.AppLanguage);
    }

    public string SelectedAppLanguage => (AppLanguagePicker.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "system";
    public string SelectedModelProvider => (ModelProviderPicker.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "local";

    private void AppLanguage_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (AppLanguagePicker is not null) AppLanguageService.Apply(this, SelectedAppLanguage);
    }

    private void ModelProvider_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ApiKeyStatus is null) return;
        ApiKeyStatus.Text = SelectedModelProvider == "local" ? "Local Whisper runs on this device and does not need an API key."
            : ApiKeyVault.HasKeyFor(SelectedModelProvider) ? "A saved key is ready; enable consent to use this provider." : "Test and save an API key to use this provider.";
        ApiKeyLabel.Text = SelectedModelProvider switch { "openai" => "OpenAI API key", "gemini" => "Google Gemini API key", "deepseek" => "DeepSeek API key", "claude" => "Anthropic Claude API key", _ => "API key (not needed for Local Whisper)" };
        CloudConsent.Content = SelectedModelProvider == "claude" ? "I agree to send the locally created transcript text to Claude for cleanup. API use may cost money." : $"I agree to send recordings to {SelectedModelProvider} for transcription. API use may cost money.";
    }

    private async void TestApiKey_Click(object sender, RoutedEventArgs e)
    {
        var provider = SelectedModelProvider;
        var key = ApiKeyField.Password.Trim();
        if (provider == "local") { ApiKeyStatus.Text = "Local Whisper does not need a key."; return; }
        if (string.IsNullOrWhiteSpace(key))
        {
            ApiKeyStatus.Text = "Paste your API key in the box first.";
            return;
        }

        var confirm = System.Windows.MessageBox.Show(
            $"This sends the entered key to {provider}’s API to check whether it works. It does not upload microphone audio. Continue?",
            "Check API key", System.Windows.MessageBoxButton.YesNo, System.Windows.MessageBoxImage.Information);
        if (confirm != System.Windows.MessageBoxResult.Yes) return;

        ApiKeyStatus.Text = "Checking the key with OpenAI…";
        try
        {
            await CloudProviderService.ValidateKeyAsync(provider, key);
            ApiKeyVault.SaveFor(provider, key);
            ApiKeyField.Clear();
            ApiKeyStatus.Text = "Key verified and encrypted for this Windows account. Save changes to enable OpenAI.";
        }
        catch (Exception ex) { ApiKeyStatus.Text = ex.Message; }
    }

    private void RemoveApiKey_Click(object sender, RoutedEventArgs e)
    {
        var provider = SelectedModelProvider;
        if (System.Windows.MessageBox.Show($"Remove the encrypted {provider} key from this PC?", "Remove API key", System.Windows.MessageBoxButton.YesNo, System.Windows.MessageBoxImage.Question) != System.Windows.MessageBoxResult.Yes) return;
        ApiKeyVault.DeleteFor(provider);
        ApiKeyField.Clear();
        CloudConsent.IsChecked = false;
        _settings.ModelProvider = "local";
        _settings.CloudAudioAllowed = false;
        SettingsStore.Save(_settings);
        if (SelectedModelProvider != "local")
            ModelProviderPicker.SelectedItem = ModelProviderPicker.Items.Cast<ComboBoxItem>().First();
        ApiKeyStatus.Text = "Saved API key removed. Local Whisper remains available.";
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedModelProvider != "local" && !ApiKeyVault.HasKeyFor(SelectedModelProvider))
        {
            ApiKeyStatus.Text = "Test and save a working key before selecting this provider.";
            return;
        }
        if (SelectedModelProvider != "local" && CloudConsent.IsChecked != true)
        {
            ApiKeyStatus.Text = "Agree to the cloud notice before enabling this provider.";
            return;
        }

        _settings.AppLanguage = SelectedAppLanguage;
        _settings.ModelProvider = SelectedModelProvider;
        _settings.ApiModel = SelectedModelProvider switch { "openai" => "gpt-transcribe", "gemini" => "gemini-3.5-transcribe", "deepseek" => "asr", _ => "" };
        _settings.CloudAudioAllowed = SelectedModelProvider != "local" && CloudConsent.IsChecked == true;
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
