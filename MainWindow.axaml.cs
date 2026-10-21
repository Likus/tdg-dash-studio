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
                // Тест 1: Добавление и поиск
                var redColor = new Models.ColorAsset { Name = "Red", Hex = "#FFFF0000" };
                vm.Assets.AddColor(redColor);
                
                var foundColor = vm.Assets.FindColorById(redColor.Id);
                Console.WriteLine($"[MVVM] Color finded: {foundColor?.Name}"); // Ожидается: Red

                // Тест 2: Поиск несуществующего
                var notFound = vm.Assets.FindColorById("nonexistent");
                Console.WriteLine($"[MVVM] No color: {notFound?.Name ?? "null"}"); // Ожидается: null

                // Тест 3: Валидация дубликатов
                try
                {
                    vm.Assets.AddColor(redColor); // Повторное добавление
                    Console.WriteLine("[MVVM] ERROR: duplicated color!");
                }
                catch (InvalidOperationException ex)
                {
                    Console.WriteLine($"[MVVM] Right: {ex.Message}");
                }

                // Тест 4: Очистка
                vm.Assets.AddColor(new Models.ColorAsset { Name = "Green", Hex = "#FF19CE3D" });
                Console.WriteLine($"[MVVM] Befor clean: {vm.Assets.Colors.Count} colors"); // Ожидается: 2
                vm.Assets.Clear();
                Console.WriteLine($"[MVVM] After clean: {vm.Assets.Colors.Count} colors"); // Ожидается: 0
            }
        }

        private void MainWindow_KeyDown(object? sender, KeyEventArgs e)
        {
            // Будут обработчики Esc и Delete
        }
    }
}