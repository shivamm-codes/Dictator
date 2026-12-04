using System.Net.Http.Headers;
using System.Net.Http;
using System.Text.Json;

namespace Voxline.Audio;

/// <summary>Uploads one completed WAV recording to OpenAI's transcription endpoint.</summary>
public sealed class OpenAiTranscriptionEngine : ITranscriptionEngine
{
    private static readonly HttpClient Client = new() { Timeout = TimeSpan.FromSeconds(90) };
    private readonly string _apiKey;
    private readonly string _model;
    private readonly string _language;
    private readonly HttpClient _client;

    public OpenAiTranscriptionEngine(string apiKey, string model, string language, HttpClient? client = null)
    {
        _apiKey = apiKey;
        _model = model;
        _language = language;
        _client = client ?? Client;
    }

    public async Task<string> TranscribeAsync(byte[] wavAudio, CancellationToken cancellationToken = default)
    {
        if (wavAudio.Length == 0) return string.Empty;
        if (wavAudio.Length > 25 * 1024 * 1024) throw new InvalidOperationException("This recording is too large to send to the transcription service.");
        using var form = new MultipartFormDataContent();
        using var audio = new ByteArrayContent(wavAudio);
        audio.Headers.ContentType = new MediaTypeHeaderValue("audio/wav");
        form.Add(audio, "file", "voxline-dictation.wav");
        form.Add(new StringContent(_model), "model");
        if (!string.IsNullOrWhiteSpace(_language) && !string.Equals(_language, "auto", StringComparison.OrdinalIgnoreCase))
            form.Add(new StringContent(_language), "language");

        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.openai.com/v1/audio/transcriptions") { Content = form };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);
        using var response = await _client.SendAsync(request, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var detail = "The provider rejected the transcription request.";
            try { detail = JsonDocument.Parse(body).RootElement.GetProperty("error").GetProperty("message").GetString() ?? detail; }
            catch { }
            throw new InvalidOperationException($"OpenAI transcription failed ({(int)response.StatusCode}): {detail}");
        }
        using var json = JsonDocument.Parse(body);
        return json.RootElement.TryGetProperty("text", out var text) ? text.GetString()?.Trim() ?? string.Empty : string.Empty;
    }

    public static async Task ValidateKeyAsync(string apiKey, CancellationToken cancellationToken = default, HttpClient? client = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "https://api.openai.com/v1/models");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey.Trim());
        using var response = await (client ?? Client).SendAsync(request, cancellationToken);
        if (response.IsSuccessStatusCode) return;
        if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            throw new InvalidOperationException("That key was not accepted. Check it and try again.");
        throw new InvalidOperationException($"OpenAI could not verify this key (HTTP {(int)response.StatusCode}). Check that API access is enabled for the account.");
    }
}
