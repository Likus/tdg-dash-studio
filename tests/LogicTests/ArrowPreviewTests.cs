// ============================================================================
// ArrowPreviewTests
// ============================================================================
// Сигнальный поворот ARROW: базовый угол плюс угол по тестовому входу.
//
// Автор: Likus
// 28.11.2026
// ============================================================================

using System;
using tdg_dash_studio.Models;
using tdg_dash_studio.Services;

internal static partial class Program
{
    private static void TestArrowPreview()
    {
        var arrow = new ArrowElement
        {
            Rotation = 10,
            FirstAngle = -30,
            LastAngle = 30,
            FirstInput = 0,
            LastInput = 100,
            PreviewInput = 50,
            ShowSignalPreview = false
        };

        Check("стрелка: без предпросмотра только база",
            SameAngle(ArrowPreviewService.GetDisplayAngle(arrow), 10));

        arrow.PreviewInput = 100;
        Check("стрелка: предпросмотр включает поворот без галочки",
            SameAngle(ArrowPreviewService.GetDisplayAngle(arrow, true), 40));
        Check("стрелка: без принудительного предпросмотра база",
            SameAngle(ArrowPreviewService.GetDisplayAngle(arrow), 10));

        arrow.PreviewInput = 50;
        arrow.ShowSignalPreview = true;
        Check("стрелка: середина диапазона",
            SameAngle(ArrowPreviewService.GetDisplayAngle(arrow), 10));

        arrow.PreviewInput = 100;
        Check("стрелка: конец диапазона",
            SameAngle(ArrowPreviewService.GetDisplayAngle(arrow), 40));

        arrow.PreviewInput = 0;
        Check("стрелка: начало диапазона",
            SameAngle(ArrowPreviewService.GetDisplayAngle(arrow), -20));

        arrow.PreviewInput = 150;
        Check("стрелка: вход ограничен диапазоном",
            SameAngle(ArrowPreviewService.GetDisplayAngle(arrow), 40));
    }

    private static bool SameAngle(double left, double right) =>
        Math.Abs(left - right) < 0.001;
}
