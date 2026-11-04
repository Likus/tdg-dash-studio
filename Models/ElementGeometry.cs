// ============================================================================
// ElementGeometry.cs
// ============================================================================
// Перевод якоря элемента в прямоугольник на холсте.
// 
// Автор: Likus
// 04.11.2026
// ============================================================================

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
    }
}
