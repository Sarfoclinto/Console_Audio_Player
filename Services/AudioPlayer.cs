using NAudio.Wave;

namespace Console_Audio_Player.Services
{
    public class AudioPlayer : IDisposable
    {
        private readonly object _lock = new();
        private WaveOutEvent? _output;
        private AudioFileReader? _reader;
        private MeteringSampleProvider? _meter;

        public bool IsPlaying => _output?.PlaybackState == PlaybackState.Playing;
        public bool IsPaused => _output?.PlaybackState == PlaybackState.Paused;
        public bool IsStopped => _output == null || _output.PlaybackState == PlaybackState.Stopped;

        public float Level => _meter?.Level ?? 0f;
        public float LeftLevel => _meter?.LeftLevel ?? 0f;
        public float RightLevel => _meter?.RightLevel ?? 0f;

        public TimeSpan CurrentTime => _reader?.CurrentTime ?? TimeSpan.Zero;
        public TimeSpan TotalTime => _reader?.TotalTime ?? TimeSpan.Zero;
        public TimeSpan RemainingTime => TotalTime - CurrentTime;
        public double PlaybackPosition => TotalTime.TotalSeconds > 0
            ? CurrentTime.TotalSeconds / TotalTime.TotalSeconds
            : 0;

        public float Volume
        {
            get => _reader?.Volume ?? 1.0f;
            set
            {
                lock (_lock)
                {
                    if (_reader != null)
                        _reader.Volume = Math.Clamp(value, 0f, 1f);
                }
            }
        }

        public event EventHandler? PlaybackStopped;

        public void Play(string path)
        {
            lock (_lock)
            {
                Stop();
                try
                {
                    _reader = new AudioFileReader(path);
                    _meter = new MeteringSampleProvider(_reader);
                    _output = new WaveOutEvent();
                    _output.Init(_meter);
                    _output.PlaybackStopped += OnPlaybackStopped;
                    _output.Play();
                }
                catch (Exception ex)
                {
                    Stop();
                    throw new InvalidOperationException($"Failed to load: {path}", ex);
                }
            }
        }

        private void OnPlaybackStopped(object? sender, StoppedEventArgs e)
        {
            if (e.Exception != null)
            {
                // NAudio surfaces device errors here if needed
            }
            PlaybackStopped?.Invoke(this, EventArgs.Empty);
        }

        public void Pause()
        {
            lock (_lock) { if (IsPlaying) _output?.Pause(); }
        }

        public void Resume()
        {
            lock (_lock) { if (IsPaused) _output?.Play(); }
        }

        public void TogglePause()
        {
            lock (_lock)
            {
                if (IsPlaying) Pause();
                else if (IsPaused) Resume();
            }
        }

        public void Stop()
        {
            lock (_lock)
            {
                if (_output != null)
                {
                    _output.PlaybackStopped -= OnPlaybackStopped;
                    _output.Stop();
                    _output.Dispose();
                }
                _reader?.Dispose();
                _meter?.Dispose();
                _output = null;
                _reader = null;
                _meter = null;
            }
        }

        public void Seek(TimeSpan position)
        {
            lock (_lock)
            {
                if (_reader != null)
                {
                    var clamped = TimeSpan.FromTicks(Math.Clamp(
                        position.Ticks, TimeSpan.Zero.Ticks, TotalTime.Ticks));
                    _reader.CurrentTime = clamped;
                }
            }
        }

        public void SeekForward(TimeSpan amount) => Seek(CurrentTime + amount);
        public void SeekBackward(TimeSpan amount) => Seek(CurrentTime - amount);

        public void Dispose() => Stop();
    }
}