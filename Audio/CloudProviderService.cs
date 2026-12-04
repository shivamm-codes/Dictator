using System.Net.Http.Headers;
using System.Net.Http;
using System.Text;
using System.Text.Json;

namespace Voxline.Audio;

public static class CloudProviderService
{
    private static readonly HttpClient Client = new() { Timeout = TimeSpan.FromSeconds(100) };
    public static async Task ValidateKeyAsync(string provider, string key)
    {
        using var request = provider switch
        {
            "openai" => Bearer("https://api.openai.com/v1/models", key),
            "deepseek" => Bearer("https://api.deepseek.com/models", key),
            "gemini" => new HttpRequestMessage(HttpMethod.Get, "https://generativelanguage.googleapis.com/v1beta/models") { Headers = { { "x-goog-api-key", key } } },
            "claude" => ClaudeRequest(HttpMethod.Get, "https://api.anthropic.com/v1/models", key),
            _ => throw new InvalidOperationException("Select a cloud provider first.")
        };
        using var response = await Client.SendAsync(request);
        if (!response.IsSuccessStatusCode) throw new InvalidOperationException($"The provider could not verify this key (HTTP {(int)response.StatusCode}). Check the key and API access.");
    }

    public static async Task<string> TranscribeAsync(string provider, string key, string model, string language, byte[] wav)
    {
        if (provider == "openai") return await new OpenAiTranscriptionEngine(key, model, language).TranscribeAsync(wav);
        if (provider == "deepseek")
        {
            if (wav.Length > 8 * 1024 * 1024) throw new InvalidOperationException("DeepSeek accepts recordings up to 8 MB. Choose Local Whisper for longer audio.");
            using var form = new MultipartFormDataContent(); using var audio = new ByteArrayContent(wav);
            audio.Headers.ContentType = new MediaTypeHeaderValue("audio/wav"); form.Add(audio, "file", "dictator.wav");
            using var req = Bearer("https://api.deepseek.com/v1/tools/asr", key); req.Content = form;
            using var res = await Client.SendAsync(req); var body = await res.Content.ReadAsStringAsync();
            if (!res.IsSuccessStatusCode) throw new InvalidOperationException($"DeepSeek transcription failed (HTTP {(int)res.StatusCode}).");
            using var doc = JsonDocument.Parse(body); return doc.RootElement.TryGetProperty("text", out var t) ? t.GetString()?.Trim() ?? "" : "";
        }
        if (provider == "gemini")
        {
            var payload = JsonSerializer.Serialize(new { model = "models/gemini-3.5-transcribe", input = new[] { new { type = "audio", data = Convert.ToBase64String(wav), mime_type = "audio/wav" } } });
            using var req = new HttpRequestMessage(HttpMethod.Post, "https://generativelanguage.googleapis.com/v1beta/interactions");
            req.Headers.Add("x-goog-api-key", key); req.Headers.Add("Api-Revision", "2026-05-20"); req.Content = new StringContent(payload, Encoding.UTF8, "application/json");
            using var res = await Client.SendAsync(req); var body = await res.Content.ReadAsStringAsync();
            if (!res.IsSuccessStatusCode) throw new InvalidOperationException($"Gemini transcription failed (HTTP {(int)res.StatusCode}). Check the selected model and API access.");
            using var doc = JsonDocument.Parse(body); return doc.RootElement.TryGetProperty("output_text", out var output) ? output.GetString()?.Trim() ?? "" : "";
        }
        throw new InvalidOperationException("This model option does not support direct audio transcription.");
    }

    public static async Task<string> PolishWithClaudeAsync(string key, string transcript)
    {
        var payload = JsonSerializer.Serialize(new { model = "claude-sonnet-4-5", max_tokens = 2048, system = "Correct punctuation and obvious recognition typos in the transcript. Preserve wording and meaning. Return only the corrected transcript.", messages = new[] { new { role = "user", content = transcript } } });
        using var req = ClaudeRequest(HttpMethod.Post, "https://api.anthropic.com/v1/messages", key); req.Content = new StringContent(payload, Encoding.UTF8, "application/json");
        using var res = await Client.SendAsync(req); var body = await res.Content.ReadAsStringAsync();
        if (!res.IsSuccessStatusCode) throw new InvalidOperationException($"Claude text cleanup failed (HTTP {(int)res.StatusCode}); the local transcript is still available.");
        using var doc = JsonDocument.Parse(body); return doc.RootElement.GetProperty("content")[0].GetProperty("text").GetString()?.Trim() ?? transcript;
    }
    private static HttpRequestMessage Bearer(string url, string key) { var req = new HttpRequestMessage(HttpMethod.Get, url); req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key.Trim()); return req; }
    private static HttpRequestMessage ClaudeRequest(HttpMethod method, string url, string key) { var req = new HttpRequestMessage(method, url); req.Headers.Add("x-api-key", key.Trim()); req.Headers.Add("anthropic-version", "2023-06-01"); return req; }
}
