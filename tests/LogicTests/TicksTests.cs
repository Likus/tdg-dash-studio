// ============================================================================
// TicksTests
// ============================================================================
// Геометрия TICKS: для H/V X/Y — первое деление, для C — центр.
//
// Автор: Likus
// 29.11.2026
// ============================================================================

using System;
using tdg_dash_studio.Models;

internal static partial class Program
{
    private static void TestTicksGeometry()
    {
        var horizontal = new TicksElement
        {
            X = 174,
            Y = 22,
            Yc = 100,
            ImageWidth = 60,
            ImageHeight = 43,
            ScaleType = BarType.Horizontal
        };

        var horizontalBounds = ElementGeometry.GetBounds(horizontal);

        Check("TICKS H: левый край по X",
            SameTicks(horizontalBounds.X, 144));
        Check("TICKS H: верх по Y",
            SameTicks(horizontalBounds.Y, 22));
        Check("TICKS H: длина линии и картинки",
            SameTicks(horizontalBounds.Width, 300) &&
            SameTicks(horizontalBounds.Height, 43));

        var vertical = new TicksElement
        {
            X = 22,
            Y = 130,
            Yc = 100,
            ImageWidth = 60,
            ImageHeight = 43,
            ScaleType = BarType.Vertical
        };

        var verticalBounds = ElementGeometry.GetBounds(vertical);

        Check("TICKS V: левый край по X",
            SameTicks(verticalBounds.X, 22));
        Check("TICKS V: верх по Y",
            SameTicks(verticalBounds.Y, 108.5));
        Check("TICKS V: длина линии и картинки",
            SameTicks(verticalBounds.Width, 60) &&
            SameTicks(verticalBounds.Height, 283));

        var circular = new TicksElement
        {
            X = 512,
            Y = 305,
            Yc = 100,
            ScaleType = BarType.Circular
        };

        var circularBounds = ElementGeometry.GetBounds(circular);

        Check("TICKS C: центр остаётся центром",
            SameTicks(circularBounds.X, 411) &&
            SameTicks(circularBounds.Y, 204) &&
            SameTicks(circularBounds.Width, 202) &&
            SameTicks(circularBounds.Height, 202));

        var reverse = new TicksElement
        {
            X = 200,
            Y = 50,
            FirstValue = 100,
            LastValue = 0,
            ImageWidth = 60,
            ImageHeight = 43,
            ScaleType = BarType.Horizontal
        };

        var reverseBounds = ElementGeometry.GetBounds(reverse);

        Check("TICKS H: обратный диапазон идёт влево",
            SameTicks(reverseBounds.X, 70) &&
            SameTicks(reverseBounds.Width, 160));
    }

    private static bool SameTicks(double left, double right) =>
        Math.Abs(left - right) < 0.001;
}
