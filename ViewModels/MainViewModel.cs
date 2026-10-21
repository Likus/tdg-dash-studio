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
            // Подписываемся на изменения элементов для управления IsDirty
            // Подписываемся на изменения элементов
            Editor.ElementsChanged += (_, _) => MarkAsDirty();

            // Подписываемся на изменения ассетов
            Assets.AssetsChanged += (_, _) => MarkAsDirty();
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