// ============================================================================
// ElementInterfaces.cs
// ============================================================================
// Интерфейсы возможностей элементов.
// 
// Автор: Likus
// 05.11.2026
// ============================================================================

namespace tdg_dash_studio.Models
{
    /// <summary>
    /// Элемент, размеры которого вычисляются автоматически.
    /// </summary>
    public interface IAutoSizedElement
    {
    }

    /// <summary>
    /// Элемент с выравниванием текста.
    /// </summary>
    public interface IAlignedElement
    {
        TextAlignment Alignment { get; set; }
    }

    /// <summary>
    /// Элемент, у которого X/Y — точка вращения внутри изображения.
    /// </summary>
    public interface IPivotElement
    {
        double Xc { get; set; }
        double Yc { get; set; }
    }

    /// <summary>
    /// Элемент, который ссылается на цвет из библиотеки.
    /// </summary>
    public interface IColorAssetElement
    {
        string ColorAssetId { get; set; }
    }

    /// <summary>
    /// Элемент, который ссылается на изображение из библиотеки.
    /// </summary>
    public interface IImageAssetElement
    {
        string ImageAssetId { get; set; }
    }

    /// <summary>
    /// Элемент, который ссылается на шрифт из библиотеки.
    /// </summary>
    public interface IFontAssetElement
    {
        string FontAssetId { get; set; }
    }

    /// <summary>
    /// Элемент, управляемый входным сигналом.
    /// </summary>
    public interface ISignalInput
    {
        string Input { get; set; }
    }

    /// <summary>
    /// Элемент с диапазоном входного сигнала.
    /// </summary>
    public interface IRangeInput : ISignalInput
    {
        double FirstInput { get; set; }
        double LastInput { get; set; }
    }
}
