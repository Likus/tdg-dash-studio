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
                // Создаём тестовые ассеты
                var redColor = new Models.ColorAsset { Name = "Red", Hex = "#FFFF0000" };
                var greenColor = new Models.ColorAsset { Name = "Green", Hex = "#FF19CE3D" };
                var blueColor = new Models.ColorAsset { Name = "Blue", Hex = "#FF0000FF" };
                
                vm.Assets.AddColor(redColor);
                vm.Assets.AddColor(greenColor);
                vm.Assets.AddColor(blueColor);

                // Создаём элемент, который ссылается только на красный цвет
                vm.Editor.AddElement(new Models.Element
                {
                    Name = "Test Element",
                    ColorAssetId = redColor.Id
                });

                Console.WriteLine($"[MVVM] Before clean: {vm.Assets.Colors.Count} colors");

                // Удаляем неиспользуемые
                var removed = vm.Assets.RemoveUnusedAssets(vm.Editor.Elements);

                Console.WriteLine($"[MVVM] After clean: {vm.Assets.Colors.Count} colors");
                Console.WriteLine($"[MVVM] Deleted: {removed.ImagesRemoved} img., {removed.ColorsRemoved} colors, {removed.FontsRemoved} fonts");
            }
        }

        private void MainWindow_KeyDown(object? sender, KeyEventArgs e)
        {
            // Будут обработчики Esc и Delete
        }
    }
}