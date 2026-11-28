// ============================================================================
// CanvasRuler.cs
// ============================================================================
// Линейка вдоль края холста: деления и подписи с учётом масштаба
// и смещения. Используется для горизонтальной и вертикальной линейки.
//
// Автор: Likus
// 28.11.2026
// ============================================================================

using System;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using tdg_dash_studio.Services;

namespace tdg_dash_studio.Views.Components
{
    /// <summary>
    /// Горизонтальная или вертикальная линейка координат холста.
    /// </summary>
    public class CanvasRuler : Control
    {
        public static readonly StyledProperty<bool> IsHorizontalProperty =
            AvaloniaProperty.Register<CanvasRuler, bool>(nameof(IsHorizontal), true);

        public static readonly StyledProperty<double> ScaleProperty =
            AvaloniaProperty.Register<CanvasRuler, double>(nameof(Scale), 1.0);

        public static readonly StyledProperty<double> OffsetProperty =
            AvaloniaProperty.Register<CanvasRuler, double>(nameof(Offset), 0.0);

        public static readonly StyledProperty<double> ArtboardLengthProperty =
            AvaloniaProperty.Register<CanvasRuler, double>(nameof(ArtboardLength), 1024.0);

        private static IBrush TickBrush =>
            UiTheme.Brush("UiRulerTick", "#7F7F7F");

        private static IBrush LabelBrush =>
            UiTheme.Brush("UiRulerLabel", "#B0B0B0");

        private static readonly Typeface LabelTypeface = new(FontFamily.Default);

        private static readonly double[] Steps = { 10, 20, 25, 50, 100, 200, 250, 500, 1000 };

        static CanvasRuler()
        {
            AffectsRender<CanvasRuler>(
                IsHorizontalProperty,
                ScaleProperty,
                OffsetProperty,
                ArtboardLengthProperty);
        }

        /// <summary>
        /// true — горизонтальная линейка, false — вертикальная.
        /// </summary>
        public bool IsHorizontal
        {
            get => GetValue(IsHorizontalProperty);
            set => SetValue(IsHorizontalProperty, value);
        }

        /// <summary>
        /// Масштаб холста.
        /// </summary>
        public double Scale
        {
            get => GetValue(ScaleProperty);
            set => SetValue(ScaleProperty, value);
        }

        /// <summary>
        /// Смещение начала холста вдоль оси линейки.
        /// </summary>
        public double Offset
        {
            get => GetValue(OffsetProperty);
            set => SetValue(OffsetProperty, value);
        }

        /// <summary>
        /// Длина холста по этой оси.
        /// </summary>
        public double ArtboardLength
        {
            get => GetValue(ArtboardLengthProperty);
            set => SetValue(ArtboardLengthProperty, value);
        }

        /// <inheritdoc />
        public override void Render(DrawingContext context)
        {
            double length = IsHorizontal ? Bounds.Width : Bounds.Height;

            if (length <= 0 || ArtboardLength <= 0)
                return;

            double scale = Scale > 0 ? Scale : 1.0;
            double step = ChooseStep(scale);
            double halfStep = step / 2.0;

            var tickPen = new Pen(TickBrush, 1);

            for (double value = 0; value <= ArtboardLength + 0.001; value += step)
            {
                double position = value * scale + Offset;

                if (position < -1 || position > length + 1)
                    continue;

                DrawTick(context, tickPen, position, length);
                DrawLabel(context, value, position);
            }

            // Промежуточные деления без подписей.
            for (double value = halfStep; value <= ArtboardLength; value += step)
            {
                double position = value * scale + Offset;

                if (position < -1 || position > length + 1)
                    continue;

                DrawMinorTick(context, tickPen, position, length);
            }
        }

        /// <summary>
        /// Подбирает шаг так, чтобы подписи не наслаивались друг на друга.
        /// </summary>
        private static double ChooseStep(double scale)
        {
            foreach (double candidate in Steps)
            {
                if (candidate * scale >= 60)
                    return candidate;
            }

            return Steps[^1];
        }

        private void DrawTick(DrawingContext context, IPen pen, double position, double length)
        {
            if (IsHorizontal)
            {
                context.DrawLine(pen,
                    new Point(position, length - 7),
                    new Point(position, length));
            }
            else
            {
                context.DrawLine(pen,
                    new Point(length - 7, position),
                    new Point(length, position));
            }
        }

        private void DrawMinorTick(DrawingContext context, IPen pen, double position, double length)
        {
            if (IsHorizontal)
            {
                context.DrawLine(pen,
                    new Point(position, length - 3),
                    new Point(position, length));
            }
            else
            {
                context.DrawLine(pen,
                    new Point(length - 3, position),
                    new Point(length, position));
            }
        }

        private void DrawLabel(DrawingContext context, double value, double position)
        {
            var text = new FormattedText(
                value.ToString("0", CultureInfo.InvariantCulture),
                CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight,
                LabelTypeface,
                9,
                LabelBrush);

            if (IsHorizontal)
            {
                double x = Math.Clamp(position + 2, 0, Bounds.Width - text.Width - 1);
                context.DrawText(text, new Point(x, 1));
            }
            else
            {
                double y = Math.Clamp(position + 1, 0, Bounds.Height - text.Height - 1);
                context.DrawText(text, new Point(2, y));
            }
        }
    }
}
