// ============================================================================
// ProjectAssets.cs
// ============================================================================
// Модели данных для библиотеки ресурсов проекта (изображения, цвета, шрифты).
// Реализуют INotifyPropertyChanged там, где требуется реакция UI на изменения.
// 
// Автор: Likus
// 20.10.2026
// ============================================================================

using System;
using System.ComponentModel;
using System.Collections.ObjectModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;

namespace tdg_dash_studio.Models
{
    /// <summary>
    /// Контейнер для всех ресурсов проекта.
    /// Использует ObservableCollection для автоматического обновления UI при добавлении/удалении.
    /// </summary>
    public class ProjectAssets
    {
        public ObservableCollection<ImageAsset> Images { get; set; } = new();
        public ObservableCollection<ColorAsset> Colors { get; set; } = new();
        public ObservableCollection<FontAsset> Fonts { get; set; } = new();
    }
    /// <summary>
    /// Модель ресурса изображения.
    /// </summary>
    public class ImageAsset
    {
        /// <summary>
        /// Короткий стабильный ID (8 символов).
        /// </summary>
        public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
        /// <summary>
        /// Оригинальное имя файла.
        /// </summary>
        public string FileName { get; set; } = "";
        /// <summary>
        /// Путь относительно корня рабочей папки _work/ (например, "assets/images/logo.png").
        /// </summary>
        public string RelativePath { get; set; } = ""; 

        /// <summary>
        /// Полный абсолютный путь к файлу на диске. Не сохраняется в JSON.
        /// </summary>
        [JsonIgnore]
        public string FullPath => Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory, 
            "_work", 
            RelativePath);
        
        private Avalonia.Media.Imaging.Bitmap? _previewImage;
        private bool _previewLoaded;

        /// <summary>
        /// Превью изображения для отображения в UI.
        /// Загружается с диска лениво (только один раз) и кэшируется в памяти.
        /// Не сохраняется в JSON.
        /// </summary>
        [JsonIgnore]
        public Avalonia.Media.Imaging.Bitmap? PreviewImage
        {
            get
            {
                if (_previewLoaded) return _previewImage;
                
                if (string.IsNullOrEmpty(FullPath) || !File.Exists(FullPath)) 
                {
                    _previewLoaded = true;
                    return null;
                }

                try 
                {
                    // Читаем в MemoryStream, чтобы не блокировать файл для других процессов
                    _previewImage = new Avalonia.Media.Imaging.Bitmap(new MemoryStream(File.ReadAllBytes(FullPath)));
                }
                catch 
                {
                    _previewImage = null;
                }
                finally
                {
                    _previewLoaded = true;
                }
                
                return _previewImage;
            }
        }
    }
    /// <summary>
    /// Модель ресурса цвета.
    /// </summary>
    public class ColorAsset : ObservableObject
    {
        /// <summary>
        /// Короткий стабильный ID (8 символов).
        /// </summary>
        public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
        
        private string _name = "Color";
        /// <summary>
        /// Отображаемое имя цвета.
        /// </summary>
        public string Name 
        { 
            get => _name; 
            set => SetProperty(ref _name, value); 
        }
        
        private string _hex = "#FFFFFFFF";
        /// <summary>
        /// HEX-значение цвета с альфа-каналом (например, #FF19CE3D).
        /// </summary>
        public string Hex 
        { 
            get => _hex; 
            set => SetProperty(ref _hex, value); 
        }

        /// <summary>
        /// Готовая кисть для привязки в UI. Не сохраняется в JSON.
        /// </summary>
        [JsonIgnore]
        public Avalonia.Media.IBrush? Brush
        {
            get
            {
                if (string.IsNullOrEmpty(Hex)) 
                    return Avalonia.Media.Brushes.Transparent;
                    
                try 
                { 
                    return new Avalonia.Media.SolidColorBrush(Avalonia.Media.Color.Parse(Hex)); 
                }
                catch 
                { 
                    return Avalonia.Media.Brushes.Gray; // Fallback при невалидном HEX
                }
            }
        }
    }
    /// <summary>
    /// Модель ресурса шрифта.
    /// </summary>
    public class FontAsset
    {
        /// <summary>
        /// Короткий стабильный ID (8 символов).
        /// </summary>
        public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
        
        /// <summary>
        /// Оригинальное имя файла шрифта.
        /// </summary>
        public string FileName { get; set; } = "";
        
        /// <summary>
        /// Путь относительно корня рабочей папки _work/ (например, "assets/fonts/Magistral.fon").
        /// </summary>
        public string RelativePath { get; set; } = ""; 
        
        /// <summary>
        /// Полный абсолютный путь к файлу на диске. Не сохраняется в JSON.
        /// </summary>
        [JsonIgnore]
        public string FullPath => Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory, 
            "_work", 
            RelativePath);
    }
}