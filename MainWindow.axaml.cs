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
            
            Opened += MainWindow_Opened;
            KeyDown += MainWindow_KeyDown;
        }

        private void MainWindow_Opened(object? sender, System.EventArgs e)
        {
            var vm = (ViewModels.MainViewModel)DataContext!;

// Добавляем тестовые элементы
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

            // Тестовое уведомление при запуске
            vm.NotificationService.ShowInfo("Приложение запущено");
        }

        private void MainWindow_KeyDown(object? sender, KeyEventArgs e)
        {
            // Будут обработчики Esc и Delete
        }
    }
}