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
        /// <summary>
        /// Состояние редактора: элементы и текущая страница.
        /// </summary>
        public EditorState Editor { get; } = new();
        /// <summary>
        /// Библиотека ресурсов: изображения, цвета, шрифты.
        /// </summary>
        public AssetLibrary Assets { get; } = new();
        
        private Element? _selectedElement;
        /// <summary>
        /// Выделенный элемент. null означает отсутствие выделения.
        /// Является состоянием сессии редактирования и не сохраняется в проект.
        /// </summary>
        public Element? SelectedElement
        {
            get => _selectedElement;
            set => SetProperty(ref _selectedElement, value);
        }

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

        public MainViewModel()
        {
            // Подписываемся на изменения элементов
            Editor.ElementsCollectionChanged += (_, _) => MarkAsDirty();

            // Подписываемся на изменения ассетов
            Assets.AssetsChanged += (_, _) => MarkAsDirty();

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

        private void OnElementsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.Action == NotifyCollectionChangedAction.Remove && SelectedElement != null)
            {
                if (e.OldItems != null && e.OldItems.Contains(SelectedElement))
                {
                    SelectedElement = null;
                }
            }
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
    }
}