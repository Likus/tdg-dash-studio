// ============================================================================
// LogicEditorWindow.axaml.Part4.cs
// ============================================================================
// Часть partial-класса LogicEditorWindow.
//
// Автор: Likus
// 28.11.2026
// ============================================================================

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using tdg_dash_studio.Models;
using tdg_dash_studio.Models.Logic;
using tdg_dash_studio.Services.Export;
using tdg_dash_studio.ViewModels;
using tdg_dash_studio.Services;

namespace tdg_dash_studio.Views
{
    public partial class LogicEditorWindow : Window
    {
        private void AddTimerSummary(LogicNode node)
        {
            int number = LogicState.GetTimerNumber(node);
            int count = _vm.Logic.CountTimerInstances(number);

            AddInfoText($"{TimerCatalog.FormatNodeName(number)}.");

            string? enable = _vm.Logic.GetInputExpression(
                node,
                LogicState.EnablePortId);

            AddInfoText(enable is null
                ? "ENABLE: не подключён"
                : $"ENABLE: {enable}");
            AddInfoText(
                $"HI: {TimerCatalog.GetValue(node, TimerCatalog.HighKey, TimerCatalog.DefaultHigh)}, " +
                $"LO: {TimerCatalog.GetValue(node, TimerCatalog.LowKey, TimerCatalog.DefaultLow)}.");

            if (count > 1)
            {
                AddInfoText(
                    $"Номер используется {count} нодами: экспортируется первая.");
            }

            var connection = _vm.Logic.Connections.FirstOrDefault(item =>
                item.SourceNodeId == node.Id);

            if (connection is null)
            {
                AddInfoText(
                    "Свободная нода. Подключите выход к логическому входу.");
                return;
            }

            var target = _vm.Logic.FindNode(connection.TargetNodeId);
            if (target is not null)
                AddInfoText($"Выход подключён к: {target.Title}");
        }

        private void AddCounterSummary(LogicNode node)
        {
            int number = LogicState.GetCounterNumber(node);
            int count = _vm.Logic.CountCounterInstances(number);

            AddInfoText($"{CounterCatalog.FormatNodeName(number)}.");

            string? up = _vm.Logic.GetInputExpression(node, LogicState.UpPortId);
            string? down = _vm.Logic.GetInputExpression(node, LogicState.DownPortId);
            string? reset = _vm.Logic.GetInputExpression(node, LogicState.ResetPortId);

            AddInfoText(up is null ? "UP: не подключён" : $"UP: {up}");
            AddInfoText(down is null ? "DOWN: не подключён" : $"DOWN: {down}");
            AddInfoText(reset is null ? "RESET: не подключён" : $"RESET: {reset}");

            int min = CounterCatalog.GetInt(
                node,
                CounterCatalog.MinKey,
                CounterCatalog.DefaultMin);
            int max = CounterCatalog.GetInt(
                node,
                CounterCatalog.MaxKey,
                CounterCatalog.DefaultMax);

            AddInfoText(
                $"DEF: {CounterCatalog.GetInt(node, CounterCatalog.DefaultKey, CounterCatalog.DefaultValue)}, " +
                $"MIN: {min}, MAX: {max}.");
            AddInfoText($"Тип: {CounterCatalog.DescribeType(node)}.");
            AddInfoText($"Запоминать: {(CounterCatalog.GetRemember(node) ? "да" : "нет")}.");

            if (min > max)
                AddInfoText("Ошибка: MIN больше MAX.");
            else if (up is null)
                AddInfoText("Не готово: подключите UP.");
            else
                AddInfoText("Готово к сборке.");

            if (count > 1)
            {
                AddInfoText(
                    $"Номер используется {count} нодами: экспортируется первая.");
            }

            var connection = _vm.Logic.Connections.FirstOrDefault(item =>
                item.SourceNodeId == node.Id);

            if (connection is null)
            {
                AddInfoText(
                    "Свободная нода. Подключите выход к числовому входу.");
                return;
            }

            var target = _vm.Logic.FindNode(connection.TargetNodeId);
            if (target is not null)
                AddInfoText($"Выход подключён к: {target.Title}");
        }

