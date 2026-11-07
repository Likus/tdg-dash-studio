// ============================================================================
// ElementGeometry.cs
// ============================================================================
// Перевод якоря элемента в прямоугольник на холсте.
// 
// Автор: Likus
// 07.11.2026
// ============================================================================

using System;
using Avalonia;

namespace tdg_dash_studio.Models
{
    /// <summary>
    /// Геометрические операции над элементами с разными якорями.
    /// </summary>
    public static class ElementGeometry
    {
        /// <summary>
        /// Возвращает прямоугольник элемента в координатах холста.
        /// </summary>
        public static Rect GetBounds(Element element)
        {
            // У BAR_S X/Y — центр, а Width/Height — нативные W/H:
            // толщина и радиус (длина). Поэтому габариты считаются отдельно.
            if (element is BarSElement barS)
                return GetBarSBounds(barS);

            double left = element.X;
            double top = element.Y;

            switch (element.Anchor)
            {
                case ElementAnchor.Center:
                    left -= element.Width / 2.0;
                    top -= element.Height / 2.0;
                    break;

                case ElementAnchor.Pivot when element is IPivotElement pivot:
                    left -= pivot.Xc;
                    top -= pivot.Yc;
                    break;

                case ElementAnchor.AlignmentEdge when element is IAlignedElement aligned:
                    left -= aligned.Alignment switch
                    {
                        TextAlignment.Center => element.Width / 2.0,
                        TextAlignment.Right => element.Width,
                        _ => 0
                    };
                    break;
            }

            return new Rect(left, top, element.Width, element.Height);
        }

        /// <summary>
        /// Габариты BAR_S: для кругового — внешний диаметр дуги,
        /// для линейного — длина и толщина полосы.
        /// </summary>
        private static Rect GetBarSBounds(BarSElement barS)
        {
            double thickness = Math.Max(1, barS.Width);
            double size = Math.Max(1, barS.Height);

            return barS.BarType switch
            {
                BarType.Circular => new Rect(
                    barS.X - size - thickness / 2.0,
                    barS.Y - size - thickness / 2.0,
                    (size + thickness / 2.0) * 2.0,
                    (size + thickness / 2.0) * 2.0),

                BarType.Horizontal => new Rect(
                    barS.X - size / 2.0,
                    barS.Y - thickness / 2.0,
                    size,
                    thickness),

                _ => new Rect(
                    barS.X - thickness / 2.0,
                    barS.Y - size / 2.0,
                    thickness,
                    size)
            };
        }
    }
}
