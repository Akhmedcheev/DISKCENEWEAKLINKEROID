namespace WeakestLink.Audio;

public interface IAudioManager : IDisposable
{
    event EventHandler<AudioLogEventArgs>? LogEmitted;

    void Play(string relativePath, bool loop = false, double volume = 1.0);

    void PlaySfx(string relativePath, double volume = 1.0);

    void SetMusicVolume(double volume);

    void SetSfxVolume(double volume);

    void StartBedWithFadeIn(string relativePath, double fadeSeconds = 2.0, double volume = 1.0);

    Task CrossfadeToAsync(string relativePath, int milliseconds = 500, CancellationToken cancellationToken = default);

    Task PlayOneShotThenGeneralBedAsync(string oneShotPath, string? nextBedPath = null, CancellationToken cancellationToken = default);

    void StopAll();
}
