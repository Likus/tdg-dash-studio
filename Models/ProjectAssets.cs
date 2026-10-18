using System;
using System.IO;
using System.ComponentModel;
using System.Collections.ObjectModel;
using System.Text.Json.Serialization;
using System.Runtime.CompilerServices;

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

    public class ColorAsset : INotifyPropertyChanged
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
        private string _name = "Color";
        public string Name 
        { 
            get => _name; 
            set 
            { 
                if (_name != value) 
                { 
                    _name = value; 
                    OnPropertyChanged(); 
                } 
            } 
        }
        
        private string _hex = "#FFFFFFFF";
        public string Hex 
        { 
            get => _hex; 
            set 
            { 
                if (_hex != value) 
                { 
                    _hex = value; 
                    OnPropertyChanged(); 
                } 
            } 
        }
        
        public event PropertyChangedEventHandler? PropertyChanged;
        
        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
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