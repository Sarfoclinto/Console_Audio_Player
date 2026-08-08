using NAudio.Wave;
using System;
using System.Collections.Generic;
using System.Diagnostics.Metrics;
using System.Text;

namespace Console_Audio_Player.Services
{
    public class AudioPlayer : IDisposable 
    { 
        private WaveOutEvent? _output; 
        private AudioFileReader? _reader;
        private MeteringSampleProvider? _meter;
        public bool IsPlaying => _output?.PlaybackState == PlaybackState.Playing; 
        public bool IsPaused => _output?.PlaybackState == PlaybackState.Paused; 
        public bool IsStopped => _output == null || _output.PlaybackState == PlaybackState.Stopped;
        public float Level => _meter?.Level ?? 0f;
        public TimeSpan CurrentTime => _reader?.CurrentTime ?? TimeSpan.Zero; 
        public TimeSpan TotalTime => _reader?.TotalTime ?? TimeSpan.Zero; 
        public event EventHandler? PlaybackStopped; 
        //public void Play(string path) 
        //{ 
        //    Stop(); 
        //    _reader = new AudioFileReader(path); 
        //    _output = new WaveOutEvent(); 
        //    _output.Init(_reader); 
        //    _output.PlaybackStopped += (_, _) => PlaybackStopped?.Invoke(this, EventArgs.Empty);
        //    _output.Play(); 
        //}
        public void Play(string path) 
        { 
            Stop(); 
            _reader = new AudioFileReader(path); 
            _meter = new MeteringSampleProvider(_reader); 
            _output = new WaveOutEvent(); 
            _output.Init(_meter); 
            _output.PlaybackStopped += (_, _) => PlaybackStopped?.Invoke(this, EventArgs.Empty); 
            _output.Play(); 
        }
        public void Pause() 
        { 
            if (IsPlaying) _output?.Pause(); 
        } 
        public void Resume() 
        { 
            if (IsPaused) _output?.Play(); 
        } 
        public void TogglePause() 
        { 
            if (IsPlaying) Pause(); 
            else if (IsPaused) Resume(); 
        }         
        public void Stop() 
        { 
            _output?.Stop(); 
            _output?.Dispose(); 
            _reader?.Dispose(); 
            _output = null; 
            _reader = null; 
        }         
        public void Dispose() => Stop(); }
}
