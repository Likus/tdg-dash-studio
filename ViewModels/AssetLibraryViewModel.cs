// ============================================================================
// AssetLibraryViewModel.cs
// ============================================================================
// Управляет библиотекой ресурсов: добавление, удаление и выделение ассетов.
//
// Автор: Likus
// 28.11.2026
// ============================================================================

using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Platform.Storage;
using tdg_dash_studio.Models;
using tdg_dash_studio.Services;
using tdg_dash_studio.Views.Components;

namespace tdg_dash_studio.ViewModels
{
    /// <summary>
    /// Управляет библиотекой ресурсов проекта.
    /// </summary>
    public class AssetLibraryViewModel : ObservableObject
    {
        private readonly AssetLibrary _assets;
        private readonly EditorState _editor;
        private readonly DialogService _dialogService;
        private readonly NotificationService _notificationService;
        private readonly Action _onStateChanged;

        public AssetLibraryViewModel(
            AssetLibrary assets,
            EditorState editor,
            DialogService dialogService,
            NotificationService notificationService,
            Action onStateChanged)
        {
            _assets = assets ?? throw new ArgumentNullException(nameof(assets));
            _editor = editor ?? throw new ArgumentNullException(nameof(editor));
            _dialogService = dialogService ?? throw new ArgumentNullException(nameof(dialogService));
            _notificationService = notificationService ?? throw new ArgumentNullException(nameof(notificationService));
            _onStateChanged = onStateChanged ?? throw new ArgumentNullException(nameof(onStateChanged));

            _editor.ElementsCollectionChanged += (_, _) => RefreshColorUsage();
        }

        public ReadOnlyObservableCollection<ImageAsset> Images => _assets.Images;
        public ReadOnlyObservableCollection<ColorAsset> Colors => _assets.Colors;
        public ReadOnlyObservableCollection<FontAsset> Fonts => _assets.Fonts;

        private ImageAsset? _selectedImage;
        public ImageAsset? SelectedImage { get => _selectedImage; set { if (SetProperty(ref _selectedImage, value)) OnPropertyChanged(nameof(HasSelectedAsset)); } }

        private ColorAsset? _selectedColor;
        public ColorAsset? SelectedColor
        {
            get => _selectedColor;
            set
            {
                if (!SetProperty(ref _selectedColor, value))
                    return;

                RefreshColorUsage();
                OnPropertyChanged(nameof(ColorUsageText));
                OnPropertyChanged(nameof(HasSelectedColor));
                OnPropertyChanged(nameof(HasSelectedAsset));
            }
        }

        private int _colorUsageCount;
        /// <summary>
        /// Сколько элементов ссылается на выбранный цвет.
        /// </summary>
        public int ColorUsageCount
        {
            get => _colorUsageCount;
            private set
            {
                if (SetProperty(ref _colorUsageCount, value))
                    OnPropertyChanged(nameof(ColorUsageText));
            }
        }

        /// <summary>
        /// Текст счётчика использования выбранного цвета.
        /// </summary>
        public string ColorUsageText => SelectedColor is null
            ? ""
            : $"Используется элементов: {ColorUsageCount}";

        /// <summary>
        /// Выбран ли цвет для редактора.
        /// </summary>
        public bool HasSelectedColor => SelectedColor != null;

        private FontAsset? _selectedFont;
        public FontAsset? SelectedFont { get => _selectedFont; set { if (SetProperty(ref _selectedFont, value)) OnPropertyChanged(nameof(HasSelectedAsset)); } }

        public bool HasSelectedAsset => SelectedImage != null || SelectedColor != null || SelectedFont != null;

        public async Task AddImageAsync()
        {
            var filters = new FilePickerFileType[] { new("Изображения") { Patterns = new[] { "*.png", "*.jpg", "*.jpeg", "*.bmp" } } };
            var filePath = await _dialogService.ShowOpenFileDialogAsync("Добавить изображение", filters);
            if (string.IsNullOrEmpty(filePath)) return;

            try
            {
                var storage = new ProjectStorage();
                var fileName = Path.GetFileName(filePath);
                var relativePath = storage.CopyImageToWork(filePath, fileName);

                _assets.AddImage(new ImageAsset { FileName = fileName, RelativePath = relativePath });
                _notificationService.ShowSuccess($"Добавлено изображение: {fileName}");
                _onStateChanged();
            }
            catch (Exception ex) { _notificationService.ShowError($"Ошибка добавления изображения: {ex.Message}"); }
        }

        public async Task AddColorAsync()
        {
            string defaultName = MakeUniqueColorName(
                $"Color_{_assets.Colors.Count + 1}");

            ColorEditResult? result = await _dialogService.ShowAddColorAsync(
                defaultName,
                "#FFFFFFFF");

            if (result is null)
                return;

            var color = new ColorAsset
            {
                Name = result.Name,
                Hex = result.Hex
            };

            _assets.AddColor(color);
            SelectedColor = color;
            _notificationService.ShowSuccess("Цвет добавлен");
            _onStateChanged();
        }

