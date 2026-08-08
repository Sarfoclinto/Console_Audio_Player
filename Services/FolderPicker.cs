using System;
using System.Collections.Generic;
using System.Text;

namespace Console_Audio_Player.Services
{
    public static class FolderPicker 
    { 
        public static string? PickFolder(string? initialPath = null) 
        { 
            string? result = null; 
            var thread = new Thread(() => 
            { 
                using var dialog = new FolderBrowserDialog 
                { 
                    Description = "Select your music folder", 
                    UseDescriptionForTitle = true, 
                    InitialDirectory = initialPath ?? string.Empty, 
                }; 
                
                if (dialog.ShowDialog() == DialogResult.OK) 
                { 
                    result = dialog.SelectedPath; 
                } 
            }); 
            thread.SetApartmentState(ApartmentState.STA); 
            thread.Start(); 
            thread.Join(); 
            return result; 
        } 
    }
}
