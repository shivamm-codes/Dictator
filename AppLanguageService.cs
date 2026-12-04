using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Voxline;

public static class AppLanguageService
{
    private static readonly Dictionary<string, string> Hindi = new(StringComparer.Ordinal)
    {
        ["Settings"] = "सेटिंग्स", ["SETTINGS"] = "सेटिंग्स", ["Make Dictator yours"] = "Dictator को अपने अनुसार बनाएँ",
        ["Language, model choices, and ways to reach us."] = "भाषा, मॉडल विकल्प और संपर्क जानकारी।",
        ["1  ·  APP LANGUAGE"] = "१  ·  ऐप की भाषा", ["Choose the language used for Dictator’s buttons and menus."] = "Dictator के बटन और मेनू की भाषा चुनें।",
        ["System default"] = "सिस्टम डिफ़ॉल्ट", ["English"] = "अंग्रेज़ी", ["2  ·  SPEECH MODEL"] = "२  ·  स्पीच मॉडल",
        ["Choose on-device Whisper or use OpenAI’s speech-to-text API."] = "डिवाइस पर Whisper चुनें या OpenAI स्पीच-टू-टेक्स्ट API का उपयोग करें।",
        ["Whisper Base · on this device"] = "Whisper Base · इसी डिवाइस पर", ["OpenAI · gpt-transcribe"] = "OpenAI · gpt-transcribe",
        ["OpenAI API key"] = "OpenAI API कुंजी", ["Test key & save securely"] = "कुंजी जाँचें और सुरक्षित सहेजें", ["Remove saved key"] = "सहेजी कुंजी हटाएँ",
        ["Choose OpenAI or use OpenAI speech-to-text"] = "OpenAI स्पीच-टू-टेक्स्ट चुनें",
        ["I agree to send my recordings to OpenAI for transcription. API use may cost money."] = "मैं ट्रांसक्रिप्शन के लिए अपनी रिकॉर्डिंग OpenAI को भेजने की सहमति देता/देती हूँ। API उपयोग पर शुल्क लग सकता है।",
        ["Check with a parent or guardian before using a paid API key. Local Whisper remains available without a key."] = "भुगतान वाली API कुंजी इस्तेमाल करने से पहले अभिभावक से पूछें। लोकल Whisper बिना कुंजी के उपलब्ध है।",
        ["An API key is encrypted and saved for this Windows account."] = "API कुंजी इस Windows खाते के लिए एन्क्रिप्ट करके सहेजी गई है।",
        ["No API key saved."] = "कोई API कुंजी सहेजी नहीं है।", ["API key was removed. Local Whisper is still available."] = "API कुंजी हटा दी गई। लोकल Whisper अभी भी उपलब्ध है।",
        ["SENDING TO OPENAI"] = "OpenAI को भेजा जा रहा है", ["TRANSCRIBING ON THIS DEVICE"] = "इस डिवाइस पर ट्रांसक्राइब हो रहा है",
        ["OPENAI API READY"] = "OpenAI API तैयार", ["MIC LEVEL · LISTENING"] = "माइक स्तर · सुन रहा है",
        ["MIC LEVEL · PAUSED"] = "माइक स्तर · रुका हुआ",
        ["3  ·  CONTACT & SOCIALS"] = "३  ·  संपर्क और सोशल मीडिया", ["Your contact links. Use full https:// links for social profiles."] = "आपकी संपर्क जानकारी। सोशल प्रोफ़ाइल के लिए पूरा https:// लिंक दें।",
        ["Instagram"] = "Instagram", ["GitHub"] = "GitHub", ["LinkedIn"] = "LinkedIn", ["Email"] = "ईमेल",
        ["Changes are saved on this device."] = "बदलाव इसी डिवाइस पर सहेजे जाते हैं।", ["Cancel"] = "रद्द करें", ["Save changes"] = "बदलाव सहेजें",
        ["VOXLINE"] = "VOXLINE", ["Your voice, in flow."] = "आपकी आवाज़, सहजता से।", ["LOCAL MODEL READY"] = "लोकल मॉडल तैयार",
        ["PREPARING LOCAL MODEL"] = "लोकल मॉडल तैयार हो रहा है", ["PUSH TO TALK"] = "बोलने के लिए दबाएँ", ["Speak. Let go. Done."] = "बोलें। छोड़ें। हो गया।",
        ["READY WHEN YOU ARE"] = "जब आप तैयार हों", ["MIC LEVEL · READY"] = "माइक स्तर · तैयार", ["DICTATION"] = "डिक्टेशन",
        ["Your words will appear here…"] = "आपके शब्द यहाँ दिखेंगे…", ["Speak naturally. Edit the text here if needed."] = "स्वाभाविक रूप से बोलें। ज़रूरत हो तो टेक्स्ट बदलें।",
        ["Home"] = "होम", ["Shortcut"] = "शॉर्टकट", ["MODEL"] = "मॉडल", ["Whisper Base"] = "Whisper Base",
        ["Hide to tray"] = "ट्रे में छिपाएँ", ["Auto detect"] = "स्वतः पहचानें",
        ["CHANGE YOUR SHORTCUT"] = "अपना शॉर्टकट बदलें", ["Choose a push-to-talk shortcut"] = "पुश-टू-टॉक शॉर्टकट चुनें",
        ["Press Escape to cancel"] = "रद्द करने के लिए Escape दबाएँ"
    };
    private static readonly Dictionary<string, string> ToEnglish = Hindi.GroupBy(pair => pair.Value, StringComparer.Ordinal)
        .ToDictionary(group => group.Key, group => group.First().Key, StringComparer.Ordinal);

