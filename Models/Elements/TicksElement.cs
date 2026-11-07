// ============================================================================
// TicksElement.cs
// ============================================================================
// Шкала с делениями.
// 
// Автор: Likus
// 07.11.2026
// ============================================================================

namespace tdg_dash_studio.Models
{
    /// <summary>
    /// Шкала TICKS.
    /// </summary>
    public sealed class TicksElement : Element, IImageAssetElement, IColorAssetElement
    {
        private double _yc = 200;
        private double _firstValue = -120;
        private double _lastValue = 120;
        private int _divider = 2;
        private string _imageAssetId = "";
        private string _colorAssetId = "";
        private bool _reColor = true;
        private BarType _scaleType = BarType.Circular;
        private double _imageWidth;
        private double _imageHeight;

        /// <inheritdoc />
        public override ElementType Type => ElementType.Ticks;

        /// <inheritdoc />
        public override ElementAnchor Anchor => ElementAnchor.Center;

        /// <summary>
        /// Радиус от центра шкалы.
        /// </summary>
        public double Yc
        {
            get => _yc;
            set => SetProperty(ref _yc, value);
        }

        /// <summary>
        /// Начальное значение шкалы.
        /// </summary>
        public double FirstValue
        {
            get => _firstValue;
            set => SetProperty(ref _firstValue, value);
        }

        /// <summary>
        /// Конечное значение шкалы.
        /// </summary>
        public double LastValue
        {
            get => _lastValue;
            set => SetProperty(ref _lastValue, value);
        }

        /// <summary>
        /// Количество делений.
        /// </summary>
        public int Divider
        {
            get => _divider;
            set => SetProperty(ref _divider, value);
        }

        /// <summary>
        /// Стабильный ID изображения деления.
        /// </summary>
        public string ImageAssetId
        {
            get => _imageAssetId;
            set => SetProperty(ref _imageAssetId, value);
        }

        /// <summary>
        /// Стабильный ID цвета.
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

        /// <summary>
        /// Тип шкалы.
        /// </summary>
        public BarType ScaleType
        {
            get => _scaleType;
            set => SetProperty(ref _scaleType, value);
        }

        /// <summary>
        /// Ширина изображения деления. Нативно не экспортируется,
        /// нужна для габаритов и отрисовки в редакторе.
        /// </summary>
        public double ImageWidth
        {
            get => _imageWidth;
            set => SetProperty(ref _imageWidth, value);
        }

        /// <summary>
        /// Высота изображения деления. Нативно не экспортируется,
        /// нужна для габаритов и отрисовки в редакторе.
        /// </summary>
        public double ImageHeight
        {
            get => _imageHeight;
            set => SetProperty(ref _imageHeight, value);
        }
    }
}
