namespace Voxline.Audio;

/// <summary>Contract for a local or online speech-to-text engine.</summary>
public interface ITranscriptionEngine
{
    Task<string> TranscribeAsync(byte[] wavAudio, CancellationToken cancellationToken = default);
}
