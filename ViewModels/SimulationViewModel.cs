// ============================================================================
// SimulationViewModel.cs
// ============================================================================
// Симуляция входных сигналов: ADC, DI и DASH_*.
// Значения подставляются в PreviewInput / PreviewValue элементов
// с совпадающим INPUT, поэтому холст обновляется сразу.
// Панель симуляции активна только при раскрытой секции справа,
// чтобы не перезаписывать сохранённый предпросмотр при загрузке проекта.
//
// Автор: Likus
// 28.11.2026
// ============================================================================

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using tdg_dash_studio.Models;
using tdg_dash_studio.Services;

namespace tdg_dash_studio.ViewModels
{
    /// <summary>
    /// Набор сигналов и применение их к элементам редактора.
    /// </summary>
    public sealed class SimulationViewModel : IDisposable
    {
        private readonly EditorState _editor;
        private readonly AssetLibrary _assets;
        private readonly Dictionary<string, SimulationSignal> _signals =
            new(StringComparer.OrdinalIgnoreCase);
        private bool _isActive;
        private bool _suspendApply;
        private bool _disposed;

        public SimulationViewModel(EditorState editor, AssetLibrary assets)
        {
            _editor = editor ?? throw new ArgumentNullException(nameof(editor));
            _assets = assets ?? throw new ArgumentNullException(nameof(assets));

            for (int channel = 1; channel <= 8; channel++)
            {
                AddSignal(
                    AnalogInputs,
                    $"ADC.{channel}",
                    $"ADC.{channel}",
                    0,
                    channel == 8 ? 20 : 5,
                    0.1);
            }

            for (int channel = 1; channel <= 5; channel++)
            {
                AddSignal(
                    DigitalInputs,
                    $"DI.{channel}",
                    $"DI.{channel}",
                    0,
                    1,
                    1,
                    isLogical: true);
            }

            AddSignal(AlarmSignals, "ALARM_OILP", "Давл. масла", 0, 1, 1, true);
            AddSignal(AlarmSignals, "ALARM_OILT", "Т. масла", 0, 1, 1, true);
            AddSignal(AlarmSignals, "ALARM_ENGT", "Т. двигателя", 0, 1, 1, true);
            AddSignal(AlarmSignals, "ALARM_VBAT", "АКБ", 0, 1, 1, true);

            AddSignal(DashSignals, "DASH_SPEED", "Скорость", 0, 300, 1);
            AddSignal(DashSignals, "DASH_RPM", "Обороты", 0, 10000, 10);
            AddSignal(DashSignals, "DASH_ENGT", "Т. ОЖ", -40, 150, 1);
            AddSignal(DashSignals, "DASH_AIRT", "Т. воздуха", -40, 80, 1);
            AddSignal(DashSignals, "DASH_OILP", "Давл. масла", 0, 10, 0.1);
            AddSignal(DashSignals, "DASH_OILT", "Т. масла", -40, 150, 1);
            AddSignal(DashSignals, "DASH_FUELL", "Топливо", 0, 100, 1);
            AddSignal(DashSignals, "DASH_FUELP", "Давл. топл.", 0, 10, 0.1);
            AddSignal(DashSignals, "DASH_MAP", "MAP", 0, 300, 1);
            AddSignal(DashSignals, "DASH_AFR", "AFR", 0, 25, 0.1);
            AddSignal(DashSignals, "DASH_GEAR", "Передача", 0, 8, 1);
            AddSignal(DashSignals, "DASH_ODO", "Одометр", 0, 999999, 1);

            _editor.ElementsCollectionChanged += OnElementsChanged;
            _editor.ElementChanged += OnElementChanged;
        }

        public ObservableCollection<SimulationSignal> AnalogInputs { get; } = new();

        public ObservableCollection<SimulationSignal> DigitalInputs { get; } = new();

        public ObservableCollection<SimulationSignal> AlarmSignals { get; } = new();

        public ObservableCollection<SimulationSignal> DashSignals { get; } = new();

        /// <summary>
        /// Раскрыта ли панель симуляции.
        /// </summary>
        public bool IsActive => _isActive;

        /// <summary>
        /// Включает или выключает подстановку значений в предпросмотр.
        /// </summary>
        public void SetActive(bool active)
        {
            if (_isActive == active)
                return;

            _isActive = active;

            if (active)
                Apply();
            else
                ClearPreviewEnabled();
        }

