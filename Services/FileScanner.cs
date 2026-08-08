using Console_Audio_Player.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace Console_Audio_Player.Services
{
    public static class FileScanner 
    { 
        private static readonly string[] SupportedExtensions = [".mp3", ".wav", ".flac", ".aac"]; 
        public static List<Track> Scan(string folder, bool recursive = false) 
        { 
            if (!Directory.Exists(folder)) return []; 
            return 
                Directory.GetFiles(folder, "*", recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly)
                .Where(IsSupported)
                .Select(path => new Track 
                    { 
                        Name = Path.GetFileName(path), 
                        Path = path, 
                        Extension = Path.GetExtension(path) 
                    })
                .OrderBy(t => t.Name)
                .ToList(); 
        } 
        
        private static bool IsSupported(string path) 
        { 
            var ext = Path.GetExtension(path); 
            return SupportedExtensions.Contains(ext, StringComparer.OrdinalIgnoreCase); 
        } 
    }
}
