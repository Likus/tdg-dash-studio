// ============================================================================
// ColorEditorDialog.cs
// ============================================================================
// Диалоговое окно для редактирования или создания цвета.
// Поддерживает ввод HEX, синхронизацию с RGB(A) слайдерами и живое превью.
// 
// Автор: Likus
// 20.10.2026
// ============================================================================

using System;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Media;

namespace tdg_dash_studio.Views
{
    public partial class ColorEditorDialog : Window
    {
        /// <summary>
        /// Имя цвета, введенное пользователем (если IsConfirmed == true).
        /// </summary>
        public string? ResultName { get; private set; }

        /// <summary>
        /// Нормализованный HEX-код цвета в формате #AARRGGBB (если IsConfirmed == true).
        /// </summary>
        public string? ResultHex { get; private set; }

        /// <summary>
        /// Флаг, указывающий, что пользователь нажал "OK", а не "Отмена".
        /// </summary>
        public bool IsConfirmed { get; private set; }

        public ColorEditorDialog()
        {
            InitializeComponent();
            
            // При изменении HEX обновляем превью и очищаем ошибки
            HexTextBox.TextChanged += (_, _) => 
            {
                ClearError();
                UpdatePreview();
            };
            
            // Очистка ошибки при изменении имени
            NameTextBox.TextChanged += (_, _) => ClearError();
        }

        /// <summary>
        /// Инициализирует диалог начальными значениями.
        /// </summary>
        public void Initialize(string name, string hex)
        {
            NameTextBox.Text = name;
            HexTextBox.Text = hex;
            ClearError();

            try
            {
                var color = ParseColor(hex);
                RedSlider.Value = color.R;
                GreenSlider.Value = color.G;
                BlueSlider.Value = color.B;
                AlphaSlider.Value = color.A;
                
                RedValue.Text = color.R.ToString();
                GreenValue.Text = color.G.ToString();
                BlueValue.Text = color.B.ToString();
                AlphaValue.Text = color.A.ToString();
            }
            catch 
            {
                // Игнорируем ошибки парсинга при инициализации, превью будет прозрачным
            }

            UpdatePreview();
        }

        private void UpdatePreview()
        {
            var hex = HexTextBox.Text?.Trim() ?? "";
            var border = this.FindControl<Border>("PreviewBorder");
            
            if (border == null) return;

            try
            {
                var color = ParseColor(hex);
                border.Background = new SolidColorBrush(color);
            }
            catch
            {
                border.Background = new SolidColorBrush(Colors.Transparent);
            }
        }

        private static Color ParseColor(string hex)
        {
            hex = hex.Trim().TrimStart('#');
            
            return hex.Length switch
            {
                8 => Color.Parse("#" + hex),                              // AARRGGBB
                6 => Color.Parse("#FF" + hex),                            // RRGGBB → добавляем FF
                4 => Color.Parse("#" + hex[0] + hex[0] + hex[1] + hex[1] + hex[2] + hex[2] + hex[3] + hex[3]), // ARGB → AARRGGBB
                3 => Color.Parse("#FF" + hex[0] + hex[0] + hex[1] + hex[1] + hex[2] + hex[2]), // RGB → FFRRGGBB
                _ => throw new FormatException("Неверный формат HEX")
            };
        }

        private void Ok_Click(object? sender, RoutedEventArgs e)
        {
            ClearError();
            
            var name = NameTextBox.Text?.Trim();
            var hex = HexTextBox.Text?.Trim();
            
            if (string.IsNullOrWhiteSpace(name))
            {
                ShowError("Имя цвета не может быть пустым");
                return;
            }
            
            if (string.IsNullOrWhiteSpace(hex))
            {
                ShowError("HEX-код не может быть пустым");
                return;
            }
            
            try
            {
                // Валидируем и нормализуем HEX к формату #AARRGGBB
                var color = ParseColor(hex);
                ResultHex = $"#{color.A:X2}{color.R:X2}{color.G:X2}{color.B:X2}";
                ResultName = name;
                IsConfirmed = true;
                Close();
            }
            catch
            {
                ShowError("Неверный формат HEX. Используйте #AARRGGBB, #RRGGBB, #ARGB или #RGB");
            }
        }

        private void Cancel_Click(object? sender, RoutedEventArgs e)
        {
            IsConfirmed = false;
            Close();
        }

        private void ShowError(string message)
        {
            // Чистый способ показать ошибку: используем TextBlock в XAML
            var errorTextBlock = this.FindControl<TextBlock>("ErrorTextBlock");
            if (errorTextBlock != null)
            {
                errorTextBlock.Text = message;
                errorTextBlock.IsVisible = true;
            }
        }

        private void ClearError()
        {
            var errorTextBlock = this.FindControl<TextBlock>("ErrorTextBlock");
            if (errorTextBlock != null)
            {
                errorTextBlock.IsVisible = false;
            }
        }

        private void Slider_ValueChanged(object? sender, RangeBaseValueChangedEventArgs e)
        {
            var r = (byte)RedSlider.Value;
            var g = (byte)GreenSlider.Value;
            var b = (byte)BlueSlider.Value;
            var a = (byte)AlphaSlider.Value;
            
            RedValue.Text = r.ToString();
            GreenValue.Text = g.ToString();
            BlueValue.Text = b.ToString();
            AlphaValue.Text = a.ToString();
            
            // Обновляем HEX (это автоматически вызовет TextChanged и обновит превью)
            HexTextBox.Text = $"#{a:X2}{r:X2}{g:X2}{b:X2}";
        }
    }
}