// ============================================================================
// ProjectAssets.cs
// ============================================================================
// Модели данных для библиотеки ресурсов проекта (изображения, цвета, шрифты).
// Реализуют INotifyPropertyChanged там, где требуется реакция UI на изменения.
// 
// Автор: Likus
// 12.11.2026
// ============================================================================

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
using Avalonia.Media;
using Avalonia.Media.Fonts;
using tdg_dash_studio.Services.Fonts;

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
                    return Avalonia.Media.Brushes.Gray;
                }
            }
        }
    }
    /// <summary>
    /// Модель ресурса шрифта.
    /// </summary>
    public class FontAsset
    {
        private static readonly HashSet<string> RegisteredCollections = new();
        private FontFamily? _fontFamily;
        private bool _fontFamilyLoaded;
        private FonFont? _fonFont;
        private bool _fonLoaded;
        private Avalonia.Media.Imaging.Bitmap? _previewImage;
        private bool _previewLoaded;
        private Uri? _collectionKey;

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

        /// <summary>
        /// Признак нативного растрового шрифта Dash7.
        /// </summary>
        [JsonIgnore]
        public bool IsFon => string.Equals(
            Path.GetExtension(FullPath),
            ".fon",
            StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// Разобранный .fon. Загружается лениво. Не сохраняется в JSON.
        /// </summary>
        [JsonIgnore]
        public FonFont? FonFont
        {
            get
            {
                if (_fonLoaded) return _fonFont;

                var parsed = IsFon && File.Exists(FullPath)
                    ? FonFontReader.TryLoad(FullPath)
                    : null;

                _fonFont = parsed;
                _fonLoaded = true;
                return _fonFont;
            }
        }

        /// <summary>
        /// Пример начертания "Aa" для списков шрифтов.
        /// Рисуется через Skia, чтобы не зависеть от загрузчика Avalonia.
        /// </summary>
        [JsonIgnore]
        public Avalonia.Media.Imaging.Bitmap? PreviewImage
        {
            get
            {
                if (_previewLoaded) return _previewImage;
                _previewLoaded = true;

                if (!File.Exists(FullPath))
                    return null;

                _previewImage = TextBitmapCache.Get(
                    this,
                    "Aa",
                    20,
                    null);

                return _previewImage;
            }
        }

        /// <summary>
        /// Шрифт Avalonia, загруженный из файла. Не сохраняется в JSON.
        /// </summary>
        [JsonIgnore]
        public FontFamily? FontFamily
        {
            get
            {
                if (_fontFamilyLoaded) return _fontFamily;
                _fontFamilyLoaded = true;

                if (IsFon)
                    return null;

                try
                {
                    if (string.IsNullOrEmpty(FullPath) || !File.Exists(FullPath))
                        return null;

                    var key = new Uri($"fonts:{Id}");
                    var collection = new EmbeddedFontCollection(
                        key,
                        new Uri(Path.GetFullPath(FullPath)));

                    var family = collection.FirstOrDefault();
                    if (family is null)
                        return null;

                    _collectionKey = key;

                    if (RegisteredCollections.Add(key.ToString()))
                        FontManager.Current.AddFontCollection(collection);

                    _fontFamily = new FontFamily(key, family.Name);
                }
                catch
                {
                    _fontFamily = null;
                }

                return _fontFamily;
            }
        }

        /// <summary>
        /// Освобождает шрифтовые ресурсы перед очисткой рабочей папки.
        /// Убирает зарегистрированную коллекцию Avalonia, чтобы она
        /// не держала файл шрифта открытым.
        /// </summary>
        public void Release()
        {
            if (_collectionKey is { } key &&
                RegisteredCollections.Remove(key.ToString()))
            {
                try
                {
                    FontManager.Current.RemoveFontCollection(key);
                }
                catch
                {
                    // Коллекция могла быть уже удалена или занята отрисовкой.
                }
            }

            _collectionKey = null;
            _fontFamily = null;
            _fontFamilyLoaded = false;
            _fonFont = null;
            _fonLoaded = false;
            _previewImage = null;
            _previewLoaded = false;
        }
    }
}