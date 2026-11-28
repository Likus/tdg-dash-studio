// ============================================================================
// ColorTests
// ============================================================================
// Общая палитра: нормализация HEX, событие изменения цвета и счётчик
// использования. Правка цвета должна менять все элементы сразу.
//
// Автор: Likus
// 28.11.2026
// ============================================================================

using tdg_dash_studio.Models;
using tdg_dash_studio.Services;

internal static partial class Program
{
    private static void TestColors()
    {
        Check("цвет: нормализация RRGGBB",
            ColorHexService.TryNormalize("ff0000", out string shortHex) &&
            shortHex == "#FF0000");

        Check("цвет: нормализация AARRGGBB",
            ColorHexService.TryNormalize("#80ff0000", out string alphaHex) &&
            alphaHex == "#80FF0000");

        Check("цвет: короткая запись отклоняется",
            !ColorHexService.TryNormalize("#FFF", out _));

        Check("цвет: не-HEX отклоняется",
            !ColorHexService.TryNormalize("#GG0000", out _));

        Check("цвет: пустое значение отклоняется",
            !ColorHexService.TryNormalize("  ", out _));

        var library = new AssetLibrary();
        var red = new ColorAsset { Name = "Красный", Hex = "#FF0000" };

        library.AddColor(red);

        bool colorChanged = false;
        library.ColorChanged += (_, _) => colorChanged = true;

        red.Hex = "#00FF00";

        Check("цвет: изменение HEX вызывает перерисовку", colorChanged);

        var rectangle = new RectangleElement
        {
            ColorAssetId = red.Id,
            SecondaryColorAssetId = red.Id
        };

        var text = new TextElement { ColorAssetId = red.Id };

        var other = new RectangleElement { ColorAssetId = "other" };

        Check("цвет: счётчик считает элементы",
            library.CountUsage(red.Id, new Element[] { rectangle, text, other }) == 2);

        Check("цвет: используемый ассет",
            library.IsAssetUsed(red.Id, new Element[] { rectangle }));

        Check("цвет: неиспользуемый ассет",
            !library.IsAssetUsed(red.Id, new Element[] { other }));
    }
}
