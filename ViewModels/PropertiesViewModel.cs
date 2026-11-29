// ============================================================================
// PropertiesViewModel.cs
// ============================================================================
// Фасад для панели свойств: объединяет выбранный элемент редактора
// и ресурсы библиотеки. Главное окно больше не дублирует эти свойства.
//
// Автор: Likus
// 28.11.2026
// ============================================================================

using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Threading.Tasks;
using tdg_dash_studio.Models;
using TextAlignment = tdg_dash_studio.Models.TextAlignment;

namespace tdg_dash_studio.ViewModels
{
    /// <summary>
    /// Свойства выбранного элемента и ресурсы для панели свойств.
    /// </summary>
    public sealed class PropertiesViewModel : ObservableObject
    {
        private readonly EditorViewModel _editor;
        private readonly AssetLibraryViewModel _assets;

        public PropertiesViewModel(
            EditorViewModel editor,
            AssetLibraryViewModel assets,
            ProjectViewModel project,
            AssetLibrary library)
        {
            _editor = editor;
            _assets = assets;
            Project = project;
            Assets = library;

            _editor.PropertyChanged += OnChildPropertyChanged;
            _assets.PropertyChanged += OnChildPropertyChanged;
        }

        public EditorViewModel EditorVM => _editor;
        public ProjectViewModel Project { get; }
        public AssetLibrary Assets { get; }

        private void OnChildPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (!string.IsNullOrEmpty(e.PropertyName))
                OnPropertyChanged(e.PropertyName);
        }

        public ReadOnlyObservableCollection<ImageAsset> Images => _assets.Images;
        public ReadOnlyObservableCollection<ColorAsset> Colors => _assets.Colors;
        public ReadOnlyObservableCollection<FontAsset> Fonts => _assets.Fonts;
        public bool HasSelectedAsset => _assets.HasSelectedAsset;

        public Element? SelectedElement
        {
            get => _editor.SelectedElement;
            set => _editor.SelectedElement = value;
        }

        public bool HasSelection => _editor.HasSelection;
        public bool IsRectangleSelected => _editor.IsRectangleSelected;
        public bool IsTextSelected => _editor.IsTextSelected;
        public bool IsImageSelected => _editor.IsImageSelected;
        public bool IsPictogramSelected => _editor.IsPictogramSelected;
        public bool IsDigitSelected => _editor.IsDigitSelected;
        public bool IsArrowSelected => _editor.IsArrowSelected;

        public bool SelectedArrowPreviewEnabled
        {
            get => _editor.SelectedArrowPreviewEnabled;
            set => _editor.SelectedArrowPreviewEnabled = value;
        }

        public bool IsBarTSelected => _editor.IsBarTSelected;
        public string[] BarTOrientationOptions => _editor.BarTOrientationOptions;

        public int SelectedBarTOrientationIndex
        {
            get => _editor.SelectedBarTOrientationIndex;
            set => _editor.SelectedBarTOrientationIndex = value;
        }

        public bool SelectedBarTReColor
        {
            get => _editor.SelectedBarTReColor;
            set => _editor.SelectedBarTReColor = value;
        }

        public bool IsBarLSelected => _editor.IsBarLSelected;
        public string[] BarLOrientationOptions => _editor.BarLOrientationOptions;

        public int SelectedBarLOrientationIndex
        {
            get => _editor.SelectedBarLOrientationIndex;
            set => _editor.SelectedBarLOrientationIndex = value;
        }

        public ImageAsset? SelectedBarLImage1
        {
            get => _editor.SelectedBarLImage1;
            set => _editor.SelectedBarLImage1 = value;
        }

        public ImageAsset? SelectedBarLImage2
        {
            get => _editor.SelectedBarLImage2;
            set => _editor.SelectedBarLImage2 = value;
        }

        public bool IsBarSSelected => _editor.IsBarSSelected;
        public string[] BarSTypeOptions => _editor.BarSTypeOptions;

        public int SelectedBarSTypeIndex
        {
            get => _editor.SelectedBarSTypeIndex;
            set => _editor.SelectedBarSTypeIndex = value;
        }

        public ColorAsset? SelectedBarSColor1
        {
            get => _editor.SelectedBarSColor1;
            set => _editor.SelectedBarSColor1 = value;
        }

        public ColorAsset? SelectedBarSColor2
        {
            get => _editor.SelectedBarSColor2;
            set => _editor.SelectedBarSColor2 = value;
        }

        public bool IsTicksSelected => _editor.IsTicksSelected;
        public string[] TicksTypeOptions => _editor.TicksTypeOptions;

        public int SelectedTicksTypeIndex
        {
            get => _editor.SelectedTicksTypeIndex;
            set => _editor.SelectedTicksTypeIndex = value;
        }

        public bool SelectedTicksReColor
        {
            get => _editor.SelectedTicksReColor;
            set => _editor.SelectedTicksReColor = value;
        }

        public ImageAsset? SelectedElementImage
        {
            get => _editor.SelectedElementImage;
            set => _editor.SelectedElementImage = value;
        }

        public ColorAsset? SelectedElementColor
        {
            get => _editor.SelectedElementColor;
            set => _editor.SelectedElementColor = value;
        }

        public FontAsset? SelectedElementFont
        {
            get => _editor.SelectedElementFont;
            set => _editor.SelectedElementFont = value;
        }

        /// <summary>
        /// Подключает новый шрифт из свойств элемента.
        /// </summary>
        public Task<FontAsset?> AddFontAsync() => _assets.AddFontAsync();

        public TextAlignment SelectedElementTextAlignment
        {
            get => _editor.SelectedElementTextAlignment;
            set => _editor.SelectedElementTextAlignment = value;
        }

        public TextAlignment[] TextAlignmentOptions => _editor.TextAlignmentOptions;
        public string[] DigitFormatOptions => _editor.DigitFormatOptions;

        public int SelectedDigitFormatIndex
        {
            get => _editor.SelectedDigitFormatIndex;
            set => _editor.SelectedDigitFormatIndex = value;
        }

        public bool IsGradientMode => _editor.IsGradientMode;
        public string[] FillModeOptions => _editor.FillModeOptions;

        public int SelectedFillModeIndex
        {
            get => _editor.SelectedFillModeIndex;
            set => _editor.SelectedFillModeIndex = value;
        }

        public ColorAsset? SelectedFillColor
        {
            get => _editor.SelectedFillColor;
            set => _editor.SelectedFillColor = value;
        }

        public ColorAsset? SelectedSecondaryColor
        {
            get => _editor.SelectedSecondaryColor;
            set => _editor.SelectedSecondaryColor = value;
        }
    }
}