    private static readonly Dictionary<string, Dictionary<string,string>> Other = new(StringComparer.OrdinalIgnoreCase)
    {
      ["es"] = new(StringComparer.Ordinal) { ["Settings"]="Configuración",["Make Dictator yours"]="Personaliza Dictator",["Language, model choices, and ways to reach us."]="Idioma, modelos y formas de contacto.",["1  ·  APP LANGUAGE"]="1  ·  IDIOMA DE LA APP",["System default"]="Predeterminado del sistema",["English"]="Inglés",["Español"]="Español",["Français"]="Francés",["हिन्दी"]="Hindi",["日本語"]="Japonés",["中文"]="Chino",["2  ·  SPEECH MODEL"]="2  ·  MODELO DE VOZ",["3  ·  CONTACT & SOCIALS"]="3  ·  CONTACTO Y REDES",["Save changes"]="Guardar cambios",["Cancel"]="Cancelar",["DICTATION"]="DICTADO",["Home"]="Inicio",["Shortcut"]="Atajo",["Dashboard"]="Panel",["Hide to tray"]="Ocultar en bandeja",["Your words will appear here…"]="Tus palabras aparecerán aquí…" },
      ["fr"] = new(StringComparer.Ordinal) { ["Settings"]="Paramètres",["Make Dictator yours"]="Personnalisez Dictator",["Language, model choices, and ways to reach us."]="Langue, modèles et moyens de contact.",["1  ·  APP LANGUAGE"]="1  ·  LANGUE DE L’APPLICATION",["System default"]="Langue du système",["English"]="Anglais",["Español"]="Espagnol",["Français"]="Français",["हिन्दी"]="Hindi",["日本語"]="Japonais",["中文"]="Chinois",["2  ·  SPEECH MODEL"]="2  ·  MODÈLE VOCAL",["3  ·  CONTACT & SOCIALS"]="3  ·  CONTACT ET RÉSEAUX",["Save changes"]="Enregistrer",["Cancel"]="Annuler",["DICTATION"]="DICTÉE",["Home"]="Accueil",["Shortcut"]="Raccourci",["Dashboard"]="Tableau de bord",["Hide to tray"]="Réduire dans la barre",["Your words will appear here…"]="Vos mots apparaîtront ici…" },
      ["hi"] = Hindi,
      ["ja"] = new(StringComparer.Ordinal) { ["Settings"]="設定",["Make Dictator yours"]="Dictatorをカスタマイズ",["Language, model choices, and ways to reach us."]="言語、モデル、連絡先を設定します。",["1  ·  APP LANGUAGE"]="1  ·  アプリの言語",["System default"]="システム設定",["English"]="英語",["Español"]="スペイン語",["Français"]="フランス語",["हिन्दी"]="ヒンディー語",["日本語"]="日本語",["中文"]="中国語",["2  ·  SPEECH MODEL"]="2  ·  音声モデル",["3  ·  CONTACT & SOCIALS"]="3  ·  連絡先とSNS",["Save changes"]="変更を保存",["Cancel"]="キャンセル",["DICTATION"]="音声入力",["Home"]="ホーム",["Shortcut"]="ショートカット",["Dashboard"]="ダッシュボード",["Hide to tray"]="トレイに隠す",["Your words will appear here…"]="ここに音声入力が表示されます…" },
      ["zh"] = new(StringComparer.Ordinal) { ["Settings"]="设置",["Make Dictator yours"]="自定义 Dictator",["Language, model choices, and ways to reach us."]="语言、模型和联系方式。",["1  ·  APP LANGUAGE"]="1  ·  应用语言",["System default"]="系统默认",["English"]="英语",["Español"]="西班牙语",["Français"]="法语",["हिन्दी"]="印地语",["日本語"]="日语",["中文"]="中文",["2  ·  SPEECH MODEL"]="2  ·  语音模型",["3  ·  CONTACT & SOCIALS"]="3  ·  联系方式与社交媒体",["Save changes"]="保存更改",["Cancel"]="取消",["DICTATION"]="听写",["Home"]="主页",["Shortcut"]="快捷键",["Dashboard"]="仪表板",["Hide to tray"]="隐藏到托盘",["Your words will appear here…"]="识别的文字会显示在这里…" }
    };

