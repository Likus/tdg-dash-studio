// ============================================================================
// AssetLibrary.cs
// ============================================================================
// Библиотека ресурсов проекта: изображения, цвета, шрифты.
// Управляет импортом, удалением и проверкой использования ассетов.
// 
// Автор: Likus
// 21.10.2026
// ============================================================================

using System;
using System.Linq;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;

namespace tdg_dash_studio.Models
{
    /// <summary>
    /// Управляет библиотекой ресурсов проекта: изображениями, цветами и шрифтами.
    /// </summary>
    public class AssetLibrary : ObservableObject
    {
        private ObservableCollection<ImageAsset> _images = new();
        private ObservableCollection<ColorAsset> _colors = new();
        private ObservableCollection<FontAsset> _fonts = new();

        private readonly ReadOnlyObservableCollection<ImageAsset> _readOnlyImages;
        private readonly ReadOnlyObservableCollection<ColorAsset> _readOnlyColors;
        private readonly ReadOnlyObservableCollection<FontAsset> _readOnlyFonts;

        /// <summary>
        /// Коллекция изображений (только для чтения).
        /// Изменения должны идти через методы AddImage() / RemoveImage().
        /// </summary>
        public ReadOnlyObservableCollection<ImageAsset> Images => _readOnlyImages;

        /// <summary>
        /// Коллекция цветов (только для чтения).
        /// Изменения должны идти через методы AddColor() / RemoveColor().
        /// </summary>
        public ReadOnlyObservableCollection<ColorAsset> Colors => _readOnlyColors;

        /// <summary>
        /// Коллекция шрифтов (только для чтения).
        /// Изменения должны идти через методы AddFont() / RemoveFont().
        /// </summary>
        public ReadOnlyObservableCollection<FontAsset> Fonts => _readOnlyFonts;

        /// <summary>
        /// Событие, возникающее при любом изменении коллекций ассетов
        /// (добавление, удаление, очистка).
        /// </summary>
        public event EventHandler? AssetsChanged;

        public AssetLibrary()
        {
            _readOnlyImages = new ReadOnlyObservableCollection<ImageAsset>(_images);
            _readOnlyColors = new ReadOnlyObservableCollection<ColorAsset>(_colors);
            _readOnlyFonts = new ReadOnlyObservableCollection<FontAsset>(_fonts);

            _images.CollectionChanged += OnAssetsChanged;
            _colors.CollectionChanged += OnAssetsChanged;
            _fonts.CollectionChanged += OnAssetsChanged;
        }

        private void OnAssetsChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            AssetsChanged?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>
        /// Добавляет изображение в библиотеку.
        /// </summary>
        public void AddImage(ImageAsset image)
        {
            _images.Add(image);
        }

        /// <summary>
        /// Удаляет изображение из библиотеки.
        /// </summary>
        public void RemoveImage(ImageAsset image)
        {
            _images.Remove(image);
        }

        /// <summary>
        /// Добавляет цвет в библиотеку.
        /// </summary>
        public void AddColor(ColorAsset color)
        {
            _colors.Add(color);
        }

        /// <summary>
        /// Удаляет цвет из библиотеки.
        /// </summary>
        public void RemoveColor(ColorAsset color)
        {
            _colors.Remove(color);
        }

        /// <summary>
        /// Добавляет шрифт в библиотеку.
        /// </summary>
        public void AddFont(FontAsset font)
        {
            _fonts.Add(font);
        }

        /// <summary>
        /// Удаляет шрифт из библиотеки.
        /// </summary>
        public void RemoveFont(FontAsset font)
        {
            _fonts.Remove(font);
        }
    
        /// <summary>
        /// Проверяет, используется ли ассет хотя бы одним элементом.
        /// </summary>
        /// <param name="assetId">ID ассета для проверки.</param>
        /// <param name="elements">Коллекция элементов для проверки ссылок.</param>
        /// <returns>True, если хотя бы один элемент ссылается на этот ассет.</returns>
        public bool IsAssetUsed(string assetId, IEnumerable<Element> elements)
        {
            return elements.Any(e => 
                e.ImageAssetId == assetId || 
                e.ColorAssetId == assetId || 
                e.FontAssetId == assetId);
        }
    }
}