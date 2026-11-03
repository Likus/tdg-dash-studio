// ============================================================================
// MainViewModel.cs
// ============================================================================
// Центральный координатор главного окна приложения.
// Создаёт и связывает специализированные ViewModel.
// 
// Автор: Likus
// 10.2026
// ============================================================================

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using tdg_dash_studio.Models;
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
        public ElementTypeRegistry TypeRegistry { get; }
        public ObservableCollection<Notification> Notifications => _notificationService.Notifications;
        public IEnumerable<int> PageNumbers => Enumerable.Range(1, 10);

        public ProjectViewModel Project { get; }
        public EditorViewModel EditorVM { get; }
        public AssetLibraryViewModel AssetsVM { get; }

        private readonly NotificationService _notificationService;

        // Публичные свойства для биндинга IsEnabled кнопок
        public bool CanUndo => Project.History.CanUndo;
        public bool CanRedo => Project.History.CanRedo;


        public MainViewModel(DialogService dialogService, NotificationService notificationService)
        {
            _notificationService = notificationService ?? throw new ArgumentNullException(nameof(notificationService));

            Editor = new EditorState();
            Assets = new AssetLibrary();
            TypeRegistry = new ElementTypeRegistry();

            //var storage = new ProjectStorage();
            //storage.InitializeWorkDirectory();

            Project = new ProjectViewModel(Editor, Assets, dialogService, notificationService, CreateSnapshotInternal);
            EditorVM = new EditorViewModel(Editor, Assets, dialogService, notificationService, Project.MarkAsDirty, Project.History);
            AssetsVM = new AssetLibraryViewModel(Assets, Editor, dialogService, notificationService, Project.MarkAsDirty);

            Project.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName == nameof(ProjectViewModel.WindowTitle))
                    OnPropertyChanged(nameof(WindowTitle));
            };

            // Пробрасываем уведомления EditorVM в MainViewModel.
            // XAML (панель свойств, список элементов) биндится на MainViewModel,
            // поэтому без этого UI не узнаёт об изменениях, сделанных внутри EditorVM:
            // например, после смены страницы или при переключении режима заливки.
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

            // В конструкторе MainViewModel, после создания EditorVM:
            Editor.ElementsCollectionChanged += (s, e) => OnPropertyChanged(nameof(ElementsOnCurrentPage));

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
                CreatedAt = DateTimeOffset.UtcNow.ToString("O"),
                ModifiedAt = DateTimeOffset.UtcNow.ToString("O"),
                TotalPages = AppInfo.TotalPages
            },
            Canvas = new CanvasSettings { Width = 1920, Height = 1080 },
            Pages = new List<int> { Editor.CurrentPage },
            Assets = new ProjectAssets
            {
                Images = new ObservableCollection<ImageAsset>(Assets.Images),
                Colors = new ObservableCollection<ColorAsset>(Assets.Colors),
                Fonts = new ObservableCollection<FontAsset>(Assets.Fonts)
            },
            Elements = Editor.Elements.ToList()
        };

        // === ДЕЛЕГИРУЮЩИЕ СВОЙСТВА ДЛЯ XAML-БИНДИНГОВ ===
        
        // Заголовок окна
        public string WindowTitle => Project.WindowTitle;

        // Элементы на текущей странице
        public IEnumerable<Element> ElementsOnCurrentPage => EditorVM.ElementsOnCurrentPage;

        // Коллекции ассетов (для ListBox в AssetLibraryPanel и ComboBox в PropertiesPanel)
        public ReadOnlyObservableCollection<ImageAsset> Images => AssetsVM.Images;
        public ReadOnlyObservableCollection<ColorAsset> Colors => AssetsVM.Colors;
        public ReadOnlyObservableCollection<FontAsset> Fonts => AssetsVM.Fonts;

        // Выделение и состояние редактора.
        // Единственный источник истины — EditorVM.SelectedElement:
        // так смена страницы, удаление элемента и клик по холсту не рассинхронизируют панель свойств.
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
        public bool IsGradientMode => EditorVM.IsGradientMode;
        public bool HasSelectedAsset => AssetsVM.HasSelectedAsset;
        
        // Свойства заливки прямоугольника
        public string[] FillModeOptions => EditorVM.FillModeOptions;
        public int SelectedFillModeIndex { get => EditorVM.SelectedFillModeIndex; set => EditorVM.SelectedFillModeIndex = value; }
        public ColorAsset? SelectedFillColor { get => EditorVM.SelectedFillColor; set => EditorVM.SelectedFillColor = value; }
        public ColorAsset? SelectedSecondaryColor { get => EditorVM.SelectedSecondaryColor; set => EditorVM.SelectedSecondaryColor = value; }
        
        // Выделенные ассеты
        // В MainViewModel.cs, замени старые свойства на эти:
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