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
            var vm = (ViewModels.MainViewModel)DataContext!;

            // Создаём два элемента на странице 1
            var element1 = new Models.Element { Name = "Element 1", Page = 1 };
            var element2 = new Models.Element { Name = "Element 2", Page = 1 };
            vm.Editor.AddElement(element1);
            vm.Editor.AddElement(element2);

            // Тест 1: Выделяем element1
            vm.SelectedElement = element1;
            Console.WriteLine($"[TEST 1] Select: {vm.SelectedElement?.Name}"); // Element 1

            // Тест 2: Удаляем выделенный элемент → выделение должно сброситься
            vm.Editor.RemoveElement(element1);
            Console.WriteLine($"[TEST 2] After delet: {vm.SelectedElement?.Name ?? "<non>"}"); // <нет>

            // Тест 3: Выделяем element2
            vm.SelectedElement = element2;
            Console.WriteLine($"[TEST 3] Select: {vm.SelectedElement?.Name}"); // Element 2

            // Тест 4: Меняем страницу → выделение должно сброситься
            vm.Editor.CurrentPage = 2;
            Console.WriteLine($"[TEST 4] After page change: {vm.SelectedElement?.Name ?? "<нет>"}"); // <нет>
        }

        private void MainWindow_KeyDown(object? sender, KeyEventArgs e)
        {
            // Будут обработчики Esc и Delete
        }
    }
}