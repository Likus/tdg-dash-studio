// ============================================================================
// MainViewModel.cs
// ============================================================================
// Центральный ViewModel главного окна приложения.
// Хранит состояние редактора: элементы, ассеты, выделение, флаг сохранения.
// Служит посредником между View (MainWindow) и моделями данных.
// 
// Автор: Likus
// 20.10.2026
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
        public EditorState Editor { get; } = new();
        public AssetLibrary Assets { get; } = new();

        private string _applicationTitle = "TDG Dash Studio";

        /// <summary>
        /// Заголовок главного окна приложения.
        /// В будущем будет включать индикатор несохранённых изменений (*).
        /// </summary>
        public string ApplicationTitle
        {
            get => _applicationTitle;
            set => SetProperty(ref _applicationTitle, value);
        }

        public MainViewModel()
        {
            // Подписываемся на изменения элементов для управления IsDirty
            Editor.ElementsChanged += (_, _) => 
            {
                // Пока просто выводим в консоль. В будущем здесь будет MarkAsDirty()
                Console.WriteLine("[MVVM] Element Added");
            };
            // Подписываемся на изменения ассетов
            Assets.AssetsChanged += (_, _) => 
            {
                Console.WriteLine("[MVVM] Assets Changed");
            };
        }
    }
}