using Avalonia.Controls;
using Avalonia.Input;

namespace tdg_dash_studio
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            
            Opened += MainWindow_Opened;
            KeyDown += MainWindow_KeyDown;
        }

        private void MainWindow_Opened(object? sender, System.EventArgs e)
        {
            // Будет вызов ViewModel
        }

        private void MainWindow_KeyDown(object? sender, KeyEventArgs e)
        {
            // Будут обработчики Esc и Delete
        }
    }
}