using Console_Audio_Player.Models;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Console_Audio_Player.Services
{
    public static class FileScanner
    {
        private static readonly string[] SupportedExtensions = [
            ".mp3", ".wav", ".flac", ".aac", ".ogg",
            ".m4a", ".wma", ".opus", ".aiff", ".w64"
        ];

        public static List<Track> Scan(string folder, bool recursive = false)
        {
            if (!Directory.Exists(folder)) return new List<Track>();

            var option = recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;

            try
            {
                return Directory
                    .EnumerateFiles(folder, "*", option)
                    .Where(IsSupported)
                    .Select(path => new Track
                    {
                        Name = Path.GetFileNameWithoutExtension(path),
                        Path = path,
                        Extension = Path.GetExtension(path).ToLowerInvariant()
                    })
                    .OrderBy(t => t.Name)
                    .ToList();
            }
            catch (UnauthorizedAccessException)
            {
                return new List<Track>();
            }
        }

        private static bool IsSupported(string path)
        {
            var ext = Path.GetExtension(path);
            return SupportedExtensions.Contains(ext, System.StringComparer.OrdinalIgnoreCase);
        }
    }
}