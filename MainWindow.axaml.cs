using System;
using System.IO;
using Avalonia.Controls;
using Avalonia.Input;

namespace tdg_dash_studio
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();

            // Создаём сервисы
            var notificationService = new Services.NotificationService();
            var dialogService = new Services.DialogService(this);

            // Подключаем ViewModel к окну
            DataContext = new ViewModels.MainViewModel(dialogService, notificationService);
        }

        /// <summary>
        /// Вызывается сразу после открытия окна.
        /// Используется для первоначальной настройки и тестовых данных.
        /// </summary>
        protected override void OnOpened(EventArgs e)
        {
            base.OnOpened(e); // Обязательно вызываем базовую реализацию

            var vm = (ViewModels.MainViewModel)DataContext!;

            // Добавляем тестовые элементы для демонстрации
            vm.Editor.AddElement(new Models.Element
            {
                Name = "Элемент 1",
                X = 100,
                Y = 100,
                Width = 150,
                Height = 100,
                Page = 1
            });

            vm.Editor.AddElement(new Models.Element
            {
                Name = "Элемент 2",
                X = 300,
                Y = 200,
                Width = 120,
                Height = 80,
                Page = 1
            });

            // Тестовое уведомление
            vm.NotificationService.ShowInfo("Приложение запущено");
        }

        /// <summary>
        /// Обработка глобальных горячих клавиш окна.
        /// </summary>
        protected override void OnKeyDown(Avalonia.Input.KeyEventArgs e)
        {
            base.OnKeyDown(e); // Всегда вызываем базовую реализацию

            if (e.Key == Avalonia.Input.Key.Escape)
            {
                var vm = DataContext as ViewModels.MainViewModel;
                if (vm != null)
                {
                    vm.SelectedElement = null;
                    e.Handled = true; // Останавливаем всплытие события
                }
            }
            
            // Здесь позже добавим обработку Key.Delete для удаления выделенного элемента
        }
    }
}