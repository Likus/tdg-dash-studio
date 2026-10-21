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

            // Тестовое уведомление при запуске
            vm.NotificationService.ShowInfo("Приложение запущено");
            vm.NotificationService.ShowSuccess("Приложение запущено");
            vm.NotificationService.ShowWarning("Приложение запущено");
            vm.NotificationService.ShowError("Приложение запущено");
        }

        private void MainWindow_KeyDown(object? sender, KeyEventArgs e)
        {
            // Будут обработчики Esc и Delete
        }
    }
}