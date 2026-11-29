// ============================================================================
// BarTTests
// ============================================================================
// BAR_T: маркер должен проходить диапазон от края до края.
//
// Автор: Likus
// 26.11.2026
// ============================================================================

using System;
using tdg_dash_studio.Models;

internal static partial class Program
{
    private static void TestBarTTravel()
    {
        var horizontal = new BarTElement
        {
            X = 10,
            Y = 20,
            Orientation = BarOrientation.Horizontal,
            Range = 100,
            ImageWidth = 40,
            ImageHeight = 20
        };

        horizontal.UpdateBounds();

        Check("BAR_T H: ширина элемента",
            SameNumber(horizontal.Width, 140));

        var horizontalBounds = ElementGeometry.GetBounds(horizontal);

        var (left0, _) = horizontal.GetImageTopLeft(0);
        var (left1, _) = horizontal.GetImageTopLeft(1);

        Check("BAR_T H: рамка шире хода",
            SameNumber(horizontalBounds.X, horizontal.X - horizontal.ImageWidth / 2.0));
        Check("BAR_T H: старт у левого края рамки",
            SameNumber(left0, horizontalBounds.X));
        Check("BAR_T H: максимум у правого края рамки",
            SameNumber(left1 + horizontal.ImageWidth,
                horizontalBounds.X + horizontalBounds.Width));

        var vertical = new BarTElement
        {
            X = 30,
            Y = 40,
            Orientation = BarOrientation.Vertical,
            Range = 100,
            ImageWidth = 40,
            ImageHeight = 20
        };

        vertical.UpdateBounds();

        var verticalBounds = ElementGeometry.GetBounds(vertical);

        var (_, top0) = vertical.GetImageTopLeft(0);
        var (_, top1) = vertical.GetImageTopLeft(1);

        Check("BAR_T V: рамка выше хода",
            SameNumber(verticalBounds.Y, vertical.Y - vertical.ImageHeight / 2.0));
        Check("BAR_T V: старт у верхнего края рамки",
            SameNumber(top0, verticalBounds.Y));
        Check("BAR_T V: максимум у нижнего края рамки",
            SameNumber(top1 + vertical.ImageHeight,
                verticalBounds.Y + verticalBounds.Height));

        var clamped = horizontal.GetImageTopLeft(2);
        Check("BAR_T: прогресс ограничен",
            SameNumber(clamped.Left, left1));
    }

    private static bool SameNumber(double left, double right) =>
        Math.Abs(left - right) < 0.001;
}
