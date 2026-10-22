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
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using tdg_dash_studio.Models;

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

                default:
                    return false;
            }
        }
    }
}