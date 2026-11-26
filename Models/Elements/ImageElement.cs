// ============================================================================
// ImageElement.cs
// ============================================================================
// Статичное изображение без тонировки.
// 
// Автор: Likus
// 15.11.2026
// ============================================================================

namespace tdg_dash_studio.Models
{
    /// <summary>
    /// Изображение в нативном размере.
    /// </summary>
    public sealed class ImageElement : Element, IRotatable, IImageAssetElement
    {
        private string _imageAssetId = "";
        private double _rotation;
        private bool _isTemplateOverlay;
        private bool _overlayAboveAll;
        private bool _overlayHidden;

        /// <inheritdoc />
        public override ElementType Type => ElementType.Image;

        /// <summary>
        /// Стабильный ID изображения из библиотеки.
        /// </summary>
        public string ImageAssetId
        {
            get => _imageAssetId;
            set => SetProperty(ref _imageAssetId, value);
        }

        /// <summary>
        /// Угол поворота в градусах (по часовой стрелке).
        /// </summary>
        public double Rotation
        {
            get => _rotation;
            set => SetProperty(ref _rotation, RoundPixel(value));
        }

        /// <summary>
        /// Изображение используется как полупрозрачная подложка-макет
        /// и не попадает в экспорт.
        /// </summary>
        public bool IsTemplateOverlay
        {
            get => _isTemplateOverlay;
            set => SetProperty(ref _isTemplateOverlay, value);
        }

        /// <summary>
        /// Подложка рисуется поверх всех элементов, а не под ними.
        /// </summary>
        public bool OverlayAboveAll
        {
            get => _overlayAboveAll;
            set => SetProperty(ref _overlayAboveAll, value);
        }

        /// <summary>
        /// Подложка временно скрыта в редакторе. В экспорт она
        /// не попадает независимо от этого флага.
        /// </summary>
        public bool OverlayHidden
        {
            get => _overlayHidden;
            set => SetProperty(ref _overlayHidden, value);
        }
    }
}
