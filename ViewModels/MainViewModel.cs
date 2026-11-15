// ============================================================================
// MainViewModel.cs
// ============================================================================
// Центральный координатор главного окна приложения.
// Создаёт и связывает специализированные ViewModel.
// 
// Автор: Likus
// 08.11.2026
// ============================================================================

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using tdg_dash_studio.Models;
using tdg_dash_studio.Models.Logic;
using tdg_dash_studio.Services;
using tdg_dash_studio.Views.Components;

namespace tdg_dash_studio.ViewModels
{
    /// <summary>
    /// Координатор состояния главного окна. Делегирует логику специализированным ViewModel.
    /// </summary>
    public class MainViewModel : ObservableObject
    {
        public EditorState Editor { get; }
        public AssetLibrary Assets { get; }
        public LogicState Logic { get; }
        public ElementTypeRegistry TypeRegistry { get; }
        public ObservableCollection<Notification> Notifications => _notificationService.Notifications;
        public IEnumerable<int> PageNumbers => Enumerable.Range(1, 10);
        public IReadOnlyList<ElementTypeDescriptor> ToolbarItems { get; }

        public ProjectViewModel Project { get; }
        public EditorViewModel EditorVM { get; }
        public AssetLibraryViewModel AssetsVM { get; }
        public ExportViewModel ExportVM { get; }

        private readonly NotificationService _notificationService;

        public bool CanUndo => Project.History.CanUndo;
        public bool CanRedo => Project.History.CanRedo;

        /// <summary>
        /// Показывает предупреждение в общем списке уведомлений.
        /// </summary>
        public void ShowWarning(string message) =>
            _notificationService.ShowWarning(message);

        public MainViewModel(DialogService dialogService, NotificationService notificationService)
        {
            _notificationService = notificationService ?? throw new ArgumentNullException(nameof(notificationService));

            Editor = new EditorState();
            Assets = new AssetLibrary();
            Logic = new LogicState();
            TypeRegistry = new ElementTypeRegistry();
            ToolbarItems = TypeRegistry.GetAllDescriptors().ToList();

            Project = new ProjectViewModel(Editor, Assets, Logic, dialogService, notificationService, CreateSnapshotInternal);
            EditorVM = new EditorViewModel(Editor, Assets, dialogService, notificationService, Project.MarkAsDirty, Project.History, TypeRegistry);
            AssetsVM = new AssetLibraryViewModel(Assets, Editor, dialogService, notificationService, Project.MarkAsDirty);
            ExportVM = new ExportViewModel(Editor, Assets, Logic, dialogService, notificationService);

            Project.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName == nameof(ProjectViewModel.WindowTitle))
                    OnPropertyChanged(nameof(WindowTitle));
            };

            EditorVM.PropertyChanged += (_, e) =>
            {
                switch (e.PropertyName)
                {
                    case nameof(EditorViewModel.SelectedElement):
                    case nameof(EditorViewModel.HasSelection):
                    case nameof(EditorViewModel.IsRectangleSelected):
                    case nameof(EditorViewModel.IsTextSelected):
                    case nameof(EditorViewModel.IsImageSelected):
                    case nameof(EditorViewModel.IsPictogramSelected):
                    case nameof(EditorViewModel.IsDigitSelected):
                    case nameof(EditorViewModel.IsArrowSelected):
                    case nameof(EditorViewModel.SelectedArrowPreviewEnabled):
                    case nameof(EditorViewModel.IsBarTSelected):
                    case nameof(EditorViewModel.SelectedBarTOrientationIndex):
                    case nameof(EditorViewModel.SelectedBarTReColor):
                    case nameof(EditorViewModel.IsBarLSelected):
                    case nameof(EditorViewModel.SelectedBarLOrientationIndex):
                    case nameof(EditorViewModel.SelectedBarLImage1):
                    case nameof(EditorViewModel.SelectedBarLImage2):
                    case nameof(EditorViewModel.IsBarSSelected):
                    case nameof(EditorViewModel.SelectedBarSTypeIndex):
                    case nameof(EditorViewModel.SelectedBarSColor1):
                    case nameof(EditorViewModel.SelectedBarSColor2):
                    case nameof(EditorViewModel.IsTicksSelected):
                    case nameof(EditorViewModel.SelectedTicksTypeIndex):
                    case nameof(EditorViewModel.SelectedTicksReColor):
                    case nameof(EditorViewModel.SelectedElementImage):
                    case nameof(EditorViewModel.SelectedElementColor):
                    case nameof(EditorViewModel.SelectedElementFont):
                    case nameof(EditorViewModel.SelectedElementTextAlignment):
                    case nameof(EditorViewModel.SelectedDigitFormatIndex):
                    case nameof(EditorViewModel.IsGradientMode):
                    case nameof(EditorViewModel.SelectedFillModeIndex):
                    case nameof(EditorViewModel.SelectedFillColor):
                    case nameof(EditorViewModel.SelectedSecondaryColor):
                        OnPropertyChanged(e.PropertyName);
                        break;
                }
            };

