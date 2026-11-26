// ============================================================================
// ElementListRow.cs
// ============================================================================
// Строка списка элементов: элемент или заголовок группы.
//
// Автор: Likus
// 26.11.2026
// ============================================================================

using tdg_dash_studio.Models;

namespace tdg_dash_studio.ViewModels
{
    /// <summary>
    /// Готовая строка для списка элементов.
    /// </summary>
    public sealed class ElementListRow
    {
        private ElementListRow()
        {
        }

        /// <summary>Элемент строки или null для заголовка группы.</summary>
        public Element? Element { get; private init; }

        /// <summary>True для заголовка группы.</summary>
        public bool IsGroupHeader => Element is null;

        /// <summary>Имя группы для заголовка.</summary>
        public string GroupName { get; private init; } = "";

        /// <summary>Раскрыта ли группа.</summary>
        public bool IsExpanded { get; private init; }

        /// <summary>Символ состояния группы.</summary>
        public string ExpandGlyph => IsExpanded ? "▾" : "▸";

        /// <summary>Количество элементов в группе.</summary>
        public string CountText { get; private init; } = "";

        /// <summary>Иконка типа элемента.</summary>
        public string Icon { get; private init; } = "";

        /// <summary>Отображаемое имя.</summary>
        public string Title { get; private init; } = "";

        /// <summary>Прозрачность выключенного элемента.</summary>
        public double Opacity { get; private init; } = 1.0;

        /// <summary>Признак битой ссылки на ресурс.</summary>
        public bool HasBrokenAssets { get; private init; }

        /// <summary>Отступ строки внутри группы.</summary>
        public Avalonia.Thickness IndentMargin { get; private init; }

        /// <summary>True для элемента, вложенного в группу.</summary>
        public bool IsGroupMember { get; private init; }

        /// <summary>Фон строки: заголовок группы выделяется.</summary>
        public string RowBackground { get; private init; } = "Transparent";

        public static ElementListRow ForElement(
            Element element,
            bool inGroup = false) => new()
        {
            Element = element,
            Icon = element.TypeIcon,
            Title = element.Name,
            Opacity = element.ListOpacity,
            HasBrokenAssets = element.HasBrokenAssets,
            IndentMargin = inGroup
                ? new Avalonia.Thickness(16, 0, 0, 0)
                : default,
            IsGroupMember = inGroup
        };

        public static ElementListRow ForGroup(
            string group,
            int count,
            bool expanded) => new()
        {
            GroupName = group,
            CountText = $"({count})",
            IsExpanded = expanded,
            RowBackground = "#2A2A2E"
        };
    }
}
