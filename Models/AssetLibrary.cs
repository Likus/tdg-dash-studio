// ============================================================================
// AssetLibrary.cs
// ============================================================================
// Библиотека ресурсов проекта: изображения, цвета, шрифты.
// Управляет импортом, удалением и проверкой использования ассетов.
//
// НЕ работает с файловой системой напрямую. Физическое удаление файлов
// происходит при сохранении проекта через ProjectStorage, который
// копирует только те файлы, что присутствуют в коллекциях.
//
// Автор: Likus
// 28.11.2026
// ============================================================================

using System;
using System.Linq;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;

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

        /// <summary>
        /// Событие изменения HEX-значения существующего цвета.
        /// Кисти элементов ссылаются на ColorAsset по ID, поэтому
        /// после правки цвета нужно перерисовать холст.
        /// </summary>
        public event EventHandler? ColorChanged;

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

        private void OnColorPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(ColorAsset.Hex))
                ColorChanged?.Invoke(this, EventArgs.Empty);

            if (e.PropertyName is nameof(ColorAsset.Hex) or nameof(ColorAsset.Name))
                AssetsChanged?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>
        /// Добавляет изображение в библиотеку.
        /// </summary>
        /// <exception cref="ArgumentNullException">Если image равен null.</exception>
        /// <exception cref="InvalidOperationException">Если изображение с таким ID уже существует.</exception>
        public void AddImage(ImageAsset image)
        {
            if (image == null) throw new ArgumentNullException(nameof(image));
            if (_images.Any(i => i.Id == image.Id))
                throw new InvalidOperationException($"Изображение с ID {image.Id} уже существует");
            _images.Add(image);
        }

        /// <summary>
        /// Удаляет изображение из библиотеки.
        /// Файл на диске не удаляется — это произойдёт при сохранении проекта.
        /// </summary>
        public void RemoveImage(ImageAsset image)
        {
            _images.Remove(image);
        }

        /// <summary>
        /// Находит изображение по ID.
        /// </summary>
        /// <param name="id">ID изображения для поиска.</param>
        /// <returns>Изображение или null, если не найдено.</returns>
        public ImageAsset? FindImageById(string id) => _images.FirstOrDefault(i => i.Id == id);

        /// <summary>
        /// Добавляет цвет в библиотеку.
        /// </summary>
        /// <exception cref="ArgumentNullException">Если color равен null.</exception>
        /// <exception cref="InvalidOperationException">Если цвет с таким ID уже существует.</exception>
        public void AddColor(ColorAsset color)
        {
            if (color == null) throw new ArgumentNullException(nameof(color));
            if (_colors.Any(c => c.Id == color.Id))
                throw new InvalidOperationException($"Цвет с ID {color.Id} уже существует");
            _colors.Add(color);
            color.PropertyChanged += OnColorPropertyChanged;
        }

        /// <summary>
        /// Удаляет цвет из библиотеки.
        /// </summary>
        public void RemoveColor(ColorAsset color)
        {
            if (_colors.Remove(color))
                color.PropertyChanged -= OnColorPropertyChanged;
        }

        /// <summary>
        /// Находит цвет по ID.
        /// </summary>
        /// <param name="id">ID цвета для поиска.</param>
        /// <returns>Цвет или null, если не найдено.</returns>
        public ColorAsset? FindColorById(string id) => _colors.FirstOrDefault(c => c.Id == id);

        /// <summary>
        /// Добавляет шрифт в библиотеку.
        /// </summary>
        /// <exception cref="ArgumentNullException">Если font равен null.</exception>
        /// <exception cref="InvalidOperationException">Если шрифт с таким ID уже существует.</exception>
        public void AddFont(FontAsset font)
        {
            if (font == null) throw new ArgumentNullException(nameof(font));
            if (_fonts.Any(f => f.Id == font.Id))
                throw new InvalidOperationException($"Шрифт с ID {font.Id} уже существует");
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
        /// Находит шрифт по ID.
        /// </summary>
        /// <param name="id">ID шрифта для поиска.</param>
        /// <returns>Шрифт или null, если не найдено.</returns>
        public FontAsset? FindFontById(string id) => _fonts.FirstOrDefault(f => f.Id == id);

        /// <summary>
        /// Проверяет, используется ли ассет хотя бы одним элементом.
        /// </summary>
        /// <param name="assetId">ID ассета для проверки.</param>
        /// <param name="elements">Коллекция элементов для проверки ссылок.</param>
        /// <returns>True, если хотя бы один элемент ссылается на этот ассет.</returns>
        public bool IsAssetUsed(string assetId, IEnumerable<Element> elements)
        {
            return elements.Any(element => ReferencesAsset(element, assetId));
        }

        /// <summary>
        /// Считает элементы, которые ссылаются на ассет.
        /// Один элемент считается один раз, даже если использует цвет дважды.
        /// </summary>
        public int CountUsage(string assetId, IEnumerable<Element> elements)
        {
            return elements.Count(element => ReferencesAsset(element, assetId));
        }

        private static bool ReferencesAsset(Element element, string assetId)
        {
            return element switch
            {
                RectangleElement rectangle =>
                    rectangle.ColorAssetId == assetId ||
                    rectangle.SecondaryColorAssetId == assetId,
                ImageElement image =>
                    image.ImageAssetId == assetId,
                PictogramElement pictogram =>
                    pictogram.ImageAssetId == assetId ||
                    pictogram.ColorAssetId == assetId,
                TextElement text =>
                    text.FontAssetId == assetId ||
                    text.ColorAssetId == assetId,
                ArrowElement arrow =>
                    arrow.ImageAssetId == assetId,
                BarTElement barT =>
                    barT.ImageAssetId == assetId ||
                    barT.ColorAssetId == assetId,
                BarLElement barL =>
                    barL.Image1AssetId == assetId ||
                    barL.Image2AssetId == assetId,
                BarSElement barS =>
                    barS.Color1AssetId == assetId ||
                    barS.Color2AssetId == assetId,
                DigitElement digit =>
                    digit.FontAssetId == assetId ||
                    digit.ColorAssetId == assetId,
                TicksElement ticks =>
                    ticks.ImageAssetId == assetId ||
                    ticks.ColorAssetId == assetId,
                _ => false
            };
        }

        /// <summary>
        /// Удаляет из библиотеки все ассеты, на которые не ссылается ни один элемент.
        /// Физические файлы на диске не удаляются — это произойдёт при сохранении проекта.
        /// </summary>
        /// <param name="elements">Коллекция элементов для проверки ссылок.</param>
        /// <returns>Количество удалённых ассетов по каждому типу.</returns>
        public (int ImagesRemoved, int ColorsRemoved, int FontsRemoved) RemoveUnusedAssets(IEnumerable<Element> elements)
        {
            var elementsList = elements.ToList();

            var unusedImages = _images.Where(img => !IsAssetUsed(img.Id, elementsList)).ToList();
            var unusedColors = _colors.Where(col => !IsAssetUsed(col.Id, elementsList)).ToList();
            var unusedFonts = _fonts.Where(fnt => !IsAssetUsed(fnt.Id, elementsList)).ToList();

            foreach (var img in unusedImages) _images.Remove(img);
            foreach (var col in unusedColors) RemoveColor(col);
            foreach (var fnt in unusedFonts) _fonts.Remove(fnt);

            return (unusedImages.Count, unusedColors.Count, unusedFonts.Count);
        }

        /// <summary>
        /// Освобождает файловые ресурсы ассетов, которые могут держать
        /// рабочую папку занятой. Вызывать перед очисткой `_work/`.
        /// </summary>
        public void ReleaseResources()
        {
            foreach (var font in _fonts)
                font.Release();
        }

        /// <summary>
        /// Очищает все коллекции ассетов.
        /// Используется при создании нового проекта или загрузке существующего.
        /// </summary>
        public void Clear()
        {
            foreach (var color in _colors)
                color.PropertyChanged -= OnColorPropertyChanged;

            _images.Clear();
            _colors.Clear();
            _fonts.Clear();
        }
    }
}
