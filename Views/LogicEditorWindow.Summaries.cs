// ============================================================================
// LogicEditorWindow.axaml.Part4.cs
// ============================================================================
// Часть partial-класса LogicEditorWindow.
//
// Автор: Likus
// 18.11.2026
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
                Foreground = MutedText,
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
                Foreground = new SolidColorBrush(Color.Parse("#7FB6FF")),
                FontSize = 11,
                TextWrapping = TextWrapping.Wrap,
                Cursor = new Cursor(StandardCursorType.Hand)
            };

            if (target is not null)
            {
                block.PointerPressed += (_, e) =>
                {
                    _selectedNode = target;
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
                Foreground = MutedText,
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
                Background = new SolidColorBrush(Color.Parse("#1E1E1E")),
                Foreground = Brushes.White,
                BorderBrush = new SolidColorBrush(Color.Parse("#3F3F46")),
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
                Background = new SolidColorBrush(Color.Parse("#1E1E1E")),
                Foreground = Brushes.White,
                BorderBrush = new SolidColorBrush(Color.Parse("#3F3F46"))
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
                        Foreground = MutedText,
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

            if (e.Key != Key.Delete)
                return;

            if (e.Source is TextBox or ComboBox)
                return;

            if (_selectedNode is null || _selectedNode.IsFixed)
                return;

            var node = _selectedNode;
            _selectedNode = null;

            if (_vm.Logic.DeleteNode(node))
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

        private static IBrush GetNodeBackground(LogicNode node) => node.Kind switch
        {
            LogicNodeKind.ConstantTrue => TrueBackground,
            LogicNodeKind.ConstantFalse => FalseBackground,
            LogicNodeKind.IgnitionSt => IgnitionBackground,
            LogicNodeKind.AlarmSignal => AlarmBackground,
            LogicNodeKind.Adc => AdcBackground,
            LogicNodeKind.Di => DiBackground,
            LogicNodeKind.Data or LogicNodeKind.TimeHHMM or LogicNodeKind.TimeHHMMSS =>
                SystemBackground,
            LogicNodeKind.Dash => DashBackground,
            LogicNodeKind.Can1Channel or LogicNodeKind.Can2Channel => CanBackground,
            LogicNodeKind.Axis => AxisBackground,
            LogicNodeKind.Convert => ConvertBackground,
            LogicNodeKind.Timer => TimerBackground,
            LogicNodeKind.Counter => CounterBackground,
            LogicNodeKind.Compare or LogicNodeKind.And or
                LogicNodeKind.Or or LogicNodeKind.Not or
                LogicNodeKind.CheckBit => GateBackground,
            LogicNodeKind.LoggerSetup or LogicNodeKind.LoggerItem =>
                LoggerBackground,
            LogicNodeKind.Wifi => WifiBackground,
            LogicNodeKind.ElementSink => SinkBackground,
            _ => node.Kind == LogicNodeKind.Gps ? GpsBackground : NodeBackground
        };

        private static IBrush GetNodeBorder(LogicNode node) => node.Kind switch
        {
            LogicNodeKind.ConstantTrue => TrueBorder,
            LogicNodeKind.ConstantFalse => FalseBorder,
            LogicNodeKind.IgnitionSt => IgnitionBorder,
            LogicNodeKind.AlarmSignal => AlarmBorder,
            LogicNodeKind.Adc => AdcBorder,
            LogicNodeKind.Di => DiBorder,
            LogicNodeKind.Data or LogicNodeKind.TimeHHMM or LogicNodeKind.TimeHHMMSS =>
                SystemBorder,
            LogicNodeKind.Dash => DashBorder,
            LogicNodeKind.Can1Channel or LogicNodeKind.Can2Channel => CanBorder,
            LogicNodeKind.Axis => AxisBorder,
            LogicNodeKind.Convert => ConvertBorder,
            LogicNodeKind.Timer => TimerBorder,
            LogicNodeKind.Counter => CounterBorder,
            LogicNodeKind.Compare or LogicNodeKind.And or
                LogicNodeKind.Or or LogicNodeKind.Not or
                LogicNodeKind.CheckBit => GateBorder,
            LogicNodeKind.LoggerSetup or LogicNodeKind.LoggerItem =>
                LoggerBorder,
            LogicNodeKind.Wifi => WifiBorder,
            LogicNodeKind.ElementSink => SinkBorder,
            _ => node.Kind == LogicNodeKind.Gps ? GpsBorder : NodeBorder
        };

        private static IBrush GetNodeAccent(LogicNode node) => node.Kind switch
        {
            LogicNodeKind.ConstantTrue => PortLogical,
            LogicNodeKind.ConstantFalse => FalseBorder,
            LogicNodeKind.IgnitionSt => IgnitionBorder,
            LogicNodeKind.AlarmSignal => AlarmBorder,
            LogicNodeKind.Adc => AdcBorder,
            LogicNodeKind.Di => DiBorder,
            LogicNodeKind.Data or LogicNodeKind.TimeHHMM or LogicNodeKind.TimeHHMMSS =>
                SystemBorder,
            LogicNodeKind.Dash => DashBorder,
            LogicNodeKind.Can1Channel or LogicNodeKind.Can2Channel => CanBorder,
            LogicNodeKind.Axis => AxisBorder,
            LogicNodeKind.Convert => ConvertBorder,
            LogicNodeKind.Timer => TimerBorder,
            LogicNodeKind.Counter => CounterBorder,
            LogicNodeKind.Compare or LogicNodeKind.And or
                LogicNodeKind.Or or LogicNodeKind.Not or
                LogicNodeKind.CheckBit => GateBorder,
            LogicNodeKind.LoggerSetup or LogicNodeKind.LoggerItem =>
                LoggerBorder,
            LogicNodeKind.Wifi => WifiBorder,
            LogicNodeKind.ElementSink => SinkBorder,
            _ => node.Kind == LogicNodeKind.Gps ? GpsBorder : NodeBorder
        };

        /// <summary>
        /// Свечение выбранной ноды и связанных экземпляров DASH.
        /// </summary>
        private static BoxShadows GetNodeGlow(bool isSelected, bool isSharedPeer)
        {
            if (isSelected)
            {
                return new BoxShadows(new BoxShadow
                {
                    Blur = 14,
                    Spread = 2,
                    Color = Color.Parse("#AAFFD166")
                });
            }

            if (isSharedPeer)
            {
                return new BoxShadows(new BoxShadow
                {
                    Blur = 10,
                    Spread = 1,
                    Color = Color.Parse("#66E0C8FF")
                });
            }

            return default;
        }

        private static IBrush GetBackground(LogicNodeKind kind) => kind switch
        {
            LogicNodeKind.ConstantTrue => TrueBackground,
            LogicNodeKind.ConstantFalse => FalseBackground,
            LogicNodeKind.IgnitionSt => IgnitionBackground,
            LogicNodeKind.AlarmSignal => AlarmBackground,
            LogicNodeKind.Adc => AdcBackground,
            LogicNodeKind.Di => DiBackground,
            LogicNodeKind.Data or LogicNodeKind.TimeHHMM or LogicNodeKind.TimeHHMMSS =>
                SystemBackground,
            LogicNodeKind.Dash => DashBackground,
            LogicNodeKind.Can1Channel or LogicNodeKind.Can2Channel => CanBackground,
            LogicNodeKind.Axis => AxisBackground,
            LogicNodeKind.Convert => ConvertBackground,
            LogicNodeKind.Timer => TimerBackground,
            LogicNodeKind.Counter => CounterBackground,
            LogicNodeKind.Compare or LogicNodeKind.And or
                LogicNodeKind.Or or LogicNodeKind.Not or
                LogicNodeKind.CheckBit => GateBackground,
            LogicNodeKind.LoggerSetup or LogicNodeKind.LoggerItem =>
                LoggerBackground,
            LogicNodeKind.Wifi => WifiBackground,
            _ => kind == LogicNodeKind.Gps ? GpsBackground : NodeBackground
        };

        private static IBrush GetBorder(LogicNodeKind kind) => kind switch
        {
            LogicNodeKind.ConstantTrue => TrueBorder,
            LogicNodeKind.ConstantFalse => FalseBorder,
            LogicNodeKind.IgnitionSt => IgnitionBorder,
            LogicNodeKind.AlarmSignal => AlarmBorder,
            LogicNodeKind.Adc => AdcBorder,
            LogicNodeKind.Di => DiBorder,
            LogicNodeKind.Data or LogicNodeKind.TimeHHMM or LogicNodeKind.TimeHHMMSS =>
                SystemBorder,
            LogicNodeKind.Dash => DashBorder,
            LogicNodeKind.Can1Channel or LogicNodeKind.Can2Channel => CanBorder,
            LogicNodeKind.Axis => AxisBorder,
            LogicNodeKind.Convert => ConvertBorder,
            LogicNodeKind.Timer => TimerBorder,
            LogicNodeKind.Counter => CounterBorder,
            LogicNodeKind.Compare or LogicNodeKind.And or
                LogicNodeKind.Or or LogicNodeKind.Not or
                LogicNodeKind.CheckBit => GateBorder,
            LogicNodeKind.LoggerSetup or LogicNodeKind.LoggerItem =>
                LoggerBorder,
            LogicNodeKind.Wifi => WifiBorder,
            _ => kind == LogicNodeKind.Gps ? GpsBorder : NodeBorder
        };
    }
}
