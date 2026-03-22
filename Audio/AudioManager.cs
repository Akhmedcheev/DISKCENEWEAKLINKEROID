using System.IO;
using System.Runtime.Versioning;
using NAudio.Wave;

namespace WeakestLink.Audio;

[SupportedOSPlatform("windows")]
public sealed class AudioManager : IAudioManager
{
    private readonly string _rootPath;
    private WaveOutEvent? _currentOutput;
    private IDisposable? _currentReader;

    public AudioManager(string? rootPath = null)
    {
        _rootPath = rootPath ?? AppContext.BaseDirectory;
    }

    public event EventHandler<AudioLogEventArgs>? LogEmitted;

    public void Play(string relativePath, bool loop = false, double volume = 1.0)
    {
        var fullPath = ResolvePath(relativePath);
        if (!File.Exists(fullPath))
        {
            EmitLog($"[AUDIO] Файл не найден: {relativePath}");
            return;
        }

        StopAll();

        try
        {
            var reader = new AudioFileReader(fullPath)
            {
                Volume = (float)Math.Clamp(volume, 0, 1)
            };

            WaveStream waveProvider = loop ? new LoopStream(reader) : reader;
            var output = new WaveOutEvent();
            output.Init(waveProvider);
            output.Play();

            _currentReader = reader;
            _currentOutput = output;
            EmitLog($"[AUDIO] Play: {relativePath}");
        }
        catch (Exception ex)
        {
            EmitLog($"[AUDIO] Ошибка воспроизведения {relativePath}: {ex.Message}");
        }
    }

    public void PlaySfx(string relativePath, double volume = 1.0)
    {
        Play(relativePath, false, volume);
    }

    public async Task CrossfadeToAsync(string relativePath, int milliseconds = 500, CancellationToken cancellationToken = default)
    {
        await Task.Delay(milliseconds, cancellationToken);
        Play(relativePath, true);
    }

    public async Task PlayOneShotThenGeneralBedAsync(string oneShotPath, string? nextBedPath = null, CancellationToken cancellationToken = default)
    {
        Play(oneShotPath);
        await Task.Delay(400, cancellationToken);

        if (!string.IsNullOrWhiteSpace(nextBedPath))
        {
            Play(nextBedPath, true);
        }
    }

    public void StopAll()
    {
        try
        {
            _currentOutput?.Stop();
        }
        catch
        {
        }

        _currentOutput?.Dispose();
        _currentOutput = null;

        _currentReader?.Dispose();
        _currentReader = null;
    }

    public void Dispose()
    {
        StopAll();
    }

    private string ResolvePath(string relativePath) =>
        Path.IsPathRooted(relativePath)
            ? relativePath
            : Path.Combine(_rootPath, relativePath);

    private void EmitLog(string message)
    {
        LogEmitted?.Invoke(this, new AudioLogEventArgs
        {
            Message = message
        });
    }
}
