// ============================================================================
// LogicEditorWindow.NameEditor.cs
// ============================================================================
// ???????? ????? ???? ? ?????????? ??????.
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
            /// Поле с редактируемым именем ноды.
            /// </summary>
            private Control CreateNameEditor(LogicNode node)
            {
                var grid = new Grid
                {
                    ColumnDefinitions = new ColumnDefinitions("150,240,Auto"),
                    HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left
                };

                var label = new TextBlock
                {
                    Text = "Имя ноды",
                    Foreground = PanelMutedText,
                    FontSize = 11,
                    VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center
                };
                Grid.SetColumn(label, 0);
                grid.Children.Add(label);

                var textBox = new TextBox
                {
                    Text = LogicState.GetDisplayName(node),
                    PlaceholderText = "автоматическое имя",
                    Background = UiTheme.Brush("UiSurfaceBackground", "#1E1E1E"),
                    Foreground = UiTheme.Brush("UiTextPrimary", "#FFFFFF"),
                    BorderBrush = UiTheme.Brush("UiBorder", "#3F3F46")
                };
                Grid.SetColumn(textBox, 1);
                grid.Children.Add(textBox);

                void Commit()
                {
                    string value = textBox.Text ?? "";

                    if (string.Equals(
                            value.Trim(),
                            (node.DisplayName ?? "").Trim(),
                            StringComparison.Ordinal))
                    {
                        return;
                    }

                    _vm.Logic.SetDisplayName(node, value);
                    ShowInspectorStatus("Имя сохранено");
                }

                textBox.LostFocus += (_, _) => Commit();
                textBox.KeyDown += (_, e) =>
                {
                    if (e.Key != Key.Enter)
                        return;

                    Commit();
                    e.Handled = true;
                };

                var autoButton = new Button
                {
                    Content = "Авто",
                    Padding = new Thickness(8, 2, 8, 2),
                    Margin = new Thickness(6, 0, 0, 0)
                };
                autoButton.Click += (_, _) =>
                {
                    _vm.Logic.SetDisplayName(node, "");
                    ShowInspectorStatus("Автоматическое имя");
                };
                Grid.SetColumn(autoButton, 2);
                grid.Children.Add(autoButton);

                var hint = new TextBlock
                {
                    Text = $"Пустое поле — авто: " +
                           $"{LogicState.GetDefaultDisplayName(node)}",
                    Foreground = PanelMutedText,
                    FontSize = 10,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(150, 2, 0, 0)
                };

                return new StackPanel
                {
                    Spacing = 2,
                    Children = { grid, hint }
                };
            }

    }
}
