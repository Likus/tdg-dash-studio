// ============================================================================
// LogicEnums.cs
// ============================================================================
// Перечисления для графа логики.
// 
// Автор: Likus
// 07.11.2026
// ============================================================================

namespace tdg_dash_studio.Models.Logic
{
    /// <summary>
    /// Тип ноды логики.
    /// </summary>
    public enum LogicNodeKind
    {
        /// <summary>Статичный вход HI.</summary>
        ConstantTrue,

        /// <summary>Статичный вход LO.</summary>
        ConstantFalse,

        /// <summary>Аналоговый вход ADC.1–ADC.8.</summary>
        Adc,

        /// <summary>Выходная нода графического элемента.</summary>
        ElementSink,

        /// <summary>Системная переменная дисплея DASH_*.</summary>
        Dash,

        /// <summary>Цифровой вход дисплея DI.1–DI.5.</summary>
        Di,

        /// <summary>Системная дата DATA.</summary>
        Data,

        /// <summary>Системное время TIME_HHMM.</summary>
        TimeHHMM,

        /// <summary>Системное время TIME_HHMMSS.</summary>
        TimeHHMMSS,

        /// <summary>GPS-сигнал с выбором из списка.</summary>
        Gps
    }

    /// <summary>
    /// Тип значения на порту ноды.
    /// </summary>
    public enum LogicValueType
    {
        /// <summary>Логическое значение.</summary>
        Logical,

        /// <summary>Числовое значение.</summary>
        Numeric,

        /// <summary>Строковое значение.</summary>
        Text,

        /// <summary>Любое значение.</summary>
        Any
    }

    /// <summary>
    /// Тип редактируемого поля ноды.
    /// </summary>
    public enum LogicFieldType
    {
        /// <summary>Число.</summary>
        Number,

        /// <summary>Логическое значение.</summary>
        Boolean,

        /// <summary>Текст.</summary>
        Text,

        /// <summary>Выбор из списка.</summary>
        Enum,

        /// <summary>Ссылка на сигнал.</summary>
        Signal,

        /// <summary>Цвет.</summary>
        Color
    }
}