    public static bool IsHindi(string choice) => string.Equals(Resolve(choice), "hi", StringComparison.OrdinalIgnoreCase);

    public static string Resolve(string choice) => string.Equals(choice, "system", StringComparison.OrdinalIgnoreCase)
        ? (new[]{"hi","es","fr","ja","zh"}.Contains(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName) ? CultureInfo.CurrentUICulture.TwoLetterISOLanguageName : "en")
        : choice;

    public static void Apply(Window window, string choice)
    {
        var language = Resolve(choice);
        window.Title = Translate(window.Title, language);
        Visit(window, language);
    }

    public static string Translate(string value, bool hindi)
    {
        var english = ToEnglish.TryGetValue(value, out var normalized) ? normalized : value;
        return hindi && Hindi.TryGetValue(english, out var translated) ? translated : english;
    }

    public static string Translate(string value, string language)
    {
        var english = ToEnglish.TryGetValue(value, out var hindiEnglish) ? hindiEnglish : value;
        foreach (var translations in Other.Values)
        {
            var match = translations.FirstOrDefault(pair => string.Equals(pair.Value, value, StringComparison.Ordinal));
            if (match.Key is not null) { english = match.Key; break; }
        }
        if (string.Equals(language,"en",StringComparison.OrdinalIgnoreCase)) return english;
        if (string.Equals(language,"hi",StringComparison.OrdinalIgnoreCase)) return Hindi.TryGetValue(english, out var hindi) ? hindi : english;
        var map = Other.TryGetValue(language,out var found) ? found : null;
        return map is not null && map.TryGetValue(english,out var translated) ? translated : english;
    }

    private static void Visit(DependencyObject node, string language)
    {
        if (node is TextBlock text) text.Text = Translate(text.Text, language);
        if (node is ContentControl content && content.Content is string value) content.Content = Translate(value, language);
        if (node is System.Windows.Controls.ToolTip tip && tip.Content is string tipValue) tip.Content = Translate(tipValue, language);
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(node); index++)
            Visit(VisualTreeHelper.GetChild(node, index), language);
    }
}