        /// <summary>
        /// Открывает модальный диалог имени и HEX выбранного цвета.
        /// Изменения применяются ко всем элементам с этим цветом.
        /// </summary>
        public async Task EditSelectedColorAsync()
        {
            if (SelectedColor is null)
                return;

            ColorEditResult? result = await _dialogService.ShowEditColorAsync(
                SelectedColor.Name,
                SelectedColor.Hex,
                ColorUsageText);

            if (result is null)
                return;

            bool changed = false;

            if (!string.Equals(SelectedColor.Name, result.Name, StringComparison.Ordinal))
            {
                SelectedColor.Name = result.Name;
                changed = true;
            }

            if (!string.Equals(SelectedColor.Hex, result.Hex, StringComparison.OrdinalIgnoreCase))
            {
                SelectedColor.Hex = result.Hex;
                changed = true;
            }

            if (!changed)
                return;

            _notificationService.ShowSuccess($"Цвет обновлён: {SelectedColor.Name}");
            _onStateChanged();
        }

        /// <summary>
        /// Создаёт копию выбранного цвета с новым ID.
        /// Элементы остаются на исходном цвете.
        /// </summary>
        public void DuplicateColor()
        {
            if (SelectedColor is null)
                return;

            var copy = new ColorAsset
            {
                Name = MakeUniqueColorName($"{SelectedColor.Name} копия"),
                Hex = SelectedColor.Hex
            };

            _assets.AddColor(copy);
            SelectedColor = copy;
            _notificationService.ShowSuccess($"Создан цвет: {copy.Name}");
            _onStateChanged();
        }

        private void RefreshColorUsage()
        {
            ColorUsageCount = _selectedColor is null
                ? 0
                : _assets.CountUsage(_selectedColor.Id, _editor.Elements);
        }

        private string MakeUniqueColorName(string baseName)
        {
            string name = baseName;
            int suffix = 2;

            while (_assets.Colors.Any(color =>
                       string.Equals(
                           color.Name,
                           name,
                           StringComparison.OrdinalIgnoreCase)))
            {
                name = $"{baseName} {suffix}";
                suffix++;
            }

            return name;
        }

        public async Task<FontAsset?> AddFontAsync()
        {
            var filters = new FilePickerFileType[] { new("Шрифты") { Patterns = new[] { "*.ttf", "*.otf", "*.fon" } } };
            var filePath = await _dialogService.ShowOpenFileDialogAsync("Добавить шрифт", filters);
            if (string.IsNullOrEmpty(filePath)) return null;

            try
            {
                var storage = new ProjectStorage();
                var fileName = Path.GetFileName(filePath);
                var relativePath = storage.CopyFontToWork(filePath, fileName);

                var asset = new FontAsset { FileName = fileName, RelativePath = relativePath };

                if (asset.IsFon && asset.FonFont is null)
                {
                    _notificationService.ShowError($"Не удалось прочитать .fon: {fileName}");
                    return null;
                }

                _assets.AddFont(asset);
                SelectedFont = asset;
                _notificationService.ShowSuccess($"Добавлен шрифт: {fileName}");
                _onStateChanged();
                return asset;
            }
            catch (Exception ex)
            {
                _notificationService.ShowError($"Ошибка добавления шрифта: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// Удаляет из библиотеки ассеты, на которые не ссылается ни один
        /// элемент текущего проекта.
        /// </summary>
        public async Task RemoveUnusedAssetsAsync()
        {
            if (!await _dialogService.ShowConfirmAsync(
                    "Удалить неиспользуемые",
                    "Удалить из библиотеки все ассеты, которые не используются элементами?"))
            {
                return;
            }

            var removed = _assets.RemoveUnusedAssets(_editor.Elements);
            int total = removed.ImagesRemoved +
                        removed.ColorsRemoved +
                        removed.FontsRemoved;

            if (total == 0)
            {
                _notificationService.ShowInfo("Неиспользуемых ассетов нет.");
                return;
            }

            _notificationService.ShowSuccess(
                $"Удалено: изображений — {removed.ImagesRemoved}, " +
                $"цветов — {removed.ColorsRemoved}, шрифтов — {removed.FontsRemoved}.");
            _onStateChanged();
        }

        public async Task RemoveSelectedAssetAsync()
        {
            string? assetId = null;
            string assetType = "";

            if (SelectedImage != null) { assetId = SelectedImage.Id; assetType = "изображение"; }
            else if (SelectedColor != null) { assetId = SelectedColor.Id; assetType = "цвет"; }
            else if (SelectedFont != null) { assetId = SelectedFont.Id; assetType = "шрифт"; }

            if (string.IsNullOrEmpty(assetId)) return;

            if (_assets.IsAssetUsed(assetId, _editor.Elements))
            {
                _notificationService.ShowError($"Невозможно удалить: {assetType} используется элементами на холсте.");
                return;
            }

            if (await _dialogService.ShowConfirmAsync("Удалить ассет", $"Вы уверены, что хотите удалить этот {assetType}?"))
            {
                if (SelectedImage != null) _assets.RemoveImage(SelectedImage);
                else if (SelectedColor != null) _assets.RemoveColor(SelectedColor);
                else if (SelectedFont != null) _assets.RemoveFont(SelectedFont);

                SelectedImage = null; SelectedColor = null; SelectedFont = null;
                _notificationService.ShowSuccess($"{assetType} удалён");
                _onStateChanged();
            }
        }
    }
}
