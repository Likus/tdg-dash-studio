using System;
using System.IO;
using Avalonia.Controls;
using Avalonia.Input;

namespace tdg_dash_studio
{
    public partial class MainWindow : Window
    {

        private bool _isClosingConfirmed = false;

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
        /// Пытается загрузить последний проект из _work/, либо создаёт новый.
        /// </summary>
        protected override void OnOpened(EventArgs e)
        {
            base.OnOpened(e);

            var vm = (ViewModels.MainViewModel)DataContext!;
            
            // Пытаемся восстановить последний сеанс
            vm.Project.TryLoadLastProject();
        }

        /// <summary>
        /// Обработка глобальных горячих клавиш окна.
        /// </summary>
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);

            var vm = DataContext as ViewModels.MainViewModel;
            if (vm == null) return;

            // Escape: снять выделение
            if (e.Key == Key.Escape && vm.SelectedElement != null)
            {
                vm.SelectedElement = null;
                e.Handled = true;
                return;
            }

            // Delete: удалить выделенный элемент через историю
            if (e.Key == Key.Delete && vm.SelectedElement != null)
            {
                _ = vm.EditorVM.RemoveElementAsync(); // Используем существующий метод с диалогом подтверждения
                e.Handled = true;
                return;
            }

            // Ctrl+Z: отмена
            if (e.Key == Key.Z && e.KeyModifiers == KeyModifiers.Control)
            {
                vm.Project.History.Undo();
                e.Handled = true;
                return;
            }

            // Ctrl+Shift+Z или Ctrl+Y: повтор
            if ((e.Key == Key.Z && e.KeyModifiers == (KeyModifiers.Control | KeyModifiers.Shift)) ||
                (e.Key == Key.Y && e.KeyModifiers == KeyModifiers.Control))
            {
                vm.Project.History.Redo();
                e.Handled = true;
                return;
            }
        }

        protected override async void OnClosing(WindowClosingEventArgs e)
        {
            base.OnClosing(e);

            // Если закрытие уже подтверждено, просто закрываемся
            if (_isClosingConfirmed) return;

            var vm = DataContext as ViewModels.MainViewModel;
            
            // Если есть несохранённые изменения, останавливаем закрытие и спрашиваем пользователя
            if (vm != null && vm.Project.IsDirty)
            {
                e.Cancel = true; // Останавливаем закрытие окна
                
                bool canClose = await vm.Project.SaveBeforeCloseAsync();
                
                if (canClose)
                {
                    _isClosingConfirmed = true;
                    this.Close(); // Вызываем закрытие снова, но теперь оно пройдёт без проверок
                }
            }
        }

        private async void OnCreateProjectClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            var vm = DataContext as ViewModels.MainViewModel;
            if (vm != null)
                await vm.Project.CreateNewProjectAsync();
        }

        private async void OnOpenProjectClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            var vm = DataContext as ViewModels.MainViewModel;
            if (vm != null)
                await vm.Project.OpenProjectAsync();
        }

        private async void OnSaveProjectClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            var vm = DataContext as ViewModels.MainViewModel;
            if (vm != null)
                await vm.Project.SaveProjectAsync();
        }

        private async void OnSaveProjectAsClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            var vm = DataContext as ViewModels.MainViewModel;
            if (vm != null)
                await vm.Project.SaveProjectAsAsync();
        }

        private void OnUndoClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            if (DataContext is ViewModels.MainViewModel vm)
                vm.Project.History.Undo();
        }

        private void OnRedoClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            if (DataContext is ViewModels.MainViewModel vm)
                vm.Project.History.Redo();
        }

        private void OnAddRectangleClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            if (DataContext is ViewModels.MainViewModel vm)
            {
                vm.EditorVM.AddRectangle();
            }
        }
    }
}