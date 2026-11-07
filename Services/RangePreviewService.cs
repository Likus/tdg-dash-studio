// ============================================================================
// RangePreviewService.cs
// ============================================================================
// Вычисляет прогресс по тестовому входу для баров с диапазоном.
// 
// Автор: Likus
// 07.11.2026
// ============================================================================

using System;
using tdg_dash_studio.Models;

namespace tdg_dash_studio.Services
{
    /// <summary>
    /// Предпросмотр положения или заполнения по диапазону входа.
    /// </summary>
    public static class RangePreviewService
    {
        /// <summary>
        /// Возвращает прогресс от 0 до 1 по тестовому входу.
        /// </summary>
        public static double GetProgress(IRangeInput element, double previewInput)
        {
            double range = element.LastInput - element.FirstInput;
            if (Math.Abs(range) < 1e-9)
                return 0;

            double progress = (previewInput - element.FirstInput) / range;
            return Math.Clamp(progress, 0.0, 1.0);
        }

        /// <summary>
        /// Возвращает прогресс BAR_T по его тестовому входу.
        /// </summary>
        public static double GetProgress(BarTElement element) =>
            GetProgress(element, element.PreviewInput);

        /// <summary>
        /// Возвращает прогресс BAR_L по его тестовому входу.
        /// </summary>
        public static double GetProgress(BarLElement element) =>
            GetProgress(element, element.PreviewInput);

        /// <summary>
        /// Возвращает прогресс BAR_S по его тестовому входу.
        /// </summary>
        public static double GetProgress(BarSElement element) =>
            GetProgress(element, element.PreviewInput);
    }
}
