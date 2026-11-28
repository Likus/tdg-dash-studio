// ============================================================================
// ArrowPreviewService.cs
// ============================================================================
// Вычисляет сигнальный поворот ARROW для предпросмотра в редакторе.
// 
// Автор: Likus
// 28.11.2026
// ============================================================================

using System;
using tdg_dash_studio.Models;

namespace tdg_dash_studio.Services
{
    /// <summary>
    /// Предпросмотр угла стрелки по тестовому входному значению.
    /// </summary>
    public static class ArrowPreviewService
    {
        /// <summary>
        /// Возвращает сигнальный угол для тестового входа.
        /// Если предпросмотр выключен или диапазон некорректен — 0.
        /// </summary>
        public static double GetSignalAngle(
            ArrowElement element,
            bool forcePreview = false)
        {
            if (!element.ShowSignalPreview && !forcePreview)
                return 0;

            double range = element.LastInput - element.FirstInput;
            if (Math.Abs(range) < 1e-9)
                return element.FirstAngle;

            double t = (element.PreviewInput - element.FirstInput) / range;
            t = Math.Clamp(t, 0.0, 1.0);

            return element.FirstAngle + (element.LastAngle - element.FirstAngle) * t;
        }

        /// <summary>
        /// Полный угол картинки на холсте: базовый поворот плюс сигнальный.
        /// </summary>
        public static double GetDisplayAngle(
            ArrowElement element,
            bool forcePreview = false) =>
            element.Rotation + GetSignalAngle(element, forcePreview);
    }
}
