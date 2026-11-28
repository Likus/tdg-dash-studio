// ============================================================================
// SimulationSignal.cs
// ============================================================================
// Один сигнал панели для окна симуляции.
//
// Автор: Likus
// 28.11.2026
// ============================================================================

using System;
using System.Globalization;
using tdg_dash_studio;

namespace tdg_dash_studio.ViewModels
{
    /// <summary>
    /// Регулируемый входной сигнал предпросмотра.
    /// </summary>
    public sealed class SimulationSignal : ObservableObject
    {
        private double _value;

        public SimulationSignal(
            string key,
            string displayName,
            double minimum,
            double maximum,
            double step,
            bool isLogical = false)
        {
            Key = key;
            DisplayName = displayName;
            Minimum = minimum;
            Maximum = maximum;
            Step = step;
            IsLogical = isLogical;
        }

        /// <summary>Имя сигнала в INPUT элемента, например ADC.1.</summary>
        public string Key { get; }

        /// <summary>Подпись в окне симуляции.</summary>
        public string DisplayName { get; }

        public double Minimum { get; }

        public double Maximum { get; }

        public double Step { get; }

        /// <summary>Логический сигнал: регулируется флажком.</summary>
        public bool IsLogical { get; }

        /// <summary>Текущее значение.</summary>
        public double Value
        {
            get => _value;
            set
            {
                double normalized = Math.Clamp(value, Minimum, Maximum);

                if (!SetProperty(ref _value, normalized))
                    return;

                OnPropertyChanged(nameof(ValueText));
                OnPropertyChanged(nameof(BoolValue));
            }
        }

        /// <summary>Значение для чекбокса логического сигнала.</summary>
        public bool BoolValue
        {
            get => Value >= 0.5;
            set => Value = value ? 1 : 0;
        }

        /// <summary>Значение для отображения рядом со слайдером.</summary>
        public string ValueText => IsLogical
            ? (BoolValue ? "1" : "0")
            : Value.ToString("0.###", CultureInfo.InvariantCulture);
    }
}
