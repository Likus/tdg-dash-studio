// ============================================================================
// BarTElement.cs
// ============================================================================
// Горизонтальный или вертикальный бар с перемещаемой картинкой.
// 
// Автор: Likus
// 15.11.2026
// ============================================================================

using System;

namespace tdg_dash_studio.Models
{
    /// <summary>
    /// Бар BAR_T: картинка перемещается вдоль диапазона по горизонтали
    /// или вертикали и может перекрашиваться как пиктограмма.
    /// </summary>
    public sealed class BarTElement : Element, IRangeInput, IImageAssetElement, IColorAssetElement
    {
        private string _imageAssetId = "";
        private BarOrientation _orientation = BarOrientation.Horizontal;
        private double _range = 300;
        private string _colorAssetId = "";
        private bool _reColor = true;
        private double _firstInput;
        private double _lastInput = 100;
        private string _input = "";
        private double _previewInput;
        private double _imageWidth;
        private double _imageHeight;
        private double _imageRotation;

        /// <inheritdoc />
        public override ElementType Type => ElementType.BarT;

        /// <summary>
        /// Стабильный ID изображения.
        /// </summary>
        public string ImageAssetId
        {
            get => _imageAssetId;
            set => SetProperty(ref _imageAssetId, value);
        }

        /// <summary>
        /// Ориентация бара.
        /// </summary>
        public BarOrientation Orientation
        {
            get => _orientation;
            set
            {
                if (SetProperty(ref _orientation, value))
                    UpdateBounds();
            }
        }

        /// <summary>
        /// Диапазон перемещения картинки вдоль выбранной оси.
        /// Нативно экспортируется как поле W.
        /// </summary>
        public double Range
        {
            get => _range;
            set
            {
                if (SetProperty(ref _range, value))
                    UpdateBounds();
            }
        }

        /// <summary>
        /// Стабильный ID цвета тонировки.
        /// </summary>
        public string ColorAssetId
        {
            get => _colorAssetId;
            set => SetProperty(ref _colorAssetId, value);
        }

        /// <summary>
        /// Применять ли тонировку изображения.
        /// </summary>
        public bool ReColor
        {
            get => _reColor;
            set => SetProperty(ref _reColor, value);
        }

        /// <inheritdoc />
        public double FirstInput
        {
            get => _firstInput;
            set => SetProperty(ref _firstInput, value);
        }

        /// <inheritdoc />
        public double LastInput
        {
            get => _lastInput;
            set => SetProperty(ref _lastInput, value);
        }

        /// <inheritdoc />
        public string Input
        {
            get => _input;
            set => SetProperty(ref _input, value);
        }

        /// <summary>
        /// Тестовый вход для предпросмотра положения картинки.
        /// </summary>
        public double PreviewInput
        {
            get => _previewInput;
            set => SetProperty(ref _previewInput, value);
        }

        /// <summary>
        /// Ширина картинки в редакторе. При экспорте запекается в PNG.
        /// </summary>
        public double ImageWidth
        {
            get => _imageWidth;
            set
            {
                if (SetProperty(ref _imageWidth, value))
                    UpdateBounds();
            }
        }

        /// <summary>
        /// Высота картинки в редакторе. При экспорте запекается в PNG.
        /// </summary>
        public double ImageHeight
        {
            get => _imageHeight;
            set
            {
                if (SetProperty(ref _imageHeight, value))
                    UpdateBounds();
            }
        }

        /// <summary>
        /// Поворот картинки в градусах (по часовой стрелке).
        /// При экспорте запекается в PNG.
        /// </summary>
        public double ImageRotation
        {
            get => _imageRotation;
            set
            {
                if (SetProperty(ref _imageRotation, RoundPixel(value)))
                    UpdateBounds();
            }
        }

        /// <summary>
        /// Габариты картинки после поворота.
        /// </summary>
        public (double Width, double Height) GetImageBounds()
        {
            if (ImageWidth <= 0 || ImageHeight <= 0)
                return (0, 0);

            double radians = ImageRotation % 360.0 * Math.PI / 180.0;
            double cos = Math.Abs(Math.Cos(radians));
            double sin = Math.Abs(Math.Sin(radians));

            // Небольшая поправка на погрешность синуса/косинуса:
            // иначе ровно целый габарит превращается в +1 пиксель.
            const double epsilon = 1e-9;

            return (
                Math.Ceiling(ImageWidth * cos + ImageHeight * sin - epsilon),
                Math.Ceiling(ImageWidth * sin + ImageHeight * cos - epsilon));
        }

        /// <summary>
        /// Левый верхний угол картинки-маркера для прогресса 0..1.
        /// Вдоль оси центр картинки стоит в точке значения, поперёк —
        /// по центру элемента с учётом поворота.
        /// </summary>
        public (double Left, double Top) GetImageTopLeft(double progress)
        {
            double range = Math.Max(0, Range);
            double travel = Math.Clamp(progress, 0.0, 1.0) * range;

            var (boundsWidth, boundsHeight) = GetImageBounds();
            if (boundsWidth <= 0 || boundsHeight <= 0)
            {
                boundsWidth = ImageWidth;
                boundsHeight = ImageHeight;
            }

            double offsetX = (boundsWidth - ImageWidth) / 2.0;
            double offsetY = (boundsHeight - ImageHeight) / 2.0;

            return (
                X + (Orientation == BarOrientation.Horizontal
                    ? travel - ImageWidth / 2.0
                    : offsetX),
                Y + (Orientation == BarOrientation.Vertical
                    ? travel - ImageHeight / 2.0
                    : offsetY));
        }

        /// <summary>
        /// Пересчитывает габариты элемента по картинке и диапазону.
        /// </summary>
        public void UpdateBounds()
        {
            var (imageWidth, imageHeight) = GetImageBounds();
            if (imageWidth <= 0 || imageHeight <= 0)
                return;

            double range = Math.Max(0, Range);

            Width = imageWidth +
                    (Orientation == BarOrientation.Horizontal ? range : 0);
            Height = imageHeight +
                     (Orientation == BarOrientation.Vertical ? range : 0);
        }
    }
}
