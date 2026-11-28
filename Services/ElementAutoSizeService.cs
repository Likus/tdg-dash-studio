// ============================================================================
// ElementAutoSizeService.cs
// ============================================================================
// Пересчитывает размеры автоматически растягиваемых элементов TEXT и DIGT
// по тексту, шрифту и размеру шрифта.
// 
// Автор: Likus
// 28.11.2026
// ============================================================================

using System.Collections.Generic;
using tdg_dash_studio.Models;

namespace tdg_dash_studio.Services
{
    /// <summary>
    /// Автоматический размер TEXT и DIGT.
    /// </summary>
    public static class ElementAutoSizeService
    {
        /// <summary>
        /// Пересчитывает размеры всех подходящих элементов.
        /// </summary>
        public static void Fit(
            IEnumerable<Element> elements,
            AssetLibrary assets)
        {
            foreach (var element in elements)
                Fit(element, assets);
        }

        /// <summary>
        /// Пересчитывает размер одного элемента.
        /// </summary>
        public static void Fit(Element element, AssetLibrary assets)
        {
            if (element is TextElement text)
            {
                var font = assets.FindFontById(text.FontAssetId);
                var size = TextMeasureService.Measure(
                    text.Text,
                    font,
                    text.FontSize);

                text.Width = size.Width;
                text.Height = size.Height;
                return;
            }

            if (element is DigitElement digit)
            {
                var font = assets.FindFontById(digit.FontAssetId);
                var preview = DigitPreviewService.Format(digit);
                var size = TextMeasureService.Measure(
                    preview,
                    font,
                    digit.FontSize);

                digit.Width = size.Width;
                digit.Height = size.Height;
            }
        }
    }
}
