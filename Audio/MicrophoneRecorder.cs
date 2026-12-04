using System.IO;
using NAudio.Wave;

namespace Voxline.Audio;

/// <summary>Captures PCM audio into memory. No audio files are written to disk.</summary>
public sealed class MicrophoneRecorder : IDisposable
{
    private WaveInEvent? _input;
    private MemoryStream? _buffer;
    private WaveFileWriter? _writer;
    private Exception? _captureError;
    public event EventHandler<float>? AudioLevelChanged;

    public void Start()
    {
        if (_input is not null) throw new InvalidOperationException("Recording is already active.");
        _captureError = null;
        _buffer = new MemoryStream();
        _input = new WaveInEvent { WaveFormat = new WaveFormat(16000, 16, 1), BufferMilliseconds = 50 };
        _writer = new WaveFileWriter(_buffer, _input.WaveFormat);
        _input.DataAvailable += (_, e) =>
        {
            try
            {
                _writer?.Write(e.Buffer, 0, e.BytesRecorded);
                short peak = 0;
                for (var i = 0; i + 1 < e.BytesRecorded; i += 2)
                {
                    var sample = (short)(e.Buffer[i] | (e.Buffer[i + 1] << 8));
                    var magnitude = sample == short.MinValue ? short.MaxValue : Math.Abs(sample);
                    if (magnitude > peak) peak = (short)magnitude;
                }
                AudioLevelChanged?.Invoke(this, peak / 32768f);
            }
            catch (Exception ex) { _captureError = ex; }
        };
        _input.StartRecording();
    }

    public byte[] Stop()
    {
        if (_input is null || _buffer is null) throw new InvalidOperationException("There is no active recording.");
        var input = _input;
        var writer = _writer;
        var buffer = _buffer;
        _input = null; _writer = null; _buffer = null;
        input.StopRecording();
        input.Dispose();
        writer?.Dispose(); // Finalizes the WAV header in the memory stream.
        if (_captureError is not null) { buffer.Dispose(); throw new IOException("Microphone capture failed.", _captureError); }
        var bytes = buffer.ToArray();
        buffer.Dispose();
        return bytes;
    }

    public void Dispose()
    {
        try { if (_input is not null) Stop(); } catch { }
        _writer?.Dispose(); _input?.Dispose(); _buffer?.Dispose();
    }
}
