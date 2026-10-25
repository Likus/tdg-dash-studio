// ============================================================================
// MainViewModel.cs
// ============================================================================
// Центральный ViewModel главного окна приложения.
// Хранит состояние редактора: элементы, ассеты, выделение, флаг сохранения.
// Служит посредником между View (MainWindow) и моделями данных.
// 
// Автор: Likus
// 21.10.2026
// ============================================================================
using System;
using System.Linq;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Threading.Tasks;
using tdg_dash_studio.Models;
using tdg_dash_studio.Views.Components;
using Avalonia.Platform.Storage;

namespace tdg_dash_studio.ViewModels
{
    /// <summary>
    /// ViewModel для главного окна редактора.
    /// Управляет состоянием проекта и предоставляет команды для UI.
    /// </summary>
    public class MainViewModel : ObservableObject
    {
        private readonly Services.DialogService _dialogService;
        private readonly Services.NotificationService _notificationService;

        /// <summary>
        /// Состояние редактора: элементы и текущая страница.
        /// </summary>
        public EditorState Editor { get; } = new();
        /// <summary>
        /// Библиотека ресурсов: изображения, цвета, шрифты.
        /// </summary>
        public AssetLibrary Assets { get; } = new();

        public Services.DialogService DialogService => _dialogService;
        public Services.NotificationService NotificationService => _notificationService;

        /// <summary>
        /// Коллекция активных уведомлений для биндинга в UI.
        /// </summary>
        public ObservableCollection<Notification> Notifications => _notificationService.Notifications;

        private readonly Services.AutosaveService _autosave;
        
        private Element? _selectedElement;
        /// <summary>
        /// Выделенный элемент. null означает отсутствие выделения.
        /// Является состоянием сессии редактирования и не сохраняется в проект.
        /// </summary>
        public Element? SelectedElement
        {
            get => _selectedElement;
            set
            {
                if (SetProperty(ref _selectedElement, value))
                {
                    if (value != null)
                    {
                        SelectedFillModeIndex = (int)value.FillMode;
                        SelectedFillColor = string.IsNullOrEmpty(value.ColorAssetId) 
                            ? null 
                            : Assets.FindColorById(value.ColorAssetId);
                        SelectedSecondaryColor = string.IsNullOrEmpty(value.SecondaryColorAssetId) 
                            ? null 
                            : Assets.FindColorById(value.SecondaryColorAssetId);
                    }
                    else
                    {
                        SelectedFillModeIndex = 0;
                        SelectedFillColor = null;
                        SelectedSecondaryColor = null;
                    }

                    OnPropertyChanged(nameof(IsRectangleSelected));
                    OnPropertyChanged(nameof(IsTextSelected));
                    OnPropertyChanged(nameof(IsImageSelected));
                    OnPropertyChanged(nameof(IsPictogramSelected));
                    OnPropertyChanged(nameof(HasSelection));
                }
            }
        }

        /// <summary>
        /// Есть ли выделенный элемент. Управляет доступностью панели свойств.
        /// </summary>
        public bool HasSelection => _selectedElement is not null;

        private bool _isDirty;
        /// <summary>
        /// Флаг несохранённых изменений.
        /// Устанавливается автоматически при любом изменении элементов или ассетов.
        /// </summary>
        public bool IsDirty
        {
            get => _isDirty;
            private set
            {
                if (SetProperty(ref _isDirty, value))
                {
                    // Уведомляем, что WindowTitle тоже изменился
                    OnPropertyChanged(nameof(WindowTitle));
                }
            }
        }
        /// <summary>
        /// Заголовок главного окна.
        /// Включает индикатор несохранённых изменений (*).
        /// </summary>
        public string WindowTitle => IsDirty ? $"{AppInfo.Name} *" : AppInfo.Name;

        private readonly DateTimeOffset _createdAt;

        private string? _currentProjectPath;

        /// <summary>
        /// Диапазон доступных страниц (1-10) для привязки в UI.
        /// </summary>
        public IEnumerable<int> PageNumbers => Enumerable.Range(1, 10);

        /// <summary>
        /// Элементы текущей страницы для отображения в списке.
        /// </summary>
        public IEnumerable<Element> ElementsOnCurrentPage 
            => Editor.GetElementsForPage(Editor.CurrentPage);