        /// <summary>
        /// Находит сигнал по имени.
        /// </summary>
        public SimulationSignal? Find(string key) =>
            _signals.TryGetValue(key, out var signal) ? signal : null;

        /// <summary>
        /// Сбрасывает все сигналы в ноль.
        /// </summary>
        public void Reset()
        {
            _suspendApply = true;

            try
            {
                foreach (var signal in _signals.Values)
                    signal.Value = 0;
            }
            finally
            {
                _suspendApply = false;
            }

            Apply();
        }

        /// <summary>
        /// Переносит текущие значения в элементы.
        /// </summary>
        private void Apply()
        {
            if (!_isActive)
                return;

            foreach (var element in _editor.Elements)
            {
                if (element is not ISignalInput input ||
                    string.IsNullOrWhiteSpace(input.Input))
                {
                    continue;
                }

                if (!_signals.TryGetValue(input.Input.Trim(), out var signal))
                    continue;

                double value = signal.Value;

                switch (element)
                {
                    case ArrowElement arrow:
                        arrow.PreviewInput = value;
                        break;
                    case BarTElement barT:
                        barT.PreviewInput = value;
                        break;
                    case BarLElement barL:
                        barL.PreviewInput = value;
                        break;
                    case BarSElement barS:
                        barS.PreviewInput = value;
                        break;
                    case DigitElement digit:
                        digit.PreviewValue = value;
                        ElementAutoSizeService.Fit(digit, _assets);
                        break;
                }
            }

            foreach (var element in _editor.Elements)
                element.PreviewEnabled = EvaluateEnable(element);
        }

        /// <summary>
        /// Оценивает ENABLE по доступным сигналам симуляции.
        /// Неизвестные выражения не переопределяются.
        /// </summary>
        private bool? EvaluateEnable(Element element)
        {
            string expression = (element.EnableExpression ?? "").Trim();

            if (expression.Length == 0)
                return true;

            bool negate = false;

            if (expression.StartsWith("NOT ", StringComparison.OrdinalIgnoreCase))
            {
                negate = true;
                expression = expression[4..].Trim();
            }
            else if (expression.StartsWith('!'))
            {
                negate = true;
                expression = expression[1..].Trim();
            }

            bool? value = ResolveEnableSignal(expression);

            if (value is null)
                return null;

            return negate ? !value.Value : value;
        }

        private bool? ResolveEnableSignal(string name)
        {
            if (string.Equals(name, "HI", StringComparison.OrdinalIgnoreCase))
                return true;

            if (string.Equals(name, "LO", StringComparison.OrdinalIgnoreCase))
                return false;

            if (string.Equals(name, "ALARM", StringComparison.OrdinalIgnoreCase))
            {
                foreach (var alarm in AlarmSignals)
                {
                    if (alarm.BoolValue)
                        return true;
                }

                return false;
            }

            if (!_signals.TryGetValue(name, out var signal))
                return null;

            return signal.IsLogical
                ? signal.BoolValue
                : Math.Abs(signal.Value) > 0.0001;
        }

        private void ClearPreviewEnabled()
        {
            foreach (var element in _editor.Elements)
                element.PreviewEnabled = null;
        }

        private void AddSignal(
            ObservableCollection<SimulationSignal> target,
            string key,
            string displayName,
            double minimum,
            double maximum,
            double step,
            bool isLogical = false)
        {
            var signal = new SimulationSignal(
                key,
                displayName,
                minimum,
                maximum,
                step,
                isLogical);

            signal.PropertyChanged += OnSignalChanged;
            _signals[key] = signal;
            target.Add(signal);
        }

        private void OnSignalChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (_suspendApply || e.PropertyName != nameof(SimulationSignal.Value))
                return;

            Apply();
        }

        private void OnElementsChanged(
            object? sender,
            System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            Apply();
        }

        private void OnElementChanged(
            object? sender,
            ElementChangedEventArgs e)
        {
            if (e.PropertyName == nameof(ISignalInput.Input) ||
                e.PropertyName == nameof(Element.EnableExpression))
            {
                Apply();
            }
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            _editor.ElementsCollectionChanged -= OnElementsChanged;
            _editor.ElementChanged -= OnElementChanged;
            ClearPreviewEnabled();

            foreach (var signal in _signals.Values)
                signal.PropertyChanged -= OnSignalChanged;

            _signals.Clear();
        }
    }
}