        private void AddCanStreamSummary(LogicNode node)
        {
            int number = ExtraNodeCatalog.GetNumber(node);
            AddInfoText($"{ExtraNodeCatalog.FormatNodeName(LogicNodeKind.CanStream, number)}.");

            int connected = node.Inputs.Count(port =>
                _vm.Logic.GetInputExpression(node, port.Id) is not null);

            AddInfoText($"Подключено битов: {connected} из {node.Inputs.Count}.");

            foreach (var port in node.Inputs)
            {
                string? expression = _vm.Logic.GetInputExpression(node, port.Id);
                if (expression is not null)
                    AddInfoText($"{port.Name}: {expression}");
            }

            var connection = _vm.Logic.Connections.FirstOrDefault(item =>
                item.SourceNodeId == node.Id);

            if (connection is null)
            {
                AddInfoText("Свободная нода. Подключите к INPUT ноды CAN1_OUT/CAN2_OUT.");
                return;
            }

            var target = _vm.Logic.FindNode(connection.TargetNodeId);
            if (target is not null)
                AddInfoText($"Выход подключён к: {target.Title}");
        }

        private void AddCanOutSummary(LogicNode node)
        {
            int number = ExtraNodeCatalog.GetNumber(node);
            AddInfoText($"{ExtraNodeCatalog.FormatNodeName(node.Kind, number)}.");

            string? enable = _vm.Logic.GetInputExpression(
                node,
                LogicState.EnablePortId);
            string? input = _vm.Logic.GetInputExpression(
                node,
                LogicState.InputPortId);

            AddInfoText(enable is null ? "ENABLE: HI (по умолчанию)" : $"ENABLE: {enable}");
            AddInfoText(input is null ? "INPUT: не подключён" : $"INPUT: {input}");

            AddInfoText(
                $"STD_ID: {ExtraNodeCatalog.GetValue(node, ExtraNodeCatalog.StdIdKey, "0x000")}, " +
                $"DLC: {ExtraNodeCatalog.GetValue(node, ExtraNodeCatalog.DlcKey, "8")}, " +
                $"PERIOD: {ExtraNodeCatalog.GetValue(node, ExtraNodeCatalog.PeriodKey, "100")} мс.");

            AddInfoText(input is null
                ? "Не готово: подключите INPUT."
                : "Готово к сборке.");
        }

        private void AddPeakSummary(LogicNode node)
        {
            AddInfoText($"{ExtraNodeCatalog.FormatNodeName(LogicNodeKind.Peak, ExtraNodeCatalog.GetNumber(node))}.");

            string? input = _vm.Logic.GetInputExpression(node, LogicState.InputPortId);
            string? reset = _vm.Logic.GetInputExpression(node, LogicState.ResetPortId);

            AddInfoText(input is null ? "INPUT: не подключён" : $"INPUT: {input}");
            AddInfoText(reset is null ? "RESET: LO" : $"RESET: {reset}");
            AddInfoText(
                $"TYPE: {ExtraNodeCatalog.GetValue(node, ExtraNodeCatalog.PeakTypeKey, "MAX")}, " +
                $"RESET_VALUE: {ExtraNodeCatalog.GetValue(node, ExtraNodeCatalog.ResetValueKey, "0")}.");

            AddInfoText(input is null
                ? "Не готово: подключите INPUT."
                : "Готово к сборке.");
        }

        private void AddMathSummary(LogicNode node)
        {
            AddInfoText($"{ExtraNodeCatalog.FormatNodeName(LogicNodeKind.Math, ExtraNodeCatalog.GetNumber(node))}.");
            AddInfoText(
                $"Выражение: {ExtraNodeCatalog.GetValue(node, ExtraNodeCatalog.ExpressionKey, "")}.");

            var connection = _vm.Logic.Connections.FirstOrDefault(item =>
                item.SourceNodeId == node.Id);

            if (connection is null)
            {
                AddInfoText("Свободная нода. Подключите выход к числовому входу.");
                return;
            }

            var target = _vm.Logic.FindNode(connection.TargetNodeId);
            if (target is not null)
                AddInfoText($"Выход подключён к: {target.Title}");
        }

