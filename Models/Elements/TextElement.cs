// ============================================================================
// TextElement.cs
// ============================================================================
// Статичная строка текста.
// 
// Автор: Likus
// 26.11.2026
// ============================================================================

namespace tdg_dash_studio.Models
{
    /// <summary>
    /// Текстовый элемент.
    /// </summary>
    public sealed class TextElement : Element, IRotatable, IAlignedElement, IColorAssetElement, IFontAssetElement, IAutoSizedElement
    {
        private string _text = "";
        private string _fontAssetId = "";
        private string _colorAssetId = "";
        private double _fontSize = 30;
        private TextAlignment _alignment = TextAlignment.Left;
        private double _rotation;

        /// <inheritdoc />
        public override ElementType Type => ElementType.Text;

        /// <inheritdoc />
        public override ElementAnchor Anchor => ElementAnchor.AlignmentEdge;

        /// <summary>
        /// Угол поворота в градусах. В scr.txt не экспортируется:
        /// при ненулевом угле текст запекается в PNG.
        /// </summary>
        public double Rotation
        {
            get => _rotation;
            set => SetProperty(ref _rotation, RoundPixel(value));
        }

        /// <summary>
        /// Текстовое содержимое.
        /// </summary>
        public string Text
        {
            get => _text;
            set => SetProperty(ref _text, value);
        }

        /// <summary>
        /// Стабильный ID шрифта из библиотеки.
        /// </summary>
        public string FontAssetId
        {
            get => _fontAssetId;
            set => SetProperty(ref _fontAssetId, value);
        }

        /// <summary>
        /// Стабильный ID цвета текста.
        /// </summary>
        public string ColorAssetId
        {
            get => _colorAssetId;
            set => SetProperty(ref _colorAssetId, value);
        }

        /// <summary>
        /// Размер шрифта в редакторе.
        /// </summary>
        public double FontSize
        {
            get => _fontSize;
            set => SetProperty(ref _fontSize, value);
        }

        /// <summary>
        /// Выравнивание текста.
        /// </summary>
        public TextAlignment Alignment
        {
            get => _alignment;
            set => SetProperty(ref _alignment, value);
        }
    }
}
