// ============================================================================
// ProjectFileTests
// ============================================================================
// Проверки формата .tdgds: round-trip, контрольная сумма, изоляция
// битых элементов, совместимость версий и безопасное открытие.
//
// Автор: Likus
// 28.11.2026
// ============================================================================

using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using tdg_dash_studio;
using tdg_dash_studio.Models;
using tdg_dash_studio.Models.Logic;
using tdg_dash_studio.Services;

internal static partial class Program
{
    private static void TestProjectStorageRoundTrip()
    {
        string root = CreateTempDirectory();

        try
        {
            var storage = new ProjectStorage(root);
            storage.InitializeWorkDirectory();

            string fontPath = Path.Combine(root, "_work", "assets", "fonts", "demo.fon");
            Directory.CreateDirectory(Path.GetDirectoryName(fontPath)!);
            File.WriteAllText(fontPath, "font");

            var document = CreateDocument(
                AppInfo.FormatVersion,
                new RectangleElement { Name = "Rect", X = 10, Y = 20, Width = 30, Height = 40 },
                new TextElement { Name = "Text", X = 50, Y = 60, Text = "Hello", Rotation = 45 });

            storage.SaveProjectJson(document);

            storage.CalculateChecksum();
            string checksum = File.ReadAllText(
                Path.Combine(root, "_work", "checksum.sha256"));

            Check("checksum: путь с /", checksum.Contains("assets/fonts/demo.fon"));
            Check("checksum: без \\", !checksum.Contains('\\'));

            string file = Path.Combine(root, "project.tdgds");
            storage.SaveToFile(file);
            Check("архив создан", File.Exists(file));

            var reopened = new ProjectStorage(root);
            ProjectLoadResult result = reopened.LoadFromFile(file);

            Check("round-trip: контрольная сумма", result.IsChecksumValid);
            Check("round-trip: элементов 2", result.Document.Elements?.Count == 2);
            Check("round-trip: Rectangle",
                result.Document.Elements?[0] is RectangleElement);
            Check("round-trip: Text",
                result.Document.Elements?[1] is TextElement);
            Check("round-trip: текст",
                (result.Document.Elements?[1] as TextElement)?.Text == "Hello");
            Check("round-trip: поворот TEXT",
                (result.Document.Elements?[1] as TextElement)?.Rotation == 45);
            Check("round-trip: метаданные",
                result.Document.Metadata?.Format == AppInfo.FormatId);
        }
        finally
        {
            DeleteTempDirectory(root);
        }
    }

    private static void TestRecentProjects()
    {
        string root = CreateTempDirectory();

        try
        {
            string sessionPath = Path.Combine(root, "session.json");
            var service = new SessionStateService(sessionPath);
            string first = Path.Combine(root, "a.tdgds");
            string second = Path.Combine(root, "b.tdgds");

            service.SaveLastProjectPath(first);
            service.SaveLastProjectPath(second);
            service.SaveLastProjectPath(first);

            var recent = service.LoadRecentProjects();

            Check("недавние: порядок",
                recent.Count == 2 &&
                recent[0] == first &&
                recent[1] == second);

            Check("недавние: последний проект",
                service.LoadLastProjectPath() == first);

            service.SaveLastProjectPath(null);
            Check("недавние: не очищаются новым проектом",
                service.LoadRecentProjects().Count == 2 &&
                service.LoadLastProjectPath() is null);

            service.ClearRecentProjects();
            Check("недавние: очистка",
                service.LoadRecentProjects().Count == 0);
        }
        finally
        {
            DeleteTempDirectory(root);
        }
    }

    private static void TestProjectLoadIsolation()
    {
        string root = CreateTempDirectory();

        try
        {
            string file = Path.Combine(root, "broken.tdgds");
            CreateArchive(root, file, """
            {
              "Metadata": {
                "Format": "TDG_DASH_STUDIO_PROJECT",
                "Version": "1.1",
                "FutureField": 42
              },
              "Elements": [
                { "Type": 0, "Name": "Good" },
                { "Type": 999, "Name": "Broken" },
                { "Type": 3, "Name": "Text", "Text": "Hello" }
              ]
            }
            """);

            ProjectLoadResult result =
                new ProjectStorage(root).LoadFromFile(file);

            Check("битый элемент пропущен",
                result.Document.Elements?.Count == 2);
            Check("предупреждение о пропуске",
                result.Warnings.Any(item => item.Contains("пропущен")));
            Check("неизвестные поля не мешают",
                result.Document.Elements?.Count == 2);

            Check("версия 1.0 без предупреждений",
                LoadVersionWarnings(root, "1.0") == 0);
            Check("версия 1.1 без предупреждений",
                LoadVersionWarnings(root, "1.1") == 0);
            Check("версия 1.2 предупреждает",
                LoadVersionWarnings(root, "1.2") > 0);
            Check("версия 2.0 предупреждает",
                LoadVersionWarnings(root, "2.0") > 0);
            Check("старая major без миграции предупреждает",
                LoadVersionWarnings(root, "0.9") > 0);
        }
        finally
        {
            DeleteTempDirectory(root);
        }
    }