        private void AddMemorySummary(LogicNode node)
        {
            AddInfoText($"{ExtraNodeCatalog.FormatNodeName(LogicNodeKind.Memory, ExtraNodeCatalog.GetNumber(node))}.");

            string? write = _vm.Logic.GetInputExpression(
                node,
                ExtraNodeCatalog.WritePortId);
            string? input = _vm.Logic.GetInputExpression(
                node,
                LogicState.InputPortId);

            AddInfoText(write is null ? "WRITE: не подключён" : $"WRITE: {write}");
            AddInfoText(input is null ? "INPUT: не подключён" : $"INPUT: {input}");
            AddInfoText(
                $"DELAY: {ExtraNodeCatalog.GetValue(node, ExtraNodeCatalog.DelayKey, "100")} мс.");

            AddInfoText(write is null || input is null
                ? "Не готово: подключите WRITE и INPUT."
                : "Готово к сборке.");
        }

        private void AddLedSummary(LogicNode node)
        {
            AddInfoText($"{ExtraNodeCatalog.FormatNodeName(LogicNodeKind.Led, ExtraNodeCatalog.GetNumber(node))}.");

            string? enable = _vm.Logic.GetInputExpression(
                node,
                LogicState.EnablePortId);

            AddInfoText(enable is null ? "ENABLE: HI" : $"ENABLE: {enable}");
            AddInfoText(
                $"COLOR: {ExtraNodeCatalog.GetValue(node, ExtraNodeCatalog.ColorKey, "0x00FF00")}.");
        }

        private void AddTvSetupSummary(LogicNode node)
        {
            AddInfoText("TV_SETUP.");

            string? enable = _vm.Logic.GetInputExpression(
                node,
                LogicState.EnablePortId);

            AddInfoText(enable is null ? "ENABLE: HI" : $"ENABLE: {enable}");
            AddInfoText(
                $"TYPE: {ExtraNodeCatalog.GetValue(node, ExtraNodeCatalog.TvTypeKey, "NTSC")}, " +
                $"FLIP: {ExtraNodeCatalog.GetValue(node, ExtraNodeCatalog.FlipKey, "VH")}.");
        }

        private void AddLoggerSetupSummary(LogicNode node)
        {
            string? enable = _vm.Logic.GetInputExpression(
                node,
                LogicState.EnablePortId);

            AddInfoText("LOGGER_SETUP.");
            AddInfoText(enable is null
                ? "ENABLE: не подключён"
                : $"ENABLE: {enable}");

            int count = _vm.Logic.Nodes.Count(item =>
                item.Kind == LogicNodeKind.LoggerSetup);

            if (count > 1)
                AddInfoText(
                    $"В графе {count} нод LOGGER_SETUP: экспортируется первая.");
        }

        private void AddLoggerItemSummary(LogicNode node)
        {
            string? input = _vm.Logic.GetInputExpression(
                node,
                LogicState.InputPortId);
            string name = GetLoggerFieldValue(
                node,
                LoggerCatalog.NameKey,
                LoggerCatalog.DefaultName);
            string unit = GetLoggerFieldValue(
                node,
                LoggerCatalog.UnitKey,
                LoggerCatalog.DefaultUnit);
            string rate = GetLoggerFieldValue(
                node,
                LoggerCatalog.RateKey,
                LoggerCatalog.DefaultRate.ToString());
            string dataType = GetLoggerFieldValue(
                node,
                LoggerCatalog.DataTypeKey,
                LoggerCatalog.DefaultDataType);
            string decimals = GetLoggerFieldValue(
                node,
                LoggerCatalog.DecimalKey,
                LoggerCatalog.DefaultDecimal.ToString());
            string min = GetLoggerFieldValue(
                node,
                LoggerCatalog.MinKey,
                LoggerCatalog.DefaultMin.ToString());
            string max = GetLoggerFieldValue(
                node,
                LoggerCatalog.MaxKey,
                LoggerCatalog.DefaultMax.ToString());

            AddInfoText($"LOGGER_ITEM: {name}" +
                             (unit.Length == 0 ? "" : $" [{unit}]"));
            AddInfoText(input is null
                ? "INPUT: не подключён"
                : $"INPUT: {input}");
            AddInfoText(
                $"RATE: {rate} Гц · DATA_TYPE: {dataType} · DECIMAL: {decimals}");
            AddInfoText($"MIN: {min} · MAX: {max}");
            AddInfoText(input is null
                ? "Не готов к сборке."
                : "Готово к сборке.");
        }

