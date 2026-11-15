// ============================================================================
// ArrowElement.cs
// ============================================================================
// Стрелка, управляемая входным сигналом.
// 
// Автор: Likus
// 15.11.2026
// ============================================================================

namespace tdg_dash_studio.Models
{
    /// <summary>
    /// Стрелка с точкой вращения и сигнальным диапазоном углов.
    /// </summary>
    public sealed class ArrowElement : Element, IRotatable, IPivotElement, IRangeInput, IImageAssetElement
    {
        private string _imageAssetId = "";
        private double _xc;
        private double _yc;
        private double _firstAngle = -120;
        private double _lastAngle = 120;
        private double _firstInput;
        private double _lastInput = 100;
        private string _input = "";
        private double _rotation;
        private double _previewInput;
        private bool _showSignalPreview;

        /// <inheritdoc />
        public override ElementType Type => ElementType.Arrow;

        /// <inheritdoc />
        public override ElementAnchor Anchor => ElementAnchor.Pivot;

        /// <summary>
        /// Стабильный ID изображения стрелки.
        /// </summary>
        public string ImageAssetId
        {
            get => _imageAssetId;
            set => SetProperty(ref _imageAssetId, value);
        }

        /// <summary>
        /// Точка вращения внутри изображения по X.
        /// </summary>
        public double Xc
        {
            get => _xc;
            set => SetProperty(ref _xc, value);
        }

        /// <summary>
        /// Точка вращения внутри изображения по Y.
        /// </summary>
        public double Yc
        {
            get => _yc;
            set => SetProperty(ref _yc, value);
        }

        /// <summary>
        /// Начальный угол сигнального диапазона.
        /// </summary>
        public double FirstAngle
        {
            get => _firstAngle;
            set => SetProperty(ref _firstAngle, value);
        }

        /// <summary>
        /// Конечный угол сигнального диапазона.
        /// </summary>
        public double LastAngle
        {
            get => _lastAngle;
            set => SetProperty(ref _lastAngle, value);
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
        /// Базовый поворот в градусах (по часовой стрелке).
        /// В редакторе он выставляет картинку стрелки вдоль вертикальной
        /// направляющей; при экспорте запекается, чтобы PNG смотрел вверх.
        /// </summary>
        public double Rotation
        {
            get => _rotation;
            set => SetProperty(ref _rotation, RoundPixel(value));
        }

        /// <summary>
        /// Тестовый вход для предпросмотра сигнального поворота.
        /// </summary>
        public double PreviewInput
        {
            get => _previewInput;
            set => SetProperty(ref _previewInput, value);
        }

        /// <summary>
        /// Добавлять ли сигнальный поворот к предпросмотру на холсте.
        /// На экспорт не влияет: базовый поворот запекается отдельно.
        /// </summary>
        public bool ShowSignalPreview
        {
            get => _showSignalPreview;
            set => SetProperty(ref _showSignalPreview, value);
        }
    }
}
