using System.Windows;
using System.Windows.Input;

namespace Voxline;

public partial class ListeningWidget : Window
{
    private bool _hindi;
    public ListeningWidget() => InitializeComponent();

    public void SetAppLanguage(string language)
    {
        _hindi = AppLanguageService.IsHindi(language);
        WidgetTitle.Text = _hindi ? "सुन रहा है" : "LISTENING";
    }

    public void ShowListening(string hotkey)
    {
        WidgetTitle.Text = _hindi ? "सुन रहा है" : "LISTENING";
        WidgetSubtitle.Text = _hindi ? $"समाप्त करने के लिए {hotkey} छोड़ें" : $"Release {hotkey} to finish";
        WidgetMeter.Value = 0;
        var area = SystemParameters.WorkArea;
        Left = area.Right - Width - 24;
        Top = area.Bottom - Height - 28;
        if (!IsVisible) Show();
    }

    public void SetLevel(float level) => WidgetMeter.Value = Math.Clamp(level, 0, 1);

    public void ShowTranscribing()
    {
        WidgetTitle.Text = _hindi ? "ट्रांसक्राइब हो रहा है" : "TRANSCRIBING";
        WidgetSubtitle.Text = _hindi ? "आपके शब्द तैयार हो रहे हैं…" : "Working on your words…";
        WidgetMeter.IsIndeterminate = true;
    }

    public void HideWidget()
    {
        WidgetMeter.IsIndeterminate = false;
        Hide();
    }

    private void Widget_MouseLeftButtonDown(object sender, MouseButtonEventArgs e) => DragMove();
}
