using System;
using System.IO;
using System.Collections.ObjectModel;
using System.Text.Json.Serialization;

namespace tdg_dash_studio.Models
{
    public class ProjectAssets
    {
        public ObservableCollection<ImageAsset> Images { get; set; } = new();
        public ObservableCollection<ColorAsset> Colors { get; set; } = new();
        public ObservableCollection<FontAsset> Fonts { get; set; } = new();
    }

    public class ImageAsset
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
        public string FileName { get; set; } = "";
        public string RelativePath { get; set; } = ""; // Путь относительно _work/
        
        [JsonIgnore]
        public string FullPath => Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory, 
            "_work", 
            RelativePath);
        
        [JsonIgnore]
        public Avalonia.Media.Imaging.Bitmap? PreviewImage 
        {
            get 
            {
                if (string.IsNullOrEmpty(FullPath) || !File.Exists(FullPath)) return null;
                try 
                {
                    // Читаем в MemoryStream, чтобы не блокировать файл
                    return new Avalonia.Media.Imaging.Bitmap(new MemoryStream(File.ReadAllBytes(FullPath)));
                }
                catch 
                {
                    return null;
                }
            }
        }
    }

    public class ColorAsset
    {
        public string Name { get; set; } = "Color";
        public string Hex { get; set; } = "#FFFFFFFF"; // Формат ARGB
    }

    public class FontAsset
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
        public string FileName { get; set; } = "";
        public string RelativePath { get; set; } = ""; // Путь относительно _work/
        
        [JsonIgnore]
        public string FullPath => Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory, 
            "_work", 
            RelativePath);
    }
}