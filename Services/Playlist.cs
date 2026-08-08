using Console_Audio_Player.Models;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Console_Audio_Player.Services
{
    public class Playlist
    {
        private readonly List<Track> _tracks;
        private List<int> _order;
        private int _position;
        private readonly Random _random = new();

        public RepeatMode Repeat { get; private set; } = RepeatMode.None;
        public bool IsShuffled { get; private set; } = false;
        public IReadOnlyList<Track> Tracks => _tracks;
        public int Count => _tracks.Count;
        public int CurrentIndex => IsShuffled ? _order[_position] : _position;
        public Track? CurrentTrack => _tracks.Count > 0 ? _tracks[CurrentIndex] : null;

        public Playlist(List<Track> tracks, int startIndex = 0)
        {
            _tracks = tracks;
            _order = Enumerable.Range(0, tracks.Count).ToList();
            _position = Math.Clamp(startIndex, 0, Math.Max(0, tracks.Count - 1));
        }

        public void SetPosition(int index)
        {
            if (index < 0 || index >= _tracks.Count) return;
            if (IsShuffled)
            {
                var pos = _order.IndexOf(index);
                if (pos >= 0 && pos != _position)
                    (_order[_position], _order[pos]) = (_order[pos], _order[_position]);
            }
            else
            {
                _position = index;
            }
        }

        public void Next()
        {
            if (Repeat == RepeatMode.One) return;
            if (_position < _tracks.Count - 1)
                _position++;
            else if (Repeat == RepeatMode.All)
                _position = 0;
        }

        public void Previous()
        {
            if (_position > 0)
                _position--;
            else if (Repeat == RepeatMode.All)
                _position = _tracks.Count - 1;
        }

        public bool HasNext => Repeat == RepeatMode.One || _position < _tracks.Count - 1 || Repeat == RepeatMode.All;
        public bool HasPrevious => _position > 0 || Repeat == RepeatMode.All;

        public void ToggleRepeat()
        {
            Repeat = Repeat switch
            {
                RepeatMode.None => RepeatMode.All,
                RepeatMode.All => RepeatMode.One,
                _ => RepeatMode.None
            };
        }

        public void ToggleShuffle()
        {
            IsShuffled = !IsShuffled;
            var currentTrackIdx = IsShuffled ? _order[_position] : _position;

            if (IsShuffled)
            {
                _order = _order.OrderBy(x => _random.Next()).ToList();
                var idx = _order.IndexOf(currentTrackIdx);
                if (idx > 0)
                    (_order[0], _order[idx]) = (_order[idx], _order[0]);
                _position = 0;
            }
            else
            {
                _order = Enumerable.Range(0, _tracks.Count).ToList();
                _position = currentTrackIdx;
            }
        }
    }
}