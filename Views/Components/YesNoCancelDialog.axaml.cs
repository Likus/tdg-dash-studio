using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace tdg_dash_studio.Views.Components
{
    public enum DialogResult
    {
        Yes,
        No,
        Cancel
    }

    public partial class YesNoCancelDialog : BaseDialog
    {
        public YesNoCancelDialog()
        {
            InitializeComponent();
        }

        public static async Task<DialogResult> ShowAsync(Window owner, string title, string message)
        {
            var dialog = new YesNoCancelDialog
            {
                Title = title,
                Message = message
            };
            
            return await dialog.ShowDialog<DialogResult>(owner);
        }

        public string Message
        {
            get => MessageTextBlock.Text ?? "";
            set => MessageTextBlock.Text = value;
        }

        private void YesButton_Click(object? sender, RoutedEventArgs e) => Close(DialogResult.Yes);
        private void NoButton_Click(object? sender, RoutedEventArgs e) => Close(DialogResult.No);
        private void CancelButton_Click(object? sender, RoutedEventArgs e) => Close(DialogResult.Cancel);
    }
}