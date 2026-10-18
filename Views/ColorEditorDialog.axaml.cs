using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Media;
using System;
using System.Text.RegularExpressions;

namespace tdg_dash_studio.Views
{
    public partial class ColorEditorDialog : Window
    {
        public string? ResultName { get; private set; }
        public string? ResultHex { get; private set; }
        public bool IsConfirmed { get; private set; }

        public ColorEditorDialog()
        {
            InitializeComponent();
            
            // При изменении HEX обновляем превью
            HexTextBox.TextChanged += (_, _) => UpdatePreview();
        }

        public void Initialize(string name, string hex)
        {
            NameTextBox.Text = name;
            HexTextBox.Text = hex;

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
            catch { }

            UpdatePreview();
        }

        private void UpdatePreview()
        {
            var hex = HexTextBox.Text?.Trim() ?? "";
            var border = this.FindControl<Border>("PreviewBorder");
            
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
            
            // Поддерживаем форматы: AARRGGBB, RRGGBB, ARGB, RGB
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
            var name = NameTextBox.Text?.Trim();
            var hex = HexTextBox.Text?.Trim();
            
            if (string.IsNullOrWhiteSpace(name))
            {
                ShowError("Имя не может быть пустым");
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
                ShowError("Неверный формат HEX. Используйте #AARRGGBB или #RRGGBB");
            }
        }

        private void Cancel_Click(object? sender, RoutedEventArgs e)
        {
            IsConfirmed = false;
            Close();
        }

        private void ShowError(string message)
        {
            // Простое сообщение об ошибке — можно заменить на красивый popup
            var errorWindow = new Window
            {
                Title = "Ошибка",
                Width = 300,
                Height = 120,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Content = new StackPanel
                {
                    Margin = new Avalonia.Thickness(20),
                    Spacing = 15,
                    Children =
                    {
                        new TextBlock { Text = message, TextWrapping = Avalonia.Media.TextWrapping.Wrap },
                        new Button 
                        { 
                            Content = "OK", 
                            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right,
                            Width = 80
                        }
                    }
                }
            };
            
            var okButton = (Button)((StackPanel)errorWindow.Content!).Children[1];
            okButton.Click += (_, _) => errorWindow.Close();
            
            errorWindow.ShowDialog(this);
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
            
            // Обновляем HEX и превью
            HexTextBox.Text = $"#{a:X2}{r:X2}{g:X2}{b:X2}";
        }
    }
}