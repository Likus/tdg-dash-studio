// ============================================================================
// ReportDialog.axaml.cs
// ============================================================================
// Диалог отчёта: показывает результат экспорта и список замечаний.
// 
// Автор: Likus
// 05.11.2026
// ============================================================================

using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace tdg_dash_studio.Views.Components
{
    /// <summary>
    /// Диалог с многострочным отчётом.
    /// </summary>
    public partial class ReportDialog : BaseDialog
    {
        public ReportDialog()
        {
            InitializeComponent();
        }

        /// <summary>
        /// Показывает отчёт и ждёт закрытия.
        /// </summary>
        public static async Task ShowAsync(
            Window owner,
            string title,
            string header,
            string message)
        {
            var dialog = new ReportDialog
            {
                Title = title,
                Header = header,
                Message = message
            };

            await dialog.ShowDialog(owner);
        }

        /// <summary>
        /// Заголовок внутри отчёта.
        /// </summary>
        public string Header
        {
            get => HeaderTextBlock.Text ?? "";
            set => HeaderTextBlock.Text = value;
        }

        /// <summary>
        /// Текст отчёта.
        /// </summary>
        public string Message
        {
            get => MessageTextBlock.Text ?? "";
            set => MessageTextBlock.Text = value;
        }

        private void OnOkClick(object? sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
