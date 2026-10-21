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
                // Добавляем тестовый элемент
                vm.Editor.AddElement(new Models.Element
                {
                    Name = "Test Element",
                    X = 100,
                    Y = 100,
                    Width = 150,
                    Height = 100
                });
            }
            // Тестовые цвета
        vm.Assets.AddColor(new Models.ColorAsset { Name = "White", Hex = "#FFFFFFFF" });
        vm.Assets.AddColor(new Models.ColorAsset { Name = "Green", Hex = "#FF19CE3D" });
        vm.Assets.AddColor(new Models.ColorAsset { Name = "Red", Hex = "#FFFF0000" });

        Console.WriteLine($"[MVVM] Colors in Lib: {vm.Assets.Colors.Count}");
        }

        private void MainWindow_KeyDown(object? sender, KeyEventArgs e)
        {
            // Будут обработчики Esc и Delete
        }
    }
}