        private static string GetLoggerFieldValue(
            LogicNode node,
            string key,
            string fallback)
        {
            string value = node.Fields
                .FirstOrDefault(field => field.Key == key)
                ?.Value ?? "";

            return value.Length == 0 ? fallback : value;
        }

        private void AddInfoText(string text)
        {
            InspectorInfoPanel.Children.Add(new TextBlock
            {
                Text = text,
                Foreground = PanelMutedText,
                FontSize = 11,
                TextWrapping = TextWrapping.Wrap
            });
        }

        /// <summary>
        /// Строка информации со ссылкой на ноду: клик выбирает ноду
        /// и центрирует вид на ней.
        /// </summary>
        private void AddInfoLink(string text, LogicNode? target)
        {
            var block = new TextBlock
            {
                Text = text,
                Foreground = UiTheme.Brush("UiAccent", "#7FB6FF"),
                FontSize = 11,
                TextWrapping = TextWrapping.Wrap,
                Cursor = new Cursor(StandardCursorType.Hand)
            };

            if (target is not null)
            {
                block.PointerPressed += (_, e) =>
                {
                    SelectSingleNode(target);
                    Rebuild();
                    CenterOnNode(target);
                    e.Handled = true;
                };
            }

            InspectorInfoPanel.Children.Add(block);
        }

        private string DescribeNodeKind(LogicNode node) => node.Kind switch
        {
            LogicNodeKind.ConstantTrue => "Входная нода · true",
            LogicNodeKind.ConstantFalse => "Входная нода · false",
            LogicNodeKind.IgnitionSt => "Входная нода · зажигание",
            LogicNodeKind.AlarmSignal => "Входная нода · сигнал аварии",
            LogicNodeKind.Laptime => "Входная нода · время круга",
            LogicNodeKind.Adc => "Входная нода · АЦП",
            LogicNodeKind.Di => "Входная нода · цифровой вход",
            LogicNodeKind.Data => "Входная нода · дата из системы",
            LogicNodeKind.TimeHHMM => "Входная нода · время ЧЧ:ММ",
            LogicNodeKind.TimeHHMMSS => "Входная нода · время ЧЧ:ММ:СС",
            LogicNodeKind.Gps => "Входная нода · GPS",
            LogicNodeKind.Dash => "Системная переменная дисплея",
            LogicNodeKind.Can1Channel => "Промежуточная нода · приём CAN 1",
            LogicNodeKind.Can2Channel => "Промежуточная нода · приём CAN 2",
            LogicNodeKind.Axis => "Промежуточная нода · таблица AXIS",
            LogicNodeKind.Convert => "Промежуточная нода · преобразование по осям",
            LogicNodeKind.Compare => "Логическая нода · сравнение",
            LogicNodeKind.And => "Логическая нода · И",
            LogicNodeKind.Or => "Логическая нода · ИЛИ",
            LogicNodeKind.Not => "Логическая нода · НЕ",
            LogicNodeKind.CheckBit => "Логическая нода · проверка бита",
            LogicNodeKind.Timer => "Промежуточная нода · таймер",
            LogicNodeKind.Counter => "Промежуточная нода · счётчик",
            LogicNodeKind.CanStream => "Промежуточная нода · сборка битов CAN",
            LogicNodeKind.Can1Out => "Служебная нода · отправка CAN 1",
            LogicNodeKind.Can2Out => "Служебная нода · отправка CAN 2",
            LogicNodeKind.Peak => "Промежуточная нода · пик сигнала",
            LogicNodeKind.Math => "Промежуточная нода · выражение",
            LogicNodeKind.Memory => "Промежуточная нода · память значения",
            LogicNodeKind.Led => "Служебная нода · светодиод",
            LogicNodeKind.TvSetup => "Служебная нода · видео",
            LogicNodeKind.LoggerSetup => "Служебная нода · включение логгера",
            LogicNodeKind.LoggerItem => "Служебная нода · параметр логгера",
            LogicNodeKind.Wifi => "Служебная нода · настройка Wi-Fi",
            LogicNodeKind.ElementSink => "Выходная нода элемента",
            _ => node.Kind.ToString()
        };

