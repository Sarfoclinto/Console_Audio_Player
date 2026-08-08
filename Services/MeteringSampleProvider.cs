using NAudio.Wave;
using System;
using System.Collections.Generic;
using System.Text;

namespace Console_Audio_Player.Services
{
    public class MeteringSampleProvider(ISampleProvider source) : ISampleProvider
    {
        private float _smoothed; 
        public float Level => _smoothed;

        public WaveFormat WaveFormat => source.WaveFormat; 
        public int Read(float[] buffer, int offset, int count)
        {
            int read = source.Read(buffer, offset, count); 
            float sum = 0; 
            for (int i = offset; i < offset + read; i++) 
            { 
                float sample = buffer[i]; 
                sum += sample * sample; 
            }
            float rms = read > 0 ? MathF.Sqrt(sum / read) : 0;
            // Smooth the movement
            _smoothed = _smoothed * 0.85f + rms * 0.15f; 
            return read; 
        }
    }
}
