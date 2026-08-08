using NAudio.Wave;
using System;

namespace Console_Audio_Player.Services
{
    public class MeteringSampleProvider : ISampleProvider
    {
        private readonly ISampleProvider _source;
        private float _smoothedLeft;
        private float _smoothedRight;

        public float Level => Math.Max(_smoothedLeft, _smoothedRight);
        public float LeftLevel => _smoothedLeft;
        public float RightLevel => _smoothedRight;

        public WaveFormat WaveFormat => _source.WaveFormat;

        public MeteringSampleProvider(ISampleProvider source)
        {
            _source = source ?? throw new ArgumentNullException(nameof(source));
        }

        public int Read(float[] buffer, int offset, int count)
        {
            int read = _source.Read(buffer, offset, count);
            if (read == 0) return 0;

            int channels = WaveFormat.Channels;
            int sampleFrames = read / channels;
            if (sampleFrames == 0) return read;

            float sumLeft = 0, sumRight = 0;

            for (int i = 0; i < sampleFrames; i++)
            {
                sumLeft += buffer[offset + i * channels] * buffer[offset + i * channels];
                if (channels >= 2)
                    sumRight += buffer[offset + i * channels + 1] * buffer[offset + i * channels + 1];
                else
                    sumRight = sumLeft;
            }

            float rmsLeft = MathF.Sqrt(sumLeft / sampleFrames);
            float rmsRight = MathF.Sqrt(sumRight / sampleFrames);

            _smoothedLeft = _smoothedLeft * 0.8f + rmsLeft * 0.2f;
            _smoothedRight = _smoothedRight * 0.8f + rmsRight * 0.2f;

            return read;
        }

        public void Dispose()
        {
            if (_source is IDisposable disposable)
            {
                disposable.Dispose();
            }
        }
    }
}