        private Control CreateFieldEditor(LogicNode? node, LogicField field)
        {
            var grid = new Grid
            {
                ColumnDefinitions = new ColumnDefinitions("150,300"),
                HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left
            };

            var label = new TextBlock
            {
                Text = field.Label,
                Foreground = PanelMutedText,
                FontSize = 11,
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center
            };
            Grid.SetColumn(label, 0);
            grid.Children.Add(label);

            Control editor = field.FieldType switch
            {
                LogicFieldType.Boolean => CreateBooleanEditor(node, field),
                LogicFieldType.Enum => CreateEnumEditor(node, field),
                LogicFieldType.Number => CreateTextEditor(node, field, true),
                LogicFieldType.Table => CreateTableEditor(node, field),
                LogicFieldType.Color => CreateColorEditor(node, field),
                _ => CreateTextEditor(node, field, false)
            };

            Grid.SetColumn(editor, 1);
            grid.Children.Add(editor);
            return grid;
        }

        private Control CreateBooleanEditor(LogicNode? node, LogicField field)
        {
            var checkBox = new CheckBox
            {
                IsChecked = field.BoolValue,
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center
            };

            checkBox.Click += (_, _) =>
                CommitField(node, field, checkBox.IsChecked == true ? "1" : "0");

            return checkBox;
        }

        private Control CreateEnumEditor(LogicNode? node, LogicField field)
        {
            var options = field.Options.ToList();
            int selectedIndex = options.IndexOf(field.Value);
            if (selectedIndex < 0)
                selectedIndex = 0;

            var comboBox = new ComboBox
            {
                ItemsSource = options,
                SelectedIndex = selectedIndex,
                HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch
            };

            comboBox.SelectionChanged += (_, _) =>
            {
                if (comboBox.SelectedItem is string value)
                    CommitField(node, field, value);
            };

            return comboBox;
        }

        private Control CreateTextEditor(
            LogicNode? node,
            LogicField field,
            bool isNumber)
        {
            var textBox = new TextBox
            {
                Text = field.Value,
                Background = UiTheme.Brush("UiSurfaceBackground", "#1E1E1E"),
                Foreground = UiTheme.Brush("UiTextPrimary", "#FFFFFF"),
                BorderBrush = UiTheme.Brush("UiBorder", "#3F3F46"),
                TextAlignment = isNumber
                    ? Avalonia.Media.TextAlignment.Right
                    : Avalonia.Media.TextAlignment.Left
            };

            void Commit()
            {
                string value = textBox.Text ?? "";

                if (isNumber &&
                    !double.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out _))
                {
                    textBox.Text = field.Value;
                    return;
                }

                CommitField(node, field, value);
            }

            textBox.LostFocus += (_, _) => Commit();
            textBox.KeyDown += (_, e) =>
            {
                if (e.Key != Key.Enter)
                    return;

                Commit();
                e.Handled = true;
            };

            return textBox;
        }

        /// <summary>
        /// Редактор таблицы AXIS: значения по одному в строке.
        /// </summary>
        private Control CreateTableEditor(LogicNode? node, LogicField field)
        {
            var textBox = new TextBox
            {
                Text = AxisCatalog.FormatForEditor(field.Value),
                AcceptsReturn = true,
                TextWrapping = TextWrapping.NoWrap,
                MinHeight = 110,
                MaxHeight = 240,
                Background = UiTheme.Brush("UiSurfaceBackground", "#1E1E1E"),
                Foreground = UiTheme.Brush("UiTextPrimary", "#FFFFFF"),
                BorderBrush = UiTheme.Brush("UiBorder", "#3F3F46")
            };

            ScrollViewer.SetVerticalScrollBarVisibility(
                textBox,
                ScrollBarVisibility.Auto);
            ScrollViewer.SetHorizontalScrollBarVisibility(
                textBox,
                ScrollBarVisibility.Auto);

            textBox.LostFocus += (_, _) =>
                CommitAxisTable(node, field, textBox.Text ?? "");

            textBox.KeyDown += (_, e) =>
            {
                if (e.Key != Key.Enter ||
                    !e.KeyModifiers.HasFlag(KeyModifiers.Control))
                {
                    return;
                }

                CommitAxisTable(node, field, textBox.Text ?? "");
                e.Handled = true;
            };

            return new StackPanel
            {
                Children =
                {
                    textBox,
                    new TextBlock
                    {
                        Text = "2–32 значения, по одному в строке.",
                        Foreground = PanelMutedText,
                        FontSize = 10,
                        Margin = new Thickness(0, 3, 0, 0)
                    }
                }
            };
        }

