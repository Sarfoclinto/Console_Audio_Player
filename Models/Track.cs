using System;
using System.Collections.Generic;
using System.Text;

namespace Console_Audio_Player.Models
{
    public class Track 
    { 
        public string Name { get; init; } = ""; 
        public string Path { get; init; } = ""; 
        public string Extension { get; init; } = ""; 
        public override string ToString() => $"🎧 {Name}"; 
    }
}
