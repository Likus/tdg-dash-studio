// ============================================================================
// TextInputDialog.axaml.cs
// ============================================================================
// Диалог ввода текстового значения (используется для добавления цвета по HEX).
// 
// Автор: Likus
// 10.2026
// ============================================================================

using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace tdg_dash_studio.Views.Components
{
    public partial class TextInputDialog : BaseDialog
    {
        public TextInputDialog() => InitializeComponent();

        public static async Task<string?> ShowAsync(Window owner, string title, string message, string defaultValue = "")
        {
            var dialog = new TextInputDialog { Title = title, Message = message, InputText = defaultValue };
            return await dialog.ShowDialog<string?>(owner);
        }

        public string Message
        {
            get => MessageTextBlock.Text ?? "";
            set => MessageTextBlock.Text = value;
        }

        public string InputText
        {
            get => InputTextBox.Text ?? "";
            set => InputTextBox.Text = value;
        }

        private void OkButton_Click(object? sender, RoutedEventArgs e) => Close(InputText);
        private void CancelButton_Click(object? sender, RoutedEventArgs e) => Close(null);
    }
}