        private void CommitAxisTable(
            LogicNode? node,
            LogicField field,
            string text)
        {
            if (node is not { Kind: LogicNodeKind.Axis } axis)
                return;

            if (!_vm.Logic.TrySetAxisField(axis, field, text, out string error))
            {
                _vm.ShowWarning(error);
                RefreshInspector(node);
                return;
            }

            ShowInspectorStatus("Таблица применена");
        }

        private void CommitField(
            LogicNode? node,
            LogicField field,
            string value)
        {
            if (node is { } gate &&
                GateCatalog.IsGateKind(gate.Kind))
            {
                if (field.Value == value &&
                    field.Key != GateCatalog.NumberKey)
                {
                    return;
                }

                if (!_vm.Logic.TrySetGateField(
                        gate,
                        field,
                        value,
                        out string gateError))
                {
                    _vm.ShowWarning(gateError);
                    RefreshInspector(node);
                    return;
                }

                ShowInspectorStatus("Применено");
                return;
            }

            if (node is { Kind: LogicNodeKind.Timer } timer)
            {
                if (field.Value == value &&
                    field.Key != TimerCatalog.NumberKey)
                {
                    return;
                }

                if (!_vm.Logic.TrySetTimerField(
                        timer,
                        field,
                        value,
                        out string timerError))
                {
                    _vm.ShowWarning(timerError);
                    RefreshInspector(node);
                    return;
                }

                ShowInspectorStatus("Применено");
                return;
            }

            if (node is { Kind: LogicNodeKind.Counter } counter)
            {
                if (field.Value == value &&
                    field.Key != CounterCatalog.NumberKey)
                {
                    return;
                }

                if (!_vm.Logic.TrySetCounterField(
                        counter,
                        field,
                        value,
                        out string counterError))
                {
                    _vm.ShowWarning(counterError);
                    RefreshInspector(node);
                    return;
                }

                ShowInspectorStatus("Применено");
                return;
            }

            if (node is { Kind: LogicNodeKind.Convert } convert)
            {
                if (field.Value == value)
                    return;

                if (!_vm.Logic.TrySetConvertField(
                        convert,
                        field,
                        value,
                        out string convertError))
                {
                    _vm.ShowWarning(convertError);
                    RefreshInspector(node);
                    return;
                }

                ShowInspectorStatus("Применено");
                return;
            }

            if (node is { Kind: LogicNodeKind.Axis } axis)
            {
                if (field.Value == value &&
                    field.Key != AxisCatalog.NumberKey)
                {
                    return;
                }

                if (!_vm.Logic.TrySetAxisField(axis, field, value, out string error))
                {
                    _vm.ShowWarning(error);
                    RefreshInspector(node);
                    return;
                }

                ShowInspectorStatus("Применено");
                return;
            }

            if (node is { } canNode &&
                CanChannelCatalog.IsCanKind(canNode.Kind))
            {
                if (field.Value == value &&
                    field.Key != CanChannelCatalog.ChannelKey)
                {
                    return;
                }

                if (!_vm.Logic.TrySetCanField(
                        canNode,
                        field,
                        value,
                        out string error))
                {
                    _vm.ShowWarning(error);
                    RefreshInspector(node);
                    return;
                }

                ShowInspectorStatus("Применено");
                return;
            }

            if (node is { Kind: LogicNodeKind.LoggerItem } loggerItem)
            {
                if (field.Value == value)
                    return;

                if (!_vm.Logic.TrySetLoggerField(
                        loggerItem,
                        field,
                        value,
                        out string loggerError))
                {
                    _vm.ShowWarning(loggerError);
                    RefreshInspector(node);
                    return;
                }

                ShowInspectorStatus("Применено");
                return;
            }

            if (node is { Kind: LogicNodeKind.Dash } dash &&
                field.Key == LogicState.DashSignalFieldKey)
            {
                _vm.Logic.SetDashSignal(dash, value);
                ShowInspectorStatus("Применено");
                return;
            }

            if (node is { Kind: LogicNodeKind.Gps } gps &&
                field.Key == LogicState.GpsSignalFieldKey)
            {
                _vm.Logic.SetGpsSignal(gps, value);
                ShowInspectorStatus("Применено");
                return;
            }

            if (node is { Kind: LogicNodeKind.AlarmSignal } alarm &&
                field.Key == LogicState.AlarmSignalFieldKey)
            {
                _vm.Logic.SetAlarmSignal(alarm, value);
                ShowInspectorStatus("Применено");
                return;
            }

            if (node is { } extra && ExtraNodeCatalog.IsExtraKind(extra.Kind))
            {
                if (field.Value == value &&
                    field.Key != ExtraNodeCatalog.NumberKey)
                {
                    return;
                }

                if (!ExtraNodeCatalog.TrySetField(
                        extra,
                        field,
                        value,
                        out string extraError))
                {
                    _vm.ShowWarning(extraError);
                    RefreshInspector(node);
                    return;
                }

                _vm.Logic.NotifyChanged();
                ShowInspectorStatus("Применено");
                return;
            }

            if (field.Value == value)
                return;

            field.Value = value;

            if (node is { Kind: LogicNodeKind.Adc } adc &&
                field.Key == LogicState.AdcChannelFieldKey)
            {
                adc.Title = $"ADC.{value}";
            }
            else if (node is { Kind: LogicNodeKind.Di } di &&
                     field.Key == LogicState.DiChannelFieldKey)
            {
                di.Title = $"DI.{value}";
            }

            _vm.Logic.NotifyChanged();
            ShowInspectorStatus("Применено");
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);

