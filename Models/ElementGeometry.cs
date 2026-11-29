// ============================================================================
// ElementGeometry.cs
// ============================================================================
// Перевод якоря элемента в прямоугольник на холсте.
// 
// Автор: Likus
// 29.11.2026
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
            // У BAR_T X/Y — начало хода центра картинки. Рамка элемента
            // охватывает полный ход: половину картинки до X/Y и половину
            // после конца диапазона.
            if (element is BarTElement barT)
                return GetBarTBounds(barT);

            // У BAR_S X/Y — центр, а Width/Height — нативные W/H:
            // толщина и радиус (внешний для C) или длина. Поэтому
            // габариты считаются отдельно.
            if (element is BarSElement barS)
                return GetBarSBounds(barS);

            if (element is TicksElement ticks)
                return GetTicksBounds(ticks);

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
        /// Габариты BAR_T: полный ход маркера плюс половина картинки
        /// с каждой стороны, потому что центр картинки стоит на значении.
        /// </summary>
        private static Rect GetBarTBounds(BarTElement barT)
        {
            var (imageWidth, imageHeight) = barT.GetImageBounds();

            if (imageWidth <= 0 || imageHeight <= 0)
                return new Rect(barT.X, barT.Y, barT.Width, barT.Height);

            return barT.Orientation == BarOrientation.Horizontal
                ? new Rect(
                    barT.X - imageWidth / 2.0,
                    barT.Y,
                    barT.Width,
                    barT.Height)
                : new Rect(
                    barT.X,
                    barT.Y - imageHeight / 2.0,
                    barT.Width,
                    barT.Height);
        }

        /// <summary>
        /// Габариты TICKS: для круговой — центр и радиус; для H/V —
        /// первая картинка в X/Y, последняя со сдвигом LAST-FIRST пикселей.
        /// </summary>
        private static Rect GetTicksBounds(TicksElement ticks)
        {
            double radius = Math.Max(1, ticks.Yc);
            double span = ticks.LastValue - ticks.FirstValue;
            double imageWidth = ticks.ImageWidth > 0 ? ticks.ImageWidth : 16;
            double imageHeight = ticks.ImageHeight > 0 ? ticks.ImageHeight : 16;

            return ticks.ScaleType switch
            {
                BarType.Circular => GetCenteredSquare(
                    ticks,
                    radius + 1.0),

                BarType.Horizontal => new Rect(
                    Math.Min(ticks.X, ticks.X + span) - imageWidth / 2.0,
                    ticks.Y,
                    Math.Abs(span) + imageWidth,
                    imageHeight),

                _ => new Rect(
                    ticks.X,
                    Math.Min(ticks.Y, ticks.Y + span) - imageHeight / 2.0,
                    imageWidth,
                    Math.Abs(span) + imageHeight)
            };
        }

        /// <summary>
        /// Квадрат с центром в точке элемента.
        /// </summary>
        private static Rect GetCenteredSquare(Element element, double halfSize) =>
            new Rect(
                element.X - halfSize,
                element.Y - halfSize,
                halfSize * 2.0,
                halfSize * 2.0);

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
                // H — внешний радиус: W уходит только внутрь дуги,
                // поэтому габарит равен 2H, без добавки толщины.
                BarType.Circular => new Rect(
                    barS.X - size,
                    barS.Y - size,
                    size * 2.0,
                    size * 2.0),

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
