// ============================================================================
// TimerCounterSettingsService.cs
// ============================================================================
// Настройки таймера TIM и счётчика COUNTER.
//
// Автор: Likus
// 18.11.2026
// ============================================================================

using System.Globalization;
using System.Linq;

namespace tdg_dash_studio.Models.Logic
{
    /// <summary>
    /// Номера, проверка и сохранение полей TIM/COUNTER.
    /// </summary>
    internal sealed class TimerCounterSettingsService
    {
        private readonly LogicState _owner;

        public TimerCounterSettingsService(LogicState owner)
        {
            _owner = owner;
        }

        public static int GetTimerNumber(LogicNode node)
        {
            var field = node.Fields.Find(item =>
                item.Key == TimerCatalog.NumberKey);

            return TimerCatalog.TryParseNumber(field?.Value, out int number)
                ? number
                : 1;
        }

        public int NextFreeTimerNumber()
        {
            var used = _owner.Nodes
                .Where(node => node.Kind == LogicNodeKind.Timer)
                .Select(GetTimerNumber)
                .ToHashSet();

            for (int number = TimerCatalog.MinNumber;
                 number <= TimerCatalog.MaxNumber;
                 number++)
            {
                if (!used.Contains(number))
                    return number;
            }

            return TimerCatalog.MaxNumber;
        }

        public int CountTimerInstances(int number) =>
            _owner.Nodes.Count(node =>
                node.Kind == LogicNodeKind.Timer &&
                GetTimerNumber(node) == number);

        public bool TrySetTimerField(
            LogicNode node,
            LogicField field,
            string value,
            out string error)
        {
            error = "";

            if (node.Kind != LogicNodeKind.Timer)
            {
                error = "Нода не является таймером TIM.";
                return false;
            }

            var actualField = node.Fields.Find(item => item.Key == field.Key);
            if (actualField is null)
            {
                error = "Поле таймера не найдено.";
                return false;
            }

            field = actualField;

            if (field.Key == TimerCatalog.NumberKey)
            {
                if (!TimerCatalog.TryParseNumber(value, out int number))
                {
                    error = $"Номер должен быть целым числом от " +
                            $"{TimerCatalog.MinNumber} до {TimerCatalog.MaxNumber}.";
                    return false;
                }

                field.Value = number.ToString(CultureInfo.InvariantCulture);
                node.Title = TimerCatalog.FormatNodeName(number);
                _owner.NotifyChanged();
                return true;
            }

            if (field.Key is TimerCatalog.HighKey or TimerCatalog.LowKey)
            {
                if (!TimerCatalog.TryNormalizeDuration(value, out string normalized))
                {
                    error = $"Длительность — миллисекунды от 0 до " +
                            $"{TimerCatalog.MaxDuration} или флаг R.";
                    return false;
                }

                field.Value = normalized;
                _owner.NotifyChanged();
                return true;
            }

            error = "Неизвестное поле таймера.";
            return false;
        }

        public static int GetCounterNumber(LogicNode node)
        {
            var field = node.Fields.Find(item =>
                item.Key == CounterCatalog.NumberKey);

            return CounterCatalog.TryParseNumber(field?.Value, out int number)
                ? number
                : 1;
        }

        public int NextFreeCounterNumber()
        {
            var used = _owner.Nodes
                .Where(node => node.Kind == LogicNodeKind.Counter)
                .Select(GetCounterNumber)
                .ToHashSet();

            for (int number = CounterCatalog.MinNumber;
                 number <= CounterCatalog.MaxNumber;
                 number++)
            {
                if (!used.Contains(number))
                    return number;
            }

            return CounterCatalog.MaxNumber;
        }

        public int CountCounterInstances(int number) =>
            _owner.Nodes.Count(node =>
                node.Kind == LogicNodeKind.Counter &&
                GetCounterNumber(node) == number);

        public bool TrySetCounterField(
            LogicNode node,
            LogicField field,
            string value,
            out string error)
        {
            error = "";

            if (node.Kind != LogicNodeKind.Counter)
            {
                error = "Нода не является счётчиком COUNTER.";
                return false;
            }

            var actualField = node.Fields.Find(item => item.Key == field.Key);
            if (actualField is null)
            {
                error = "Поле счётчика не найдено.";
                return false;
            }

            field = actualField;

            if (field.Key == CounterCatalog.NumberKey)
            {
                if (!CounterCatalog.TryParseNumber(value, out int number))
                {
                    error = $"Номер должен быть целым числом от " +
                            $"{CounterCatalog.MinNumber} до {CounterCatalog.MaxNumber}.";
                    return false;
                }

                field.Value = number.ToString(CultureInfo.InvariantCulture);
                node.Title = CounterCatalog.FormatNodeName(number);
                _owner.NotifyChanged();
                return true;
            }

            if (CounterCatalog.IsNumericKey(field.Key))
            {
                if (!CounterCatalog.TryParseInt(value, out int number))
                {
                    error = "Значение должно быть целым числом.";
                    return false;
                }

                int min = CounterCatalog.GetInt(
                    node,
                    CounterCatalog.MinKey,
                    CounterCatalog.DefaultMin);
                int max = CounterCatalog.GetInt(
                    node,
                    CounterCatalog.MaxKey,
                    CounterCatalog.DefaultMax);

                if (field.Key == CounterCatalog.MinKey)
                    min = number;

                if (field.Key == CounterCatalog.MaxKey)
                    max = number;

                if (min > max)
                {
                    error = "Минимум не может быть больше максимума.";
                    return false;
                }

                field.Value = number.ToString(CultureInfo.InvariantCulture);
                _owner.NotifyChanged();
                return true;
            }

            if (field.Key == CounterCatalog.TypeKey)
            {
                if (!CounterCatalog.TryNormalizeType(value, out string normalized))
                {
                    error = $"Тип должен быть {CounterCatalog.TypeOverflow} " +
                            $"или {CounterCatalog.TypeLimit}.";
                    return false;
                }

                field.Value = normalized;
                _owner.NotifyChanged();
                return true;
            }

            if (field.Key == CounterCatalog.RememberKey)
            {
                field.BoolValue = value is "1" or "true" or "True";
                _owner.NotifyChanged();
                return true;
            }

            error = "Неизвестное поле счётчика.";
            return false;
        }
    }
}
