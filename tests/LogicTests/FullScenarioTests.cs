// ============================================================================
// FullScenarioTests
// ============================================================================
// Полный сценарий без UI: импорт scr.txt → правка проекта → сохранение
// .tdgds → повторное открытие → экспорт нативного пакета.
//
// Автор: Likus
// 28.11.2026
// ============================================================================

using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using tdg_dash_studio;
using tdg_dash_studio.Models;
using tdg_dash_studio.Models.Logic;
using tdg_dash_studio.Services;
using tdg_dash_studio.Services.Export;
using tdg_dash_studio.Services.Import;

internal static partial class Program
{
    private static void TestFullScenario()
    {
        string root = CreateTempDirectory();

        try
        {
            string systemDirectory = Path.Combine(root, "System");
            Directory.CreateDirectory(systemDirectory);

            string scrPath = Path.Combine(systemDirectory, "scr.txt");
            File.WriteAllText(scrPath, """
                //Ver.7;
                COLOR_PALETTE.1=#FF3366CC;
                RECTANGLE=COLOUR1:1|PAGE:1|X:100|Y:100|W:200|H:100;
                GREND;
                CHECK_BIT.1=INPUT:ADC.1|BIT:3;
                END;
                """);

            File.WriteAllBytes(
                Path.Combine(systemDirectory, "logo.png"),
                Convert.FromBase64String(
                    "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+/p9sAAAAASUVORK5CYII="));

            var import = new ScrImportService().ImportFile(
                scrPath,
                systemDirectory);

            Check("сценарий: импорт элемента", import.Elements.Count == 1);
            Check("сценарий: импорт без ошибок", !import.HasErrors);

            var editor = new EditorState();
            var assets = new AssetLibrary();
            var logic = new LogicState();
            var storage = new ProjectStorage(root);
            storage.InitializeWorkDirectory();

            ProjectDocument Snapshot() => new()
            {
                Metadata = new ProjectMetadata
                {
                    Format = AppInfo.FormatId,
                    Version = AppInfo.FormatVersion,
                    TotalPages = 10
                },
                Canvas = new CanvasSettings { Width = 1024, Height = 600 },
                Splash = import.SplashRelativePath is { Length: > 0 }
                    ? new ProjectSplash
                    {
                        FileName = import.SplashFileName,
                        RelativePath = import.SplashRelativePath
                    }
                    : null,
                Assets = new ProjectAssets
                {
                    Images = new ObservableCollection<ImageAsset>(assets.Images),
                    Colors = new ObservableCollection<ColorAsset>(assets.Colors),
                    Fonts = new ObservableCollection<FontAsset>(assets.Fonts)
                },
                Elements = editor.Elements.ToList(),
                Logic = logic.ToDocument()
            };

            IReadOnlyList<ScrDiagnostic> diagnostics =
                new ScrProjectImporter().Apply(
                    import,
                    systemDirectory,
                    editor,
                    assets,
                    logic,
                    storage,
                    Snapshot);

            Check("сценарий: элемент в проекте", editor.Elements.Count == 1);
            Check("сценарий: цвет в библиотеке", assets.Colors.Count == 1);
            Check("сценарий: без проблем ресурсов", diagnostics.Count == 0);
            Check("сценарий: заставка найдена при импорте",
                import.SplashRelativePath is { Length: > 0 } &&
                File.Exists(storage.GetWorkPath(import.SplashRelativePath)));

            string projectPath = Path.Combine(root, "scenario.tdgds");
            storage.SaveProjectJson(Snapshot());
            storage.SaveToFile(projectPath);

            var loaded = new ProjectStorage(root).LoadFromFile(projectPath);
            Check("сценарий: проект открыт",
                loaded.Document.Elements?.Count == 1);
            Check("сценарий: версия формата актуальна",
                loaded.Document.Metadata?.Version == AppInfo.FormatVersion);
            Check("сценарий: логика сохранена",
                loaded.Document.Logic?.Nodes.Count > 0);
            Check("сценарий: заставка сохранена",
                loaded.Document.Splash?.RelativePath is { Length: > 0 } &&
                File.Exists(storage.GetWorkPath(
                    loaded.Document.Splash.RelativePath)));

            string exportDirectory = Path.Combine(root, "export");
            string splashPath = storage.GetWorkPath(
                loaded.Document.Splash!.RelativePath!);

            ExportResult export = new ScrExportService().Export(
                exportDirectory,
                loaded.Document.Elements!,
                assets,
                LogicTextGenerator.Generate(logic),
                splashPath);

            Check("сценарий: экспорт удался", export.Succeeded);

            string exported = File.ReadAllText(export.ScrPath!);

            Check("сценарий: COLOR_PALETTE",
                exported.Contains("COLOR_PALETTE.1="));
            Check("сценарий: RECTANGLE",
                exported.Contains("RECTANGLE="));
            Check("сценарий: CHECK_BIT",
                exported.Contains("CHECK_BIT.1="));
            Check("сценарий: заставка в пакете",
                File.Exists(Path.Combine(
                    exportDirectory,
                    "System",
                    "logo.png")));
        }
        finally
        {
            DeleteTempDirectory(root);
        }
    }
}
