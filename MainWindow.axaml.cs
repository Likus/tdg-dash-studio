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
        }

        private void MainWindow_KeyDown(object? sender, KeyEventArgs e)
        {
            // Будут обработчики Esc и Delete
        }
    }
}