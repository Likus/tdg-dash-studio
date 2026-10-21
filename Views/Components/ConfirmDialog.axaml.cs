// ============================================================================
// ConfirmDialog.axaml.cs
// ============================================================================
// Диалог подтверждения "Да/Нет".
// Возвращает bool: true = Да, false = Нет.
// 
// Автор: Likus
// 10.2026
// ============================================================================

using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace tdg_dash_studio.Views.Components
{
    /// <summary>
    /// Диалог подтверждения с кнопками "Да" и "Нет".
    /// </summary>
    public partial class ConfirmDialog : BaseDialog
    {
        public ConfirmDialog()
        {
            InitializeComponent();
        }

        /// <summary>
        /// Показывает диалог подтверждения.
        /// </summary>
        /// <param name="owner">Родительское окно.</param>
        /// <param name="title">Заголовок диалога.</param>
        /// <param name="message">Сообщение для пользователя.</param>
        /// <returns>True, если пользователь нажал "Да"; иначе False.</returns>
        public static async Task<bool> ShowAsync(Window owner, string title, string message)
        {
            var dialog = new ConfirmDialog
            {
                Title = title,
                Message = message
            };
            
            return await dialog.ShowDialog<bool>(owner);
        }

        /// <summary>
        /// Сообщение для отображения в диалоге.
        /// </summary>
        public string Message
        {
            get => MessageTextBlock.Text ?? "";
            set => MessageTextBlock.Text = value;
        }

        private void YesButton_Click(object? sender, RoutedEventArgs e)
        {
            Close(true);
        }

        private void NoButton_Click(object? sender, RoutedEventArgs e)
        {
            Close(false);
        }
    }
}