        public Services.ElementTypeRegistry TypeRegistry { get; } = new Services.ElementTypeRegistry();

        // Хелпер-свойства для удобной привязки IsVisible в XAML (вместо сложных конвертеров)
        public bool IsRectangleSelected => SelectedElement?.Type == ElementType.Rectangle;
        public bool IsTextSelected => SelectedElement?.Type == ElementType.Text;
        public bool IsImageSelected => SelectedElement?.Type == ElementType.Image;
        public bool IsPictogramSelected => SelectedElement?.Type == ElementType.Pictogram;


        /// <summary>
        /// Создаёт MainViewModel с зависимостями.
        /// </summary>
        /// <param name="dialogService">Сервис для показа модальных диалогов.</param>
        /// <param name="notificationService">Сервис для показа уведомлений-тостов.</param>
        public MainViewModel(Services.DialogService dialogService, Services.NotificationService notificationService)
        {
            _dialogService = dialogService ?? throw new ArgumentNullException(nameof(dialogService));
            _notificationService = notificationService ?? throw new ArgumentNullException(nameof(notificationService));

            _createdAt = DateTimeOffset.UtcNow;

            var storage = new Services.ProjectStorage();
            
            // Инициализируем рабочую папку при старте
            storage.InitializeWorkDirectory();

            // Создаём сервис автосейва с задержкой 0.6 секунды
            _autosave = new Services.AutosaveService(storage, GetSnapshot, TimeSpan.FromSeconds(0.6));

            // Подписываемся на изменения элементов
            //Editor.ElementsCollectionChanged += (_, _) => {
            //    MarkAsDirty();
            //    _autosave.Trigger();
            //};

            // Подписываемся на изменения ассетов
            Assets.AssetsChanged += (_, _) => {
                MarkAsDirty();
                _autosave.Trigger();
            };

            // Подписываемся на изменение текущей страницы для сброса выделения
            Editor.PropertyChanged += OnEditorPropertyChanged;

            // Подписываемся на CollectionChanged для сброса выделения при удалении
            Editor.ElementsCollectionChanged += OnElementsCollectionChanged;

            // В конструкторе MainViewModel, после существующих подписок:
            Editor.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName == nameof(EditorState.CurrentPage))
                {
                    OnPropertyChanged(nameof(ElementsOnCurrentPage));
                }
            };
        }

        private void OnEditorPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(EditorState.CurrentPage))
            {
                SelectedElement = null;
            }
        }

        /// <summary>
        /// Реакция на добавление/удаление элементов: подписка на их свойства,
        /// сброс выделения при удалении, пометка проекта и запуск автосейва.
        /// </summary>
        private void OnElementsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            // Отписываемся от удалённых, иначе за ними будет тянуться подписка.
            if (e.OldItems is not null)
            {
                foreach (Element element in e.OldItems)
                    element.PropertyChanged -= OnElementPropertyChanged;
            }

            // Подписываемся на добавленные. Именно это заставляет автосейв
            // реагировать на правки координат и размеров в панели свойств.
            if (e.NewItems is not null)
            {
                foreach (Element element in e.NewItems)
                    element.PropertyChanged += OnElementPropertyChanged;
            }

            // Существующая логика сброса выделения.
            if (e.Action == NotifyCollectionChangedAction.Remove && SelectedElement is not null)
            {
                if (e.OldItems != null && e.OldItems.Contains(SelectedElement))
                {
                    SelectedElement = null;
                }
            }

            OnPropertyChanged(nameof(ElementsOnCurrentPage));

            MarkAsDirty();
            _autosave.Trigger();
        }

        /// <summary>
        /// Изменение свойства уже существующего элемента (X, Y, Width, Height, Name).
        /// Без этой подписки правки из панели свойств не попадали бы в автосейв.
        /// </summary>
        private void OnElementPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            MarkAsDirty();
            _autosave.Trigger();
        }

        /// <summary>
        /// Помечает проект как имеющий несохранённые изменения.
        /// </summary>
        public void MarkAsDirty()
        {
            if (!_isDirty)
            {
                IsDirty = true;
            }
        }

        /// <summary>
        /// Помечает проект как сохранённый (сбрасывает флаг изменений).
        /// </summary>
        public void MarkAsClean()
        {
            if (_isDirty)
            {
                IsDirty = false;
            }
        }

        /// <summary>
        /// Собирает текущее состояние редактора в ProjectDocument для сохранения.
        /// </summary>
        public ProjectDocument GetSnapshot() => new ProjectDocument
        {
            Metadata = new ProjectMetadata
            {
                Format = AppInfo.Name.Replace(" ", "_").ToUpper(), // "TDG_DASH_STUDIO"
                Version = AppInfo.FormatVersion,
                App = AppInfo.FullName,
                CreatedAt = _createdAt.ToString("O"),
                ModifiedAt = DateTimeOffset.UtcNow.ToString("O"),
                TotalPages = 10
            },
            Canvas = new CanvasSettings { Width = 1920, Height = 1080 }, // Пока хардкод, потом вынесем
            Pages = new List<int> { Editor.CurrentPage },
            Assets = new ProjectAssets
            {
                Images = new ObservableCollection<ImageAsset>(Assets.Images),
                Colors = new ObservableCollection<ColorAsset>(Assets.Colors),
                Fonts = new ObservableCollection<FontAsset>(Assets.Fonts)
            },
            Elements = [.. Editor.Elements]
        };
    
        /// <summary>
        /// Пытается обновить свойство выделенного элемента из строкового значения.
        /// Возвращает true при успехе, false при ошибке валидации.
        /// </qa>
        public bool TryUpdateElementProperty(string propertyName, string rawValue)
        {
            if (SelectedElement == null) return false;

            // Используем InvariantCulture, чтобы точка всегда была разделителем, независимо от настроек ОС
            var culture = System.Globalization.CultureInfo.InvariantCulture;

            switch (propertyName)
            {
                case nameof(Element.Name):
                    SelectedElement.Name = rawValue;
                    return true;

                case nameof(Element.X):
                    if (double.TryParse(rawValue, System.Globalization.NumberStyles.Any, culture, out double x))
                    {
                        SelectedElement.X = x;
                        return true;
                    }
                    NotificationService.ShowError("Координата X должна быть числом");
                    return false;

                case nameof(Element.Y):
                    if (double.TryParse(rawValue, System.Globalization.NumberStyles.Any, culture, out double y))
                    {
                        SelectedElement.Y = y;
                        return true;
                    }
                    NotificationService.ShowError("Координата Y должна быть числом");
                    return false;

                case nameof(Element.Width):
                    if (double.TryParse(rawValue, System.Globalization.NumberStyles.Any, culture, out double w) && w > 0)
                    {
                        SelectedElement.Width = w;
                        return true;
                    }
                    NotificationService.ShowError("Ширина должна быть числом больше 0");
                    return false;

                case nameof(Element.Height):
                    if (double.TryParse(rawValue, System.Globalization.NumberStyles.Any, culture, out double h) && h > 0)
                    {
                        SelectedElement.Height = h;
                        return true;
                    }
                    NotificationService.ShowError("Высота должна быть числом больше 0");
                    return false;
                case nameof(Element.Rotation):
                    if (double.TryParse(rawValue, System.Globalization.NumberStyles.Any, culture, out double r))
                    {
                        // Нормализуем угол в диапазон [0, 360)
                        r = r % 360;
                        if (r < 0) r += 360;
                        SelectedElement.Rotation = r;
                        return true;
                    }
                    NotificationService.ShowError("Угол поворота должен быть числом");
                    return false;
                default:
                    return false;
            }
        }

        /// <summary>
        /// Создаёт новый пустой проект.
        /// </summary>
        public async Task CreateNewProjectAsync()
        {
            if (IsDirty)
            {
                var confirmed = await DialogService.ShowConfirmAsync(
                    "Создать новый проект",
                    "Все несохранённые изменения будут потеряны. Продолжить?");
                
                if (!confirmed) return;
            }

            var storage = new Services.ProjectStorage();
            
            // Очищаем рабочую папку и состояние
            storage.ClearWorkDirectory();
            Editor.Clear();
            Assets.Clear();
            
            _currentProjectPath = null;
            MarkAsClean();
            NotificationService.ShowSuccess("Создан новый проект");
        }

        /// <summary>
        /// Открывает существующий проект из файла .tdgds.
        /// </summary>
        public async Task OpenProjectAsync()
        {
            if (IsDirty)
            {
                var confirmed = await DialogService.ShowConfirmAsync(
                    "Открыть проект",
                    "Все несохранённые изменения будут потеряны. Продолжить?");
                
                if (!confirmed) return;
            }

            var fileTypes = new FilePickerFileType[]
            {
                new FilePickerFileType("Проект TDG Dash Studio")
                {
                    Patterns = new[] { "*.tdgds" }
                }
            };

            var filePath = await DialogService.ShowOpenFileDialogAsync("Открыть проект", fileTypes);
            if (string.IsNullOrEmpty(filePath)) return;

            try
            {
                NotificationService.ShowInfo("Загрузка проекта...");
                
                var storage = new Services.ProjectStorage();
                
                // Распаковка может занять время, делаем в фоновом потоке.
                // Получаем статус проверки контрольной суммы.
                bool isChecksumValid = await Task.Run(() => storage.LoadFromFile(filePath));
                
                var document = storage.LoadProjectJson();
                
                if (document != null)
                {
                    Editor.Clear();
                    Assets.Clear();
                    
                    if (document.Elements != null)
                        foreach (var element in document.Elements) Editor.AddElement(element);
                    
                    if (document.Assets != null)
                    {
                        if (document.Assets.Images != null)
                            foreach (var img in document.Assets.Images) Assets.AddImage(img);
                        if (document.Assets.Colors != null)
                            foreach (var col in document.Assets.Colors) Assets.AddColor(col);
                        if (document.Assets.Fonts != null)
                            foreach (var font in document.Assets.Fonts) Assets.AddFont(font);
                    }
                    
                    _currentProjectPath = filePath;
                    MarkAsClean();
                    
                    if (!isChecksumValid)
                    {
                        NotificationService.ShowWarning("⚠️ Проект открыт, но контрольная сумма не совпадает. Файл мог быть повреждён.");
                    }
                    else
                    {
                        NotificationService.ShowSuccess($"Проект открыт: {System.IO.Path.GetFileName(filePath)}");
                    }
                }
                else
                {
                    NotificationService.ShowError("Не удалось прочитать данные проекта (файл пуст или повреждён).");
                }
            }
            catch (Exception ex)
            {
                NotificationService.ShowError($"Ошибка открытия: {ex.Message}");
            }
        }

        /// <summary>
        /// Сохраняет текущий проект (или вызывает "Сохранить как", если путь не задан).
        /// </summary>
        public async Task SaveProjectAsync()
        {
            if (string.IsNullOrEmpty(_currentProjectPath))
            {
                await SaveProjectAsAsync();
                return;
            }

            await ExecuteSaveAsync(_currentProjectPath);
        }

        /// <summary>
        /// Сохраняет проект в новый файл .tdgds.
        /// </summary>
        public async Task SaveProjectAsAsync()
        {
            var fileTypes = new FilePickerFileType[]
            {
                new FilePickerFileType("Проект TDG Dash Studio")
                {
                    Patterns = new[] { "*.tdgds" }
                }
            };

            var filePath = await DialogService.ShowSaveFileDialogAsync("Сохранить проект как", "project",fileTypes);
            if (string.IsNullOrEmpty(filePath)) return;

            _currentProjectPath = filePath;
            await ExecuteSaveAsync(_currentProjectPath);
        }

        /// <summary>
        /// Внутренний метод выполнения сохранения.
        /// </summary>
        private async Task ExecuteSaveAsync(string filePath)
        {
            try
            {
                NotificationService.ShowInfo("Сохранение проекта...");
                
                var storage = new Services.ProjectStorage();
                var document = GetSnapshot(); // См. Шаг 3 ниже
                
                // 1. Сохраняем JSON в рабочую папку
                storage.SaveProjectJson(document);
                
                // 2. Упаковываем в .tdgds (в фоне, чтобы не морозить UI)
                await Task.Run(() => storage.SaveToFile(filePath));
                
                MarkAsClean();
                NotificationService.ShowSuccess($"Проект сохранён: {System.IO.Path.GetFileName(filePath)}");
            }
            catch (Exception ex)
            {
                NotificationService.ShowError($"Ошибка сохранения: {ex.Message}");
            }
        }
    
        /// <summary>
        /// Перемещает выделенный элемент выше в списке (увеличивает z-order).
        /// </summary>
        public void MoveElementUp()
        {
            if (SelectedElement == null) return;
            Editor.MoveElementUp(SelectedElement);
        }

        /// <summary>
        /// Перемещает выделенный элемент ниже в списке (уменьшает z-order).
        /// </summary>
        public void MoveElementDown()
        {
            if (SelectedElement == null) return;
            Editor.MoveElementDown(SelectedElement);
        }

        /// <summary>
        /// Удаляет выделенный элемент с подтверждением.
        /// </summary>
        public async Task RemoveElementAsync()
        {
            if (SelectedElement == null) return;
            
            var confirmed = await DialogService.ShowConfirmAsync(
                "Удалить элемент",
                $"Вы уверены, что хотите удалить \"{SelectedElement.Name}\"?");
            
            if (confirmed)
            {
                Editor.RemoveElement(SelectedElement);
                SelectedElement = null;
            }
        }
    
        /// <summary>
        /// Запрашивает сохранение перед закрытием.
        /// Возвращает true, если можно закрывать; false, если пользователь отменил.
        /// </summary>
        public async Task<bool> SaveBeforeCloseAsync()
        {
            if (!IsDirty) return true; // Нечего сохранять
            
            var result = await DialogService.ShowYesNoCancelAsync(
                "Сохранить изменения?",
                "Проект содержит несохранённые изменения. Сохранить перед закрытием?");
            
            if (result == DialogResult.Yes)
            {
                await SaveProjectAsync();
                return !IsDirty; // Если сохранение прошло успешно, можно закрывать
            }
            else if (result == DialogResult.No)
            {
                return true; // Не сохранять, можно закрывать
            }
            else // Cancel
            {
                return false; // Отменить закрытие
            }
        }

        // --- Свойства для привязки коллекций и выделенных элементов ---

        public ReadOnlyObservableCollection<ImageAsset> Images => Assets.Images;
        public ReadOnlyObservableCollection<ColorAsset> Colors => Assets.Colors;
        public ReadOnlyObservableCollection<FontAsset> Fonts => Assets.Fonts;

        private ImageAsset? _selectedImage;
        public ImageAsset? SelectedImage 
        { 
            get => _selectedImage; 
            set
            {
                if(SetProperty(ref _selectedImage, value))
                {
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
                if(SetProperty(ref _selectedColor, value))
                {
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
                if(SetProperty(ref _selectedFont, value))
                {
                    OnPropertyChanged(nameof(HasSelectedAsset));
                }
            }
        }

        public bool HasSelectedAsset => SelectedImage != null || SelectedColor != null || SelectedFont != null;

        // --- Методы управления ассетами ---

        /// <summary>
        /// Добавляет изображение из файла.
        /// </summary>
        public async Task AddImageAsync()
        {
            var filters = new FilePickerFileType[]
            {
                new("Изображения") { Patterns = new[] { "*.png", "*.jpg", "*.jpeg", "*.bmp" } }
            };

            var filePath = await DialogService.ShowOpenFileDialogAsync("Добавить изображение", filters);
            if (string.IsNullOrEmpty(filePath)) return;

            try
            {
                var storage = new Services.ProjectStorage();
                var fileName = System.IO.Path.GetFileName(filePath);
                
                // Копируем в _work и получаем относительный путь
                var relativePath = storage.CopyImageToWork(filePath, fileName);
                
                var newImage = new ImageAsset
                {
                    FileName = fileName,
                    RelativePath = relativePath
                };
                
                Assets.AddImage(newImage);
                NotificationService.ShowSuccess($"Добавлено изображение: {fileName}");
            }
            catch (Exception ex)
            {
                NotificationService.ShowError($"Ошибка добавления изображения: {ex.Message}");
            }
        }

        /// <summary>
        /// Добавляет цвет через ввод HEX-кода.
        /// </summary>
        public async Task AddColorAsync()
        {
            var hex = await DialogService.ShowTextInputAsync("Добавить цвет", "Введите HEX-код (например, #FF0000 или #FFFF0000):", "#FFFFFFFF");
            if (string.IsNullOrWhiteSpace(hex)) return;

            // Простая валидация
            if (!hex.StartsWith("#") || (hex.Length != 7 && hex.Length != 9))
            {
                NotificationService.ShowError("Неверный формат HEX. Используйте #RRGGBB или #AARRGGBB");
                return;
            }

            try
            {
                // Проверка, что Avalonia может распарсить этот цвет
                _ = Avalonia.Media.Color.Parse(hex);
                
                var newColor = new ColorAsset
                {
                    Name = $"Color_{Assets.Colors.Count + 1}",
                    Hex = hex.ToUpper()
                };
                
                Assets.AddColor(newColor);
                NotificationService.ShowSuccess("Цвет добавлен");
            }
            catch
            {
                NotificationService.ShowError("Не удалось распознать цвет. Проверьте HEX-код.");
            }
        }

        /// <summary>
        /// Добавляет шрифт из файла.
        /// </summary>
        public async Task AddFontAsync()
        {
            var filters = new FilePickerFileType[]
            {
                new("Шрифты") { Patterns = new[] { "*.ttf", "*.otf", "*.fon" } }
            };

            var filePath = await DialogService.ShowOpenFileDialogAsync("Добавить шрифт", filters);
            if (string.IsNullOrEmpty(filePath)) return;

            try
            {
                var storage = new Services.ProjectStorage();
                var fileName = System.IO.Path.GetFileName(filePath);
                var relativePath = storage.CopyFontToWork(filePath, fileName);
                
                var newFont = new FontAsset
                {
                    FileName = fileName,
                    RelativePath = relativePath
                };
                
                Assets.AddFont(newFont);
                NotificationService.ShowSuccess($"Добавлен шрифт: {fileName}");
            }
            catch (Exception ex)
            {
                NotificationService.ShowError($"Ошибка добавления шрифта: {ex.Message}");
            }
        }

        /// <summary>
        /// Удаляет выбранный ассет (зависит от активной вкладки, но для простоты проверим все).
        /// </summary>
        public async Task RemoveSelectedAssetAsync()
        {
            string? assetId = null;
            string assetType = "";

            if (SelectedImage != null) { assetId = SelectedImage.Id; assetType = "изображение"; }
            else if (SelectedColor != null) { assetId = SelectedColor.Id; assetType = "цвет"; }
            else if (SelectedFont != null) { assetId = SelectedFont.Id; assetType = "шрифт"; }

            if (string.IsNullOrEmpty(assetId)) return;

            if (Assets.IsAssetUsed(assetId, Editor.Elements))
            {
                NotificationService.ShowError($"Невозможно удалить: {assetType} используется элементами на холсте.");
                return;
            }

            var confirmed = await DialogService.ShowConfirmAsync(
                "Удалить ассет", 
                $"Вы уверены, что хотите удалить этот {assetType}?");

            if (confirmed)
            {
                if (SelectedImage != null) Assets.RemoveImage(SelectedImage);
                else if (SelectedColor != null) Assets.RemoveColor(SelectedColor);
                else if (SelectedFont != null) Assets.RemoveFont(SelectedFont);

                SelectedImage = null;
                SelectedColor = null;
                SelectedFont = null;
                
                NotificationService.ShowSuccess($"{assetType} удалён");
            }
        }
    
        /// <summary>
        /// Пытается загрузить последний проект из рабочей папки _work/ при запуске приложения.
        /// Если проект не найден или пуст, инициализирует чистое состояние.
        /// </summary>
        public void TryLoadLastProject()
        {
            var storage = new Services.ProjectStorage();
            storage.InitializeWorkDirectory(); // Убеждаемся, что папка _work существует

            var document = storage.LoadProjectJson();

            if (document != null)
            {
                bool hasElements = document.Elements != null && document.Elements.Any();
                bool hasAssets = document.Assets != null && 
                                (document.Assets.Images.Any() || 
                                document.Assets.Colors.Any() || 
                                document.Assets.Fonts.Any());

                if (hasElements || hasAssets)
                {
                    // Загружаем элементы
                    Editor.Clear();
                    Assets.Clear();

                    if (document.Elements != null) // Теперь компилятор ЗНАЕТ, что document не null
                    {
                        foreach (var element in document.Elements)
                            Editor.AddElement(element);
                    }

                    // Загружаем ассеты
                    if (document.Assets != null)
                    {
                        if (document.Assets.Images != null)
                            foreach (var img in document.Assets.Images) Assets.AddImage(img);
                        if (document.Assets.Colors != null)
                            foreach (var col in document.Assets.Colors) Assets.AddColor(col);
                        if (document.Assets.Fonts != null)
                            foreach (var font in document.Assets.Fonts) Assets.AddFont(font);
                    }

                    _currentProjectPath = null;
                    MarkAsClean();
                    NotificationService.ShowInfo("Загружен последний сеанс работы");
                    return; // Успешно загрузили, выходим
                }
            }

            // Если document == null ИЛИ в нём нет контента -> чистый старт
            Editor.Clear();
            Assets.Clear();
            _currentProjectPath = null;
            MarkAsClean();
            NotificationService.ShowInfo("Создан новый пустой проект");
        }

        /// <summary>
        /// Добавляет новый прямоугольник на текущую страницу и выделяет его.
        /// </summary>
        public void AddRectangle()
        {
            var descriptor = TypeRegistry.GetDescriptor(ElementType.Rectangle);
            
            // Смещаем новый элемент немного, чтобы он не перекрывал предыдущий полностью
            int offset = (Editor.Elements.Count % 10) * 20; 

            var newElement = new Element
            {
                Type = ElementType.Rectangle,
                Name = $"Прямоугольник {Editor.Elements.Count + 1}",
                X = 100 + offset,
                Y = 100 + offset,
                Width = descriptor.DefaultWidth,
                Height = descriptor.DefaultHeight,
                Page = Editor.CurrentPage,
                FillMode = RectangleFillMode.Solid,
                ColorAssetId = "" // По умолчанию без заливки (или можно задать дефолтный ID)
            };

            Editor.AddElement(newElement);
            SelectedElement = newElement; // Сразу выделяем новый элемент
        }

        // Опции для ComboBox режима заливки
        public string[] FillModeOptions { get; } = new[] { "Сплошной", "Вертикальный градиент", "Горизонтальный градиент" };

        /// <summary>
        /// Возвращает true, если выбран режим градиентной заливки (для скрытия/показа поля вторичного цвета).
        /// </summary>
        public bool IsGradientMode => SelectedFillModeIndex == (int)RectangleFillMode.VerticalGradient 
                                || SelectedFillModeIndex == (int)RectangleFillMode.HorizontalGradient;

        private int _selectedFillModeIndex;
        public int SelectedFillModeIndex
        {
            get => _selectedFillModeIndex;
            set
            {
                if (SetProperty(ref _selectedFillModeIndex, value))
                {
                    if (SelectedElement != null && value >= 0 && value < FillModeOptions.Length)
                    {
                        SelectedElement.FillMode = (RectangleFillMode)value;
                    }
                    OnPropertyChanged(nameof(IsGradientMode));
                }
            }
        }

        private ColorAsset? _selectedFillColor;
        public ColorAsset? SelectedFillColor
        {
            get => _selectedFillColor;
            set
            {
                if (SetProperty(ref _selectedFillColor, value))
                {
                    if (SelectedElement != null)
                    {
                        SelectedElement.ColorAssetId = value?.Id ?? "";
                    }
                }
            }
        }

        private ColorAsset? _selectedSecondaryColor;
        public ColorAsset? SelectedSecondaryColor
        {
            get => _selectedSecondaryColor;
            set
            {
                if (SetProperty(ref _selectedSecondaryColor, value))
                {
                    if (SelectedElement != null)
                    {
                        SelectedElement.SecondaryColorAssetId = value?.Id ?? "";
                    }
                }
            }
        }
    }
}