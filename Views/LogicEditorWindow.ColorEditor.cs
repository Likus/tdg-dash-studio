// ============================================================================
// LogicEditorWindow.ColorEditor.cs
// ============================================================================
// ???????? ????? ??? ????? ??? ?????? (????????, COLOR ? LED).
//
// ?????: Likus
// 28.11.2026
// ============================================================================

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using tdg_dash_studio.Models.Logic;
using tdg_dash_studio.Services;

namespace tdg_dash_studio.Views
{
    public partial class LogicEditorWindow : Window
    {
            /// <summary>
            /// Редактор цвета: HEX-поле и предпросмотр.
            /// </summary>
            private Control CreateColorEditor(LogicNode? node, LogicField field)
            {
                var textBox = new TextBox
                {
                    Text = field.Value,
                    Width = 220,
                    Background = UiTheme.Brush("UiSurfaceBackground", "#1E1E1E"),
                    Foreground = UiTheme.Brush("UiTextPrimary", "#FFFFFF"),
                    BorderBrush = UiTheme.Brush("UiBorder", "#3F3F46")
                };

                var preview = new Border
                {
                    Width = 24,
                    Height = 24,
                    Margin = new Thickness(6, 0, 0, 0),
                    CornerRadius = new CornerRadius(4),
                    BorderBrush = UiTheme.Brush("UiBorder", "#3F3F46"),
                    BorderThickness = new Thickness(1),
                    Background = CreateFieldColorBrush(field.Value)
                };

                void Commit()
                {
                    string value = textBox.Text ?? "";

                    if (!ExtraNodeCatalog.TryNormalizeHex(value, 6, out string color))
                    {
                        _vm.ShowWarning("Цвет: HEX от 000000 до FFFFFF.");
                        textBox.Text = field.Value;
                        return;
                    }

                    textBox.Text = color;
                    preview.Background = CreateFieldColorBrush(color);
                    CommitField(node, field, color);
                }

                textBox.LostFocus += (_, _) => Commit();
                textBox.KeyDown += (_, e) =>
                {
                    if (e.Key != Key.Enter)
                        return;

                    Commit();
                    e.Handled = true;
                };

                return new StackPanel
                {
                    Orientation = Avalonia.Layout.Orientation.Horizontal,
                    Children = { textBox, preview }
                };
            }

            private static IBrush CreateFieldColorBrush(string value)
            {
                string text = (value ?? "").Trim();

                if (text.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
                    text = "#" + text[2..];
                else if (!text.StartsWith('#'))
                    text = "#" + text;

                try
                {
                    return new SolidColorBrush(Color.Parse(text));
                }
                catch
                {
                    return Brushes.Transparent;
                }
            }

    }
}
