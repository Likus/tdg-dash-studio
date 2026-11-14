// ============================================================================
// CanvasGrid.cs
// ============================================================================
// Сетка на холсте: рисуется под элементами и масштабируется вместе с ним.
// Толщина линий компенсируется масштабом, чтобы сетка оставалась тонкой.
// 
// Автор: Likus
// 14.11.2026
// ============================================================================

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace tdg_dash_studio.Views.Components
{
    /// <summary>
    /// Сетка с мелкими и крупными линиями.
    /// </summary>
    public class CanvasGrid : Control
    {
        public static readonly StyledProperty<double> StepProperty =
            AvaloniaProperty.Register<CanvasGrid, double>(nameof(Step), 20);

        public static readonly StyledProperty<double> ScaleProperty =
            AvaloniaProperty.Register<CanvasGrid, double>(nameof(Scale), 1.0);

        private static readonly IBrush MinorBrush = new SolidColorBrush(Color.Parse("#16FFFFFF"));
        private static readonly IBrush MajorBrush = new SolidColorBrush(Color.Parse("#33FFFFFF"));

        static CanvasGrid()
        {
            AffectsRender<CanvasGrid>(StepProperty, ScaleProperty);
        }

        /// <summary>
        /// Шаг мелкой сетки в координатах холста.
        /// </summary>
        public double Step
        {
            get => GetValue(StepProperty);
            set => SetValue(StepProperty, value);
        }

        /// <summary>
        /// Текущий масштаб холста: нужен для постоянной толщины линий.
        /// </summary>
        public double Scale
        {
            get => GetValue(ScaleProperty);
            set => SetValue(ScaleProperty, value);
        }

        /// <inheritdoc />
        public override void Render(DrawingContext context)
        {
            double width = Bounds.Width;
            double height = Bounds.Height;

            if (width <= 0 || height <= 0)
                return;

            double step = Step > 0 ? Step : 20;
            double scale = Scale > 0 ? Scale : 1.0;

            // При сильном уменьшении мелкая сетка сливается в кашу:
            // прореживаем линии, чтобы они не были чаще ~6 экранных пикселей.
            while (step * scale < 6)
                step *= 5;

            double majorStep = step * 5;

            // Линия толщиной 1 экранный пиксель при любом масштабе.
            double thickness = Math.Max(0.02, 1.0 / scale);
            var minorPen = new Pen(MinorBrush, thickness);
            var majorPen = new Pen(MajorBrush, thickness);

            for (double x = step; x < width; x += step)
            {
                var pen = IsMajor(x, majorStep) ? majorPen : minorPen;
                context.DrawLine(pen, new Point(x, 0), new Point(x, height));
            }

            for (double y = step; y < height; y += step)
            {
                var pen = IsMajor(y, majorStep) ? majorPen : minorPen;
                context.DrawLine(pen, new Point(0, y), new Point(width, y));
            }
        }

        private static bool IsMajor(double value, double majorStep) =>
            Math.Abs(value % majorStep) < 0.001;
    }
}
