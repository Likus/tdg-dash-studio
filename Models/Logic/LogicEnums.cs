// ============================================================================
// LogicEnums.cs
// ============================================================================
// Перечисления для графа логики.
//
// Автор: Likus
// 28.11.2026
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
        Gps,

        // Значения 10–15 заняты старыми отдельными GPS-нодами:
        // их переносит MigrateLegacyGpsNode. Новые типы начинаются с 16,
        // чтобы старые проекты не приняли GPS за CAN.

        /// <summary>Приём канала CAN1.</summary>
        Can1Channel = 16,

        /// <summary>Приём канала CAN2.</summary>
        Can2Channel = 17,

        /// <summary>Таблица значений AXIS.</summary>
        Axis = 18,

        /// <summary>Преобразование по двум осям AXIS.</summary>
        Convert = 19,

        /// <summary>Сравнение чисел.</summary>
        Compare = 20,

        /// <summary>Логическое И.</summary>
        And = 21,

        /// <summary>Логическое ИЛИ.</summary>
        Or = 22,

        /// <summary>Логическое НЕ.</summary>
        Not = 23,

        /// <summary>Проверка бита числа.</summary>
        CheckBit = 24,

        /// <summary>Включение логгера.</summary>
        LoggerSetup = 25,

        /// <summary>Записываемый параметр логгера.</summary>
        LoggerItem = 26,

        /// <summary>Состояние зажигания.</summary>
        IgnitionSt = 27,

        /// <summary>Сигнал аварии панели ALARM_*.</summary>
        AlarmSignal = 28,

        /// <summary>Сигнал времени круга LAPTIME_*/LAPTIME.N.</summary>
        Laptime = 29,

        /// <summary>Настройка Wi-Fi WIFI_SETUP.</summary>
        Wifi = 30,

        /// <summary>Таймер TIM.N.</summary>
        Timer = 31,

        /// <summary>Счётчик COUNTER.N.</summary>
        Counter = 32,

        /// <summary>Сборка битов в пакет CAN_STREAM.N.</summary>
        CanStream = 33,

        /// <summary>Отправка пакета CAN1_OUT.N.</summary>
        Can1Out = 34,

        /// <summary>Отправка пакета CAN2_OUT.N.</summary>
        Can2Out = 35,

        /// <summary>Пик сигнала PEAK.N.</summary>
        Peak = 36,

        /// <summary>Выражение MATH.N.</summary>
        Math = 37,

        /// <summary>Память значения MEMORY.N.</summary>
        Memory = 38,

        /// <summary>Светодиод LED.N.</summary>
        Led = 39,

        /// <summary>Настройка видео TV_SETUP.</summary>
        TvSetup = 40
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
        Any,

        /// <summary>Ссылка на таблицу AXIS.</summary>
        Axis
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
        Color,

        /// <summary>Таблица чисел.</summary>
        Table
    }
}