            if (e.Source is TextBox or ComboBox)
                return;

            bool control = (e.KeyModifiers & KeyModifiers.Control) != 0;
            bool shift = (e.KeyModifiers & KeyModifiers.Shift) != 0;

            if (control && e.Key == Key.Z && !shift)
            {
                UndoLogic();
                e.Handled = true;
                return;
            }

            if (control && (e.Key == Key.Y || (e.Key == Key.Z && shift)))
            {
                RedoLogic();
                e.Handled = true;
                return;
            }

            if (e.Key != Key.Delete)
                return;

            var nodes = _vm.Logic.Nodes
                .Where(node => IsNodeSelected(node) && !node.IsFixed)
                .ToList();

            if (nodes.Count == 0)
                return;

            _selectedNodeIds.Clear();
            _selectedNode = null;

            foreach (var node in nodes)
                _vm.Logic.DeleteNode(node);

            e.Handled = true;
        }

        private static double GetNodeWidth(LogicNode node) =>
            IsInputChip(node) ? InputNodeWidth : NodeWidth;

        private static double GetNodeHeight(LogicNode node)
        {
            int outputRows = node.Outputs.Count;
            int inputStart = Math.Max(1, outputRows);

            return RowHeight * Math.Max(
                1,
                Math.Max(outputRows, inputStart + node.Inputs.Count));
        }

        private static double GetOutputY(LogicNode node, int index) =>
            node.Y + index * RowHeight + RowHeight / 2.0;

        private static double GetInputY(LogicNode node, int index) =>
            node.Y +
            (Math.Max(1, node.Outputs.Count) + index) * RowHeight +
            RowHeight / 2.0;

        private static double GetOutputPortOffset(LogicNode node) => RowHeight / 2.0;

        private static double Distance(Point a, Point b)
        {
            double dx = a.X - b.X;
            double dy = a.Y - b.Y;
            return Math.Sqrt(dx * dx + dy * dy);
        }

        /// <summary>
        /// Цвет порта по типу значения.
        /// </summary>
        private static IBrush GetPortBrush(LogicPort port) => port.ValueType switch
        {
            LogicValueType.Logical => PortLogical,
            LogicValueType.Numeric => PortNumeric,
            LogicValueType.Text => PortText,
            LogicValueType.Axis => PortAxis,
            _ => PortAny
        };

    }
}
