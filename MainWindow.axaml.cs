using System;
using Avalonia.Controls;
using Avalonia.Input;

namespace tdg_dash_studio
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();

            // Подключаем ViewModel к окну
            DataContext = new ViewModels.MainViewModel();
            
            Opened += MainWindow_Opened;
            KeyDown += MainWindow_KeyDown;
        }

        private void MainWindow_Opened(object? sender, System.EventArgs e)
        {
            var vm = DataContext as ViewModels.MainViewModel;
            if (vm != null)
            {
                Console.WriteLine($"[MVVM] Title: {vm.WindowTitle}"); // Ожидается: TDG Dash Studio
                Console.WriteLine($"[MVVM] IsDirty: {vm.IsDirty}"); // Ожидается: False

                // Добавляем элемент — это должно установить IsDirty = true
                vm.Editor.AddElement(new Models.Element
                {
                    Name = "Test Element",
                    X = 100,
                    Y = 100,
                    Width = 150,
                    Height = 100
                });

                Console.WriteLine($"[MVVM] After Element Added:");
                Console.WriteLine($"[MVVM] Title: {vm.WindowTitle}"); // Ожидается: TDG Dash Studio *
                Console.WriteLine($"[MVVM] IsDirty: {vm.IsDirty}"); // Ожидается: True

                // Помечаем как сохранённый
                vm.MarkAsClean();

                Console.WriteLine($"[MVVM] After MarkAsClean():");
                Console.WriteLine($"[MVVM] Title: {vm.WindowTitle}"); // Ожидается: TDG Dash Studio
                Console.WriteLine($"[MVVM] IsDirty: {vm.IsDirty}"); // Ожидается: False
            }
        }

        private void MainWindow_KeyDown(object? sender, KeyEventArgs e)
        {
            // Будут обработчики Esc и Delete
        }
    }
}