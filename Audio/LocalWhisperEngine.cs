using System.IO;
using System.Text;
using Whisper.net;
using Whisper.net.Ggml;

namespace Voxline.Audio;

/// <summary>Downloads a small multilingual model once, then transcribes locally.</summary>
public sealed class LocalWhisperEngine : ITranscriptionEngine
{
    private readonly string _modelPath = GetModelPath();
    private readonly SemaphoreSlim _modelLock = new(1, 1);
    public bool ModelReady => File.Exists(_modelPath);
    public string Language { get; set; } = "auto";

    private static string GetModelPath()
    {
        var root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var current = Path.Combine(root, "Dictator", "models", "ggml-base.bin");
        var legacy = Path.Combine(root, "Voxline", "models", "ggml-base.bin");
        if (!File.Exists(current) && File.Exists(legacy))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(current)!);
            File.Copy(legacy, current);
        }
        return current;
    }

    public async Task<string> TranscribeAsync(byte[] wavAudio, CancellationToken cancellationToken = default)
    {
        await EnsureModelAsync(cancellationToken);
        using var factory = WhisperFactory.FromPath(_modelPath);
        using var processor = factory.CreateBuilder().WithLanguage(Language).Build();
        using var audio = new MemoryStream(wavAudio, writable: false);
        var text = new StringBuilder();
        await foreach (var segment in processor.ProcessAsync(audio).WithCancellation(cancellationToken))
            text.Append(segment.Text);
        return text.ToString().Trim();
    }

    public async Task EnsureModelAsync(CancellationToken cancellationToken = default)
    {
        if (File.Exists(_modelPath)) return;
        await _modelLock.WaitAsync(cancellationToken);
        try
        {
            if (File.Exists(_modelPath)) return;
            Directory.CreateDirectory(Path.GetDirectoryName(_modelPath)!);
            var tempPath = _modelPath + ".download";
            using var modelStream = await WhisperGgmlDownloader.Default.GetGgmlModelAsync(GgmlType.Base);
            await using (var file = File.Create(tempPath))
                await modelStream.CopyToAsync(file, cancellationToken);
            File.Move(tempPath, _modelPath, overwrite: true);
        }
        finally { _modelLock.Release(); }
    }
}
