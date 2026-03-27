using System.IO;
using System.Runtime.Versioning;
using NAudio.CoreAudioApi;
using NAudio.Wave;

namespace WeakestLink.Audio;

[SupportedOSPlatform("windows")]
public sealed class AudioManager : IAudioManager
{
    private readonly string _rootPath;
    private readonly object _syncRoot = new();
    private readonly List<(IWavePlayer Output, AudioFileReader Reader)> _activeSfx = [];
    private readonly Dictionary<string, string> _resolvedPathCache = new(StringComparer.OrdinalIgnoreCase);
    private IWavePlayer? _musicOutput;
    private AudioFileReader? _musicReader;
    private IWavePlayer? _crossfadeBedOutput;
    private AudioFileReader? _crossfadeBedReader;
    private int _crossfadeBedVersion;
    private double _musicVolume = 1.0;
    private double _sfxVolume = 1.0;

    private static readonly IReadOnlyDictionary<string, string> AudioAliases =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["Assets/Audio/full_bank.mp3"] = "Assets/Audio/Full_Bank_End.mp3",
            ["Assets/Audio/final_duel_start.mp3"] = "Assets/Audio/final_round_start.mp3",
            ["Assets/Audio/victory.mp3"] = "Assets/Audio/duel_winner.mp3",
            ["Assets/Audio/voting_start.mp3"] = "Assets/Audio/VOTING TRACKS/1_sting4_motor_off.mp3",
            ["Assets/Audio/voting_reveal.mp3"] = "Assets/Audio/VOTING TRACKS/3_voting_reveal.mp3",
            ["Assets/Audio/voting_discussion.mp3"] = "Assets/Audio/VOTING TRACKS/4_voting_discussion.mp3",
            ["Assets/Audio/walk_of_shame.mp3"] = "Assets/Audio/VOTING TRACKS/5_walkofshame+after.mp3"
        };

    public AudioManager(string? rootPath = null)
    {
        _rootPath = rootPath ?? AppContext.BaseDirectory;
    }

    public event EventHandler<AudioLogEventArgs>? LogEmitted;

    public void Play(string relativePath, bool loop = false, double volume = 1.0)
    {
        var fullPath = ResolveAudioPath(relativePath);
        if (string.IsNullOrWhiteSpace(fullPath))
        {
            EmitLog($"[AUDIO] Файл не найден: {relativePath}");
            return;
        }

        StopMusic();

        try
        {
            var clampedVolume = Math.Clamp(volume, 0, 1);
            var reader = new AudioFileReader(fullPath)
            {
                Volume = (float)clampedVolume
            };

            WaveStream waveProvider = loop ? new LoopStream(reader) : reader;
            var output = CreateWasapiOutput();
            output.Init(waveProvider);
            output.Play();

            lock (_syncRoot)
            {
                _musicVolume = clampedVolume;
                _musicReader = reader;
                _musicOutput = output;
            }

            EmitLog($"[AUDIO] Play: {relativePath}");
        }
        catch (Exception ex)
        {
            EmitLog($"[AUDIO] Ошибка воспроизведения {relativePath}: {ex.Message}");
        }
    }

    public void StartBedWithFadeIn(string relativePath, double fadeSeconds = 2.0, double volume = 1.0)
    {
        var fullPath = ResolveAudioPath(relativePath);
        if (string.IsNullOrWhiteSpace(fullPath))
        {
            EmitLog($"[AUDIO] Файл не найден: {relativePath}");
            return;
        }

        try
        {
            var clampedVolume = Math.Clamp(volume, 0, 1);
            var reader = new AudioFileReader(fullPath)
            {
                Volume = 0f
            };

            var output = CreateWasapiOutput();
            output.Init(new LoopStream(reader));
            output.Play();

            lock (_syncRoot)
            {
                _musicVolume = clampedVolume;
            }

            var transitionVersion = ReplaceCrossfadeBed(output, reader);
            _ = FadeInBedAsync(relativePath, output, reader, transitionVersion, fadeSeconds);
            EmitLog($"[AUDIO] Fade-in bed: {relativePath}");
        }
        catch (Exception ex)
        {
            EmitLog($"[AUDIO] Ошибка fade-in bed {relativePath}: {ex.Message}");
        }
    }

    public void PlaySfx(string relativePath, double volume = 1.0)
    {
        var fullPath = ResolveAudioPath(relativePath);
        if (string.IsNullOrWhiteSpace(fullPath))
        {
            EmitLog($"[AUDIO] Файл не найден: {relativePath}");
            return;
        }

        try
        {
            var clampedVolume = Math.Clamp(volume, 0, 1);
            var reader = new AudioFileReader(fullPath)
            {
                Volume = (float)clampedVolume
            };

            var output = CreateWasapiOutput();
            output.Init(reader);
            output.PlaybackStopped += (_, _) => DisposeSfx(output, reader);

            lock (_syncRoot)
            {
                _sfxVolume = clampedVolume;
                _activeSfx.Add((output, reader));
            }

            output.Play();
            EmitLog($"[AUDIO] SFX: {relativePath}");
        }
        catch (Exception ex)
        {
            EmitLog($"[AUDIO] Ошибка SFX {relativePath}: {ex.Message}");
        }
    }

    public void SetMusicVolume(double volume)
    {
        var clampedVolume = Math.Clamp(volume, 0, 1);

        lock (_syncRoot)
        {
            _musicVolume = clampedVolume;

            if (_musicReader is not null)
            {
                _musicReader.Volume = (float)clampedVolume;
            }

            if (_crossfadeBedReader is not null)
            {
                _crossfadeBedReader.Volume = (float)clampedVolume;
            }
        }
    }

    public void SetSfxVolume(double volume)
    {
        var clampedVolume = Math.Clamp(volume, 0, 1);

        lock (_syncRoot)
        {
            _sfxVolume = clampedVolume;

            foreach (var (_, reader) in _activeSfx)
            {
                reader.Volume = (float)clampedVolume;
            }
        }
    }

    public async Task CrossfadeToAsync(string relativePath, int milliseconds = 500, CancellationToken cancellationToken = default)
    {
        await Task.Delay(milliseconds, cancellationToken);
        StartBedWithFadeIn(relativePath, milliseconds / 1000d, GetMusicVolume());
    }

    public async Task PlayOneShotThenGeneralBedAsync(string oneShotPath, string? nextBedPath = null, CancellationToken cancellationToken = default)
    {
        Play(oneShotPath, false, GetMusicVolume());
        await Task.Delay(400, cancellationToken);

        if (!string.IsNullOrWhiteSpace(nextBedPath))
        {
            StartBedWithFadeIn(nextBedPath, 2.0, GetMusicVolume());
        }
    }

    public void StopAll()
    {
        StopMusic();

        List<(IWavePlayer Output, AudioFileReader Reader)> sfxToDispose;
        lock (_syncRoot)
        {
            sfxToDispose = [.. _activeSfx];
            _activeSfx.Clear();
        }

        foreach (var (output, reader) in sfxToDispose)
        {
            try
            {
                output.Stop();
            }
            catch
            {
            }

            output.Dispose();
            reader.Dispose();
        }
    }

    public void Dispose()
    {
        StopAll();
    }

    private static WasapiOut CreateWasapiOutput()
    {
        return new WasapiOut(
            AudioClientShareMode.Shared,
            useEventSync: true,
            latency: 100);
    }

    private void StopMusic()
    {
        IWavePlayer? musicOutput;
        AudioFileReader? musicReader;
        IWavePlayer? crossfadeBedOutput;
        AudioFileReader? crossfadeBedReader;

        lock (_syncRoot)
        {
            _crossfadeBedVersion++;
            musicOutput = _musicOutput;
            musicReader = _musicReader;
            crossfadeBedOutput = _crossfadeBedOutput;
            crossfadeBedReader = _crossfadeBedReader;
            _musicOutput = null;
            _musicReader = null;
            _crossfadeBedOutput = null;
            _crossfadeBedReader = null;
        }

        DisposeMusicChannel(musicOutput, musicReader);
        DisposeMusicChannel(crossfadeBedOutput, crossfadeBedReader);
    }

    private string? ResolveAudioPath(string relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath))
        {
            return null;
        }

        if (Path.IsPathRooted(relativePath))
        {
            return File.Exists(relativePath) ? relativePath : null;
        }

        var normalized = relativePath.Replace('\\', '/');
        if (_resolvedPathCache.TryGetValue(normalized, out var cachedPath) && File.Exists(cachedPath))
        {
            return cachedPath;
        }

        var directPath = Path.Combine(_rootPath, normalized.Replace('/', Path.DirectorySeparatorChar));
        if (File.Exists(directPath))
        {
            _resolvedPathCache[normalized] = directPath;
            return directPath;
        }

        if (AudioAliases.TryGetValue(normalized, out var aliasPath))
        {
            var resolvedAlias = ResolveAudioPath(aliasPath);
            if (!string.IsNullOrWhiteSpace(resolvedAlias))
            {
                _resolvedPathCache[normalized] = resolvedAlias;
                return resolvedAlias;
            }
        }

        var fileName = Path.GetFileName(normalized);
        var audioRoot = Path.Combine(_rootPath, "Assets", "Audio");
        if (string.IsNullOrWhiteSpace(fileName) || !Directory.Exists(audioRoot))
        {
            return null;
        }

        var match = Directory
            .EnumerateFiles(audioRoot, "*", SearchOption.AllDirectories)
            .FirstOrDefault(path => string.Equals(Path.GetFileName(path), fileName, StringComparison.OrdinalIgnoreCase));

        if (!string.IsNullOrWhiteSpace(match))
        {
            _resolvedPathCache[normalized] = match;
        }

        return match;
    }

    private void DisposeSfx(IWavePlayer output, AudioFileReader reader)
    {
        lock (_syncRoot)
        {
            _activeSfx.RemoveAll(pair => ReferenceEquals(pair.Output, output));
        }

        output.Dispose();
        reader.Dispose();
    }

    private void EmitLog(string message)
    {
        LogEmitted?.Invoke(this, new AudioLogEventArgs
        {
            Message = message
        });
    }

    private int ReplaceCrossfadeBed(IWavePlayer output, AudioFileReader reader)
    {
        IWavePlayer? previousOutput;
        AudioFileReader? previousReader;
        int transitionVersion;

        lock (_syncRoot)
        {
            _crossfadeBedVersion++;
            transitionVersion = _crossfadeBedVersion;
            previousOutput = _crossfadeBedOutput;
            previousReader = _crossfadeBedReader;
            _crossfadeBedOutput = output;
            _crossfadeBedReader = reader;
        }

        DisposeMusicChannel(previousOutput, previousReader);
        return transitionVersion;
    }

    private async Task FadeInBedAsync(
        string relativePath,
        IWavePlayer output,
        AudioFileReader reader,
        int transitionVersion,
        double fadeSeconds)
    {
        var totalMs = Math.Max(50, (int)(Math.Max(fadeSeconds, 0.05) * 1000));
        var stepMs = 50;
        var steps = Math.Max(1, totalMs / stepMs);

        try
        {
            for (var step = 1; step <= steps; step++)
            {
                await Task.Delay(stepMs);

                lock (_syncRoot)
                {
                    if (_crossfadeBedVersion != transitionVersion ||
                        !ReferenceEquals(_crossfadeBedOutput, output) ||
                        !ReferenceEquals(_crossfadeBedReader, reader))
                    {
                        return;
                    }

                    reader.Volume = (float)(GetMusicVolume() * step / steps);
                }
            }
        }
        catch (ObjectDisposedException)
        {
            EmitLog($"[AUDIO] Fade-in bed прерван: {relativePath}");
        }
    }

    private static void DisposeMusicChannel(IWavePlayer? output, AudioFileReader? reader)
    {
        try
        {
            output?.Stop();
        }
        catch
        {
        }

        output?.Dispose();
        reader?.Dispose();
    }

    private double GetMusicVolume()
    {
        lock (_syncRoot)
        {
            return _musicVolume;
        }
    }
}
