// ============================================================================
// BarTPreviewService.cs
// ============================================================================
// Вычисляет положение картинки BAR_T для предпросмотра в редакторе.
// 
// Автор: Likus
// 07.11.2026
// ============================================================================

using System;
using tdg_dash_studio.Models;

namespace tdg_dash_studio.Services
{
    /// <summary>
    /// Предпросмотр положения картинки BAR_T.
    /// </summary>
    public static class BarTPreviewService
    {
        /// <summary>
        /// Возвращает прогресс движения от 0 до 1 по тестовому входу.
        /// </summary>
        public static double GetProgress(BarTElement element)
        {
            double range = element.LastInput - element.FirstInput;
            if (Math.Abs(range) < 1e-9)
                return 0;

            double progress = (element.PreviewInput - element.FirstInput) / range;
            return Math.Clamp(progress, 0.0, 1.0);
        }
    }
}