            Project.History.HistoryChanged += (_, _) => 
            {
                OnPropertyChanged(nameof(CanUndo));
                OnPropertyChanged(nameof(CanRedo));
            };

            Editor.ElementsCollectionChanged += (s, e) =>
            {
                Logic.Reconcile(Editor.Elements);
                OnPropertyChanged(nameof(ElementsOnCurrentPage));
            };

            Editor.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName == nameof(EditorState.CurrentPage))
                    OnPropertyChanged(nameof(EditorVM.ElementsOnCurrentPage));
            };
        }

        private ProjectDocument CreateSnapshotInternal() => new ProjectDocument
        {
            Metadata = new ProjectMetadata
            {
                Format = AppInfo.FormatId,
                Version = AppInfo.FormatVersion,
                App = AppInfo.FullName,
                CreatedAt = Project.CreatedAt.ToString("O"),
                ModifiedAt = DateTimeOffset.UtcNow.ToString("O"),
                TotalPages = AppInfo.TotalPages
            },
            Canvas = new CanvasSettings { Width = 1024, Height = 600 },
            Assets = new ProjectAssets
            {
                Images = new ObservableCollection<ImageAsset>(Assets.Images),
                Colors = new ObservableCollection<ColorAsset>(Assets.Colors),
                Fonts = new ObservableCollection<FontAsset>(Assets.Fonts)
            },
            Elements = Editor.Elements.ToList(),
            Logic = Logic.ToDocument()
        };

        
        public string WindowTitle => Project.WindowTitle;

        public IEnumerable<Element> ElementsOnCurrentPage => EditorVM.ElementsOnCurrentPage;

        public ReadOnlyObservableCollection<ImageAsset> Images => AssetsVM.Images;
        public ReadOnlyObservableCollection<ColorAsset> Colors => AssetsVM.Colors;
        public ReadOnlyObservableCollection<FontAsset> Fonts => AssetsVM.Fonts;

        public Element? SelectedElement
        {
            get => EditorVM.SelectedElement;
            set => EditorVM.SelectedElement = value;
        }
        public bool HasSelection => EditorVM.HasSelection;
        public bool IsRectangleSelected => EditorVM.IsRectangleSelected;
        public bool IsTextSelected => EditorVM.IsTextSelected;
        public bool IsImageSelected => EditorVM.IsImageSelected;
        public bool IsPictogramSelected => EditorVM.IsPictogramSelected;
        public bool IsDigitSelected => EditorVM.IsDigitSelected;
        public bool IsArrowSelected => EditorVM.IsArrowSelected;
        public bool SelectedArrowPreviewEnabled
        {
            get => EditorVM.SelectedArrowPreviewEnabled;
            set => EditorVM.SelectedArrowPreviewEnabled = value;
        }
        public bool IsBarTSelected => EditorVM.IsBarTSelected;
        public string[] BarTOrientationOptions => EditorVM.BarTOrientationOptions;
        public int SelectedBarTOrientationIndex
        {
            get => EditorVM.SelectedBarTOrientationIndex;
            set => EditorVM.SelectedBarTOrientationIndex = value;
        }
        public bool SelectedBarTReColor
        {
            get => EditorVM.SelectedBarTReColor;
            set => EditorVM.SelectedBarTReColor = value;
        }
        public bool IsBarLSelected => EditorVM.IsBarLSelected;
        public string[] BarLOrientationOptions => EditorVM.BarLOrientationOptions;
        public int SelectedBarLOrientationIndex
        {
            get => EditorVM.SelectedBarLOrientationIndex;
            set => EditorVM.SelectedBarLOrientationIndex = value;
        }
        public ImageAsset? SelectedBarLImage1
        {
            get => EditorVM.SelectedBarLImage1;
            set => EditorVM.SelectedBarLImage1 = value;
        }
        public ImageAsset? SelectedBarLImage2
        {
            get => EditorVM.SelectedBarLImage2;
            set => EditorVM.SelectedBarLImage2 = value;
        }
        public bool IsBarSSelected => EditorVM.IsBarSSelected;
        public string[] BarSTypeOptions => EditorVM.BarSTypeOptions;
        public int SelectedBarSTypeIndex
        {
            get => EditorVM.SelectedBarSTypeIndex;
            set => EditorVM.SelectedBarSTypeIndex = value;
        }
        public ColorAsset? SelectedBarSColor1
        {
            get => EditorVM.SelectedBarSColor1;
            set => EditorVM.SelectedBarSColor1 = value;
        }
        public ColorAsset? SelectedBarSColor2
        {
            get => EditorVM.SelectedBarSColor2;
            set => EditorVM.SelectedBarSColor2 = value;
        }
        public bool IsTicksSelected => EditorVM.IsTicksSelected;
        public string[] TicksTypeOptions => EditorVM.TicksTypeOptions;
        public int SelectedTicksTypeIndex
        {
            get => EditorVM.SelectedTicksTypeIndex;
            set => EditorVM.SelectedTicksTypeIndex = value;
        }
        public bool SelectedTicksReColor
        {
            get => EditorVM.SelectedTicksReColor;
            set => EditorVM.SelectedTicksReColor = value;
        }
        public ImageAsset? SelectedElementImage
        {
            get => EditorVM.SelectedElementImage;
            set => EditorVM.SelectedElementImage = value;
        }
        public ColorAsset? SelectedElementColor
        {
            get => EditorVM.SelectedElementColor;
            set => EditorVM.SelectedElementColor = value;
        }
        public FontAsset? SelectedElementFont
        {
            get => EditorVM.SelectedElementFont;
            set => EditorVM.SelectedElementFont = value;
        }
        public TextAlignment SelectedElementTextAlignment
        {
            get => EditorVM.SelectedElementTextAlignment;
            set => EditorVM.SelectedElementTextAlignment = value;
        }
        public TextAlignment[] TextAlignmentOptions => EditorVM.TextAlignmentOptions;
        public string[] DigitFormatOptions => EditorVM.DigitFormatOptions;
        public int SelectedDigitFormatIndex
        {
            get => EditorVM.SelectedDigitFormatIndex;
            set => EditorVM.SelectedDigitFormatIndex = value;
        }
        public bool IsGradientMode => EditorVM.IsGradientMode;
        public bool HasSelectedAsset => AssetsVM.HasSelectedAsset;
        
        public string[] FillModeOptions => EditorVM.FillModeOptions;
        public int SelectedFillModeIndex { get => EditorVM.SelectedFillModeIndex; set => EditorVM.SelectedFillModeIndex = value; }
        public ColorAsset? SelectedFillColor { get => EditorVM.SelectedFillColor; set => EditorVM.SelectedFillColor = value; }
        public ColorAsset? SelectedSecondaryColor { get => EditorVM.SelectedSecondaryColor; set => EditorVM.SelectedSecondaryColor = value; }
        
        private ImageAsset? _selectedImage;
        public ImageAsset? SelectedImage 
        { 
            get => _selectedImage; 
            set 
            { 
                if (SetProperty(ref _selectedImage, value))
                {
                    AssetsVM.SelectedImage = value;
                    OnPropertyChanged(nameof(HasSelectedAsset));
                }
            } 
        }

        private ColorAsset? _selectedColor;
        public ColorAsset? SelectedColor 
        { 
            get => _selectedColor; 
            set 
            { 
                if (SetProperty(ref _selectedColor, value))
                {
                    AssetsVM.SelectedColor = value;
                    OnPropertyChanged(nameof(HasSelectedAsset));
                }
            } 
        }

        private FontAsset? _selectedFont;
        public FontAsset? SelectedFont 
        { 
            get => _selectedFont; 
            set 
            { 
                if (SetProperty(ref _selectedFont, value))
                {
                    AssetsVM.SelectedFont = value;
                    OnPropertyChanged(nameof(HasSelectedAsset));
                }
            } 
        }
    }
}