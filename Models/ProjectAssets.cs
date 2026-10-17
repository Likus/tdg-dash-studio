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
        public string FileName { get; set; } = "";
        public string FullPath { get; set; } = ""; // Путь к файлу в папке проекта
        
        [JsonIgnore]
        public string PreviewPath => FullPath; // Для UI
    }

    public class ColorAsset
    {
        public string Name { get; set; } = "Color";
        public string Hex { get; set; } = "#FFFFFFFF"; // Формат ARGB
    }

    public class FontAsset
    {
        public string FileName { get; set; } = "";
        public string FullPath { get; set; } = "";
    }
}