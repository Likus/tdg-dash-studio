// ============================================================================
// ElementArrangementService.cs
// ============================================================================
// Выравнивание и распределение выделенных элементов.
// Работает по визуальным границам элемента, а не по X/Y: у TEXT и ARROW
// координата — это точка привязки, а не левый верхний угол.
//
// Автор: Likus
// 26.11.2026
// ============================================================================

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using tdg_dash_studio.Models;

namespace tdg_dash_studio.Services
{
    /// <summary>
    /// Режим выравнивания группы элементов.
    /// </summary>
    public enum ElementAlignment
    {
        Left,
        CenterHorizontal,
        Right,
        Top,
        CenterVertical,
        Bottom
    }

    /// <summary>
    /// Новое положение элемента для команды перемещения.
    /// </summary>
    public readonly record struct ElementPlacement(
        Element Element,
        double OldX,
        double OldY,
        double NewX,
        double NewY);

    /// <summary>
    /// Считает координаты для выравнивания и распределения.
    /// </summary>
    public static class ElementArrangementService
    {
        /// <summary>
        /// Выравнивает элементы по общим границам группы.
        /// </summary>
        public static IReadOnlyList<ElementPlacement> Align(
            IReadOnlyList<Element> elements,
            ElementAlignment alignment)
        {
            if (elements is null || elements.Count < 2)
                return Array.Empty<ElementPlacement>();

            var entries = elements
                .Select(element => (Element: element, Bounds: ElementGeometry.GetBounds(element)))
                .ToList();

            double left = entries.Min(entry => entry.Bounds.X);
            double top = entries.Min(entry => entry.Bounds.Y);
            double right = entries.Max(entry => entry.Bounds.X + entry.Bounds.Width);
            double bottom = entries.Max(entry => entry.Bounds.Y + entry.Bounds.Height);

            var result = new List<ElementPlacement>();

            foreach (var entry in entries)
            {
                double offsetX = alignment switch
                {
                    ElementAlignment.Left => left - entry.Bounds.X,
                    ElementAlignment.CenterHorizontal =>
                        (left + right) / 2.0 - (entry.Bounds.X + entry.Bounds.Width / 2.0),
                    ElementAlignment.Right => right - (entry.Bounds.X + entry.Bounds.Width),
                    _ => 0
                };

                double offsetY = alignment switch
                {
                    ElementAlignment.Top => top - entry.Bounds.Y,
                    ElementAlignment.CenterVertical =>
                        (top + bottom) / 2.0 - (entry.Bounds.Y + entry.Bounds.Height / 2.0),
                    ElementAlignment.Bottom => bottom - (entry.Bounds.Y + entry.Bounds.Height),
                    _ => 0
                };

                AddIfMoved(result, entry.Element, offsetX, offsetY);
            }

            return result;
        }

        /// <summary>
        /// Распределяет элементы так, чтобы центры шли с равным шагом.
        /// Крайние элементы остаются на месте.
        /// </summary>
        public static IReadOnlyList<ElementPlacement> Distribute(
            IReadOnlyList<Element> elements,
            bool horizontal)
        {
            if (elements is null || elements.Count < 3)
                return Array.Empty<ElementPlacement>();

            var ordered = elements
                .Select(element => (Element: element, Bounds: ElementGeometry.GetBounds(element)))
                .OrderBy(entry => horizontal
                    ? entry.Bounds.X + entry.Bounds.Width / 2.0
                    : entry.Bounds.Y + entry.Bounds.Height / 2.0)
                .ToList();

            double CenterOf((Element Element, Rect Bounds) entry) => horizontal
                ? entry.Bounds.X + entry.Bounds.Width / 2.0
                : entry.Bounds.Y + entry.Bounds.Height / 2.0;

            double first = CenterOf(ordered[0]);
            double last = CenterOf(ordered[^1]);
            double step = (last - first) / (ordered.Count - 1);
            var result = new List<ElementPlacement>();

            for (int i = 1; i < ordered.Count - 1; i++)
            {
                double target = first + step * i;
                double offset = target - CenterOf(ordered[i]);

                AddIfMoved(
                    result,
                    ordered[i].Element,
                    horizontal ? offset : 0,
                    horizontal ? 0 : offset);
            }

            return result;
        }

        private static void AddIfMoved(
            List<ElementPlacement> result,
            Element element,
            double offsetX,
            double offsetY)
        {
            if (Math.Abs(offsetX) < 0.001 && Math.Abs(offsetY) < 0.001)
                return;

            result.Add(new ElementPlacement(
                element,
                element.X,
                element.Y,
                element.X + offsetX,
                element.Y + offsetY));
        }
    }
}
