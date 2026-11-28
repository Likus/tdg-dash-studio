// ============================================================================
// ColorEditDialog.axaml.cs
// ============================================================================
// Единый модальный диалог цвета: добавление и редактирование.
// Содержит имя, HEX, предпросмотр и палитру готовых оттенков.
//
// Автор: Likus
// 28.11.2026
// ============================================================================

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using tdg_dash_studio.Services;

namespace tdg_dash_studio.Views.Components
{
    /// <summary>
    /// Результат редактирования цвета.
    /// </summary>
    public sealed record ColorEditResult(string Name, string Hex);

    public partial class ColorEditDialog : BaseDialog
    {
        private readonly IBrush IdleSwatchBorder;
        private readonly IBrush SelectedSwatchBorder;

        private readonly List<(Border Swatch, string Hex)> _swatches = new();

        public ColorEditDialog()
        {
            IdleSwatchBorder = UiTheme.Brush("UiBorder", "#3F3F46");
            SelectedSwatchBorder = UiTheme.Brush("UiTextPrimary", "#FFFFFF");

            InitializeComponent();

            BuildPalette();
            HexBox.TextChanged += (_, _) =>
            {
                UpdatePreview();
                UpdatePaletteSelection();
            };
        }

        /// <summary>
        /// Диалог добавления нового цвета.
        /// </summary>
        public static Task<ColorEditResult?> ShowAddAsync(
            Window owner,
            string name,
            string hex) =>
            ShowAsync(owner, isAdd: true, name, hex, "");

        /// <summary>
        /// Диалог редактирования существующего цвета.
        /// </summary>
        public static Task<ColorEditResult?> ShowEditAsync(
            Window owner,
            string name,
            string hex,
            string usage) =>
            ShowAsync(owner, isAdd: false, name, hex, usage);

        private static async Task<ColorEditResult?> ShowAsync(
            Window owner,
            bool isAdd,
            string name,
            string hex,
            string usage)
        {
            var dialog = new ColorEditDialog
            {
                Title = isAdd ? "Добавить цвет" : "Свойства цвета",
                ColorName = name,
                ColorHex = hex,
                Usage = usage
            };

            dialog.ApplyButton.Content = isAdd ? "Добавить" : "Применить";
            dialog.UsageText.IsVisible = !isAdd && usage.Length > 0;

            return await dialog.ShowDialog<ColorEditResult?>(owner);
        }

        public string ColorName
        {
            get => NameBox.Text ?? "";
            set => NameBox.Text = value;
        }

        public string ColorHex
        {
            get => HexBox.Text ?? "";
            set
            {
                HexBox.Text = value;
                UpdatePreview();
                UpdatePaletteSelection();
            }
        }

        public string Usage
        {
            get => UsageText.Text ?? "";
            set => UsageText.Text = value;
        }

        private void BuildPalette()
        {
            PalettePanel.Children.Clear();
            _swatches.Clear();

            foreach (string hex in CreatePaletteColors())
            {
                var swatch = new Border
                {
                    Width = 22,
                    Height = 22,
                    Margin = new Thickness(2),
                    CornerRadius = new CornerRadius(3),
                    Background = CreateBrush(hex),
                    BorderBrush = IdleSwatchBorder,
                    BorderThickness = new Thickness(1),
                    Cursor = new Cursor(StandardCursorType.Hand)
                };

                ToolTip.SetTip(swatch, hex);
                swatch.PointerPressed += (_, _) => ColorHex = hex;
                PalettePanel.Children.Add(swatch);
                _swatches.Add((swatch, hex));
            }

            UpdatePaletteSelection();
        }

        private static IEnumerable<string> CreatePaletteColors()
        {
            for (int step = 0; step < 8; step++)
            {
                int gray = (int)Math.Round(255.0 * step / 7.0);
                yield return $"#{gray:X2}{gray:X2}{gray:X2}";
            }

            for (int hue = 0; hue < 360; hue += 30)
            {
                yield return HsvToHex(hue, 1.0, 1.0);
                yield return HsvToHex(hue, 0.65, 1.0);
                yield return HsvToHex(hue, 1.0, 0.65);
                yield return HsvToHex(hue, 0.8, 0.45);
            }
        }

        private static string HsvToHex(double hue, double saturation, double value)
        {
            double c = value * saturation;
            double x = c * (1 - Math.Abs(hue / 60.0 % 2 - 1));
            double m = value - c;

            (double r, double g, double b) = hue switch
            {
                < 60 => (c, x, 0.0),
                < 120 => (x, c, 0.0),
                < 180 => (0.0, c, x),
                < 240 => (0.0, x, c),
                < 300 => (x, 0.0, c),
                _ => (c, 0.0, x)
            };

            int red = (int)Math.Round((r + m) * 255);
            int green = (int)Math.Round((g + m) * 255);
            int blue = (int)Math.Round((b + m) * 255);

            return $"#{red:X2}{green:X2}{blue:X2}";
        }

        private void UpdatePreview()
        {
            Preview.Background = ColorHexService.TryNormalize(
                HexBox.Text,
                out string hex)
                ? CreateBrush(hex)
                : Brushes.Transparent;
        }

        private void UpdatePaletteSelection()
        {
            string current = ColorHexService.TryNormalize(
                HexBox.Text,
                out string hex)
                ? hex
                : "";

            foreach (var item in _swatches)
            {
                item.Swatch.BorderBrush = string.Equals(
                    item.Hex,
                    current,
                    StringComparison.OrdinalIgnoreCase)
                    ? SelectedSwatchBorder
                    : IdleSwatchBorder;
            }
        }

        private static IBrush CreateBrush(string hex)
        {
            try
            {
                return new SolidColorBrush(Color.Parse(hex));
            }
            catch
            {
                return Brushes.Transparent;
            }
        }

        private void OnApplyClick(object? sender, RoutedEventArgs e)
        {
            string name = ColorName.Trim();

            if (name.Length == 0)
            {
                ShowError("Имя цвета не может быть пустым.");
                return;
            }

            if (!ColorHexService.TryNormalize(ColorHex, out string hex))
            {
                ShowError("Неверный формат HEX. Используйте #RRGGBB или #AARRGGBB.");
                return;
            }

            Close(new ColorEditResult(name, hex));
        }

        private void OnCancelClick(object? sender, RoutedEventArgs e) => Close(null);

        private void ShowError(string message)
        {
            ErrorText.Text = message;
            ErrorText.IsVisible = true;
        }
    }
}