    private static void TestProjectLoadFailureKeepsWork()
    {
        string root = CreateTempDirectory();

        try
        {
            var storage = new ProjectStorage(root);
            storage.InitializeWorkDirectory();
            File.WriteAllText(
                Path.Combine(root, "_work", "marker.txt"),
                "old");
            storage.SaveProjectJson(CreateDocument(AppInfo.FormatVersion));

            string badFile = Path.Combine(root, "bad.tdgds");
            CreateArchive(root, badFile, "{ \"Metadata\": ");

            bool rejected = false;

            try
            {
                storage.LoadFromFile(badFile);
            }
            catch (InvalidDataException)
            {
                rejected = true;
            }

            Check("битый архив отклонён", rejected);
            Check("прежний _work сохранён",
                File.Exists(Path.Combine(root, "_work", "marker.txt")));
            Check("нет временных папок загрузки",
                Directory.GetDirectories(root, "_work.loading-*").Length == 0);

            string noJsonFile = Path.Combine(root, "empty.tdgds");
            CreateEmptyArchive(root, noJsonFile);

            // Архив без project.json должен отклоняться так же.
            rejected = false;

            try
            {
                storage.LoadFromFile(noJsonFile);
            }
            catch (InvalidDataException)
            {
                rejected = true;
            }

            Check("архив без project.json отклонён", rejected);
            Check("_work не тронут вторым открытием",
                File.Exists(Path.Combine(root, "_work", "marker.txt")));
        }
        finally
        {
            DeleteTempDirectory(root);
        }
    }

    private static void TestLaunchArguments()
    {
        string path = Path.GetFullPath(@"C:\Projects\Panel.tdgds");

        Check("аргументы: путь проекта",
            SingleInstanceService.ExtractProjectPath(
                new[] { @"C:\Projects\Panel.tdgds" }) == path);

        Check("аргументы: параметры пропускаются",
            SingleInstanceService.ExtractProjectPath(
                new[] { "--debug", "/x" }) is null);

        Check("аргументы: чужой файл пропускается",
            SingleInstanceService.ExtractProjectPath(
                new[] { "notes.txt" }) is null);

        Check("аргументы: кавычки",
            SingleInstanceService.ExtractProjectPath(
                new[] { "\"C:\\Projects\\Panel.tdgds\"" }) == path);

        Check("аргументы: null",
            SingleInstanceService.ExtractProjectPath(null) is null);
    }

    private static void TestAssetReferences()
    {
        var assets = new AssetLibrary();
        assets.AddColor(new ColorAsset
        {
            Id = "c1",
            Name = "Red",
            Hex = "#FF0000FF"
        });

        var rectangle = new RectangleElement
        {
            Name = "Rect",
            ColorAssetId = "c1"
        };

        AssetReferenceService.UpdateFlag(assets, rectangle);
        Check("существующий ресурс: флага нет",
            !rectangle.HasBrokenAssets);

        rectangle.SecondaryColorAssetId = "missing";
        AssetReferenceService.UpdateFlag(assets, rectangle);
        Check("битая ссылка: флаг",
            rectangle.HasBrokenAssets);

        var broken = AssetReferenceService.FindBroken(
            assets,
            new Element[] { rectangle });

        Check("битая ссылка найдена", broken.Count == 1);
        Check("тип ресурса Color", broken[0].Kind == AssetKind.Color);
        Check("отчёт содержит элемент",
            AssetReferenceService.BuildReport(broken).Contains("Rect"));

        var empty = new RectangleElement { Name = "Empty" };
        AssetReferenceService.UpdateFlag(assets, empty);
        Check("незаполненные ссылки не считаются битыми",
            !empty.HasBrokenAssets);

        var image = new ImageElement
        {
            Name = "Img",
            ImageAssetId = "nope"
        };

        AssetReferenceService.UpdateFlag(assets, image);
        Check("отсутствующее изображение",
            image.HasBrokenAssets &&
            AssetReferenceService.FindBroken(
                assets,
                new Element[] { image }).Count == 1);
    }

    private static int LoadVersionWarnings(string root, string version)
    {
        string directory = Path.Combine(
            root,
            "version-" + version.Replace('.', '-'));

        Directory.CreateDirectory(directory);
        string file = Path.Combine(directory, "project.tdgds");

        CreateArchive(directory, file, $$"""
        {
          "Metadata": {
            "Format": "TDG_DASH_STUDIO_PROJECT",
            "Version": "{{version}}"
          }
        }
        """);

        return new ProjectStorage(root).LoadFromFile(file).Warnings.Count;
    }

    private static ProjectDocument CreateDocument(
        string version,
        params Element[] elements) => new()
    {
        Metadata = new ProjectMetadata
        {
            Format = AppInfo.FormatId,
            Version = version,
            App = AppInfo.FullName,
            TotalPages = AppInfo.TotalPages
        },
        Canvas = new CanvasSettings { Width = 1024, Height = 600 },
        Assets = new ProjectAssets(),
        Elements = elements.ToList(),
        Logic = new LogicState().ToDocument()
    };

    private static void CreateArchive(
        string root,
        string file,
        string projectJson)
    {
        string source = Path.Combine(
            root,
            "source-" + Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(source);
        File.WriteAllText(Path.Combine(source, "project.json"), projectJson);

        if (File.Exists(file))
            File.Delete(file);

        ZipFile.CreateFromDirectory(source, file);
        Directory.Delete(source, true);
    }

    private static void CreateEmptyArchive(string root, string file)
    {
        string source = Path.Combine(
            root,
            "source-" + Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(source);
        File.WriteAllText(Path.Combine(source, "readme.txt"), "no project");

        if (File.Exists(file))
            File.Delete(file);

        ZipFile.CreateFromDirectory(source, file);
        Directory.Delete(source, true);
    }

    private static string CreateTempDirectory()
    {
        string path = Path.Combine(
            Path.GetTempPath(),
            "tdgds-tests-" + Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(path);
        return path;
    }

    private static void DeleteTempDirectory(string path)
    {
        try
        {
            Directory.Delete(path, true);
        }
        catch
        {
            // Уборка тестовых папок не влияет на результат.
        }
    }
}
