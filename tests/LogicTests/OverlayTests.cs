// ============================================================================
// OverlayTests
// ============================================================================
// Подложка-макет: флаги служебного изображения и JSON round-trip.
//
// Автор: Likus
// 26.11.2026
// ============================================================================

using System.Collections.Generic;
using tdg_dash_studio;
using tdg_dash_studio.Models;
using tdg_dash_studio.Models.Serialization;

internal static partial class Program
{
    private static void TestImageOverlay()
    {
        var document = new ProjectDocument
        {
            Metadata = new ProjectMetadata
            {
                Format = AppInfo.FormatId,
                Version = AppInfo.FormatVersion
            },
            Elements = new List<Element>
            {
                new ImageElement
                {
                    Name = "Подложка",
                    IsTemplateOverlay = true,
                    OverlayAboveAll = true,
                    OverlayHidden = true
                }
            }
        };

        string json = ProjectJsonSerializer.Serialize(document);
        var restored = ProjectJsonSerializer.Deserialize(json);
        var image = restored?.Elements?[0] as ImageElement;

        Check("подложка: сохраняется признак",
            image?.IsTemplateOverlay == true);
        Check("подложка: сохраняется слой",
            image?.OverlayAboveAll == true);
        Check("подложка: сохраняется скрытие",
            image?.OverlayHidden == true);
    }
}
