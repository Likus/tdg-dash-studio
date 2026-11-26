// ============================================================================
// AssetReferenceService.cs
// ============================================================================
// Проверка ссылок элементов на ресурсы проекта: отсутствие в библиотеке
// и пропавшие файлы изображений/шрифтов.
//
// Автор: Likus
// 26.11.2026
// ============================================================================

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using tdg_dash_studio.Models;

namespace tdg_dash_studio.Services
{
    /// <summary>
    /// Тип ресурса, на который ссылается элемент.
    /// </summary>
    public enum AssetKind
    {
        Image,
        Color,
        Font
    }

    /// <summary>
    /// Ссылка элемента на ресурс.
    /// </summary>
    public readonly record struct AssetReference(string AssetId, AssetKind Kind);

    /// <summary>
    /// Проблемная ссылка: ресурса нет в библиотеке или пропал его файл.
    /// </summary>
    public sealed class BrokenAssetReference
    {
        public BrokenAssetReference(
            Element element,
            AssetKind kind,
            string assetId,
            string problem)
        {
            Element = element;
            Kind = kind;
            AssetId = assetId;
            Problem = problem;
        }

        /// <summary>Элемент, который ссылается на ресурс.</summary>
        public Element Element { get; }

        /// <summary>Тип ресурса.</summary>
        public AssetKind Kind { get; }

        /// <summary>Идентификатор ресурса.</summary>
        public string AssetId { get; }

        /// <summary>Что именно не так.</summary>
        public string Problem { get; }
    }

    /// <summary>
    /// Собирает и проверяет ссылки элементов на ресурсы.
    /// </summary>
    public static class AssetReferenceService
    {
        /// <summary>
        /// Все ссылки элемента на ресурсы. Пустые идентификаторы — тоже ссылки:
        /// проверка сама решает, считать ли их проблемой.
        /// </summary>
        public static IEnumerable<AssetReference> GetReferences(Element element)
        {
            switch (element)
            {
                case RectangleElement rectangle:
                    yield return new AssetReference(rectangle.ColorAssetId, AssetKind.Color);
                    yield return new AssetReference(rectangle.SecondaryColorAssetId, AssetKind.Color);
                    break;

                case ImageElement image:
                    yield return new AssetReference(image.ImageAssetId, AssetKind.Image);
                    break;

                case PictogramElement pictogram:
                    yield return new AssetReference(pictogram.ImageAssetId, AssetKind.Image);
                    yield return new AssetReference(pictogram.ColorAssetId, AssetKind.Color);
                    break;

                case TextElement text:
                    yield return new AssetReference(text.FontAssetId, AssetKind.Font);
                    yield return new AssetReference(text.ColorAssetId, AssetKind.Color);
                    break;

                case ArrowElement arrow:
                    yield return new AssetReference(arrow.ImageAssetId, AssetKind.Image);
                    break;

                case BarTElement barT:
                    yield return new AssetReference(barT.ImageAssetId, AssetKind.Image);
                    yield return new AssetReference(barT.ColorAssetId, AssetKind.Color);
                    break;

                case BarLElement barL:
                    yield return new AssetReference(barL.Image1AssetId, AssetKind.Image);
                    yield return new AssetReference(barL.Image2AssetId, AssetKind.Image);
                    break;

                case BarSElement barS:
                    yield return new AssetReference(barS.Color1AssetId, AssetKind.Color);
                    yield return new AssetReference(barS.Color2AssetId, AssetKind.Color);
                    break;

                case DigitElement digit:
                    yield return new AssetReference(digit.FontAssetId, AssetKind.Font);
                    yield return new AssetReference(digit.ColorAssetId, AssetKind.Color);
                    break;

                case TicksElement ticks:
                    yield return new AssetReference(ticks.ImageAssetId, AssetKind.Image);
                    yield return new AssetReference(ticks.ColorAssetId, AssetKind.Color);
                    break;
            }
        }

        /// <summary>
        /// Обновляет признак битых ссылок у всех элементов.
        /// </summary>
        public static void UpdateFlags(
            AssetLibrary assets,
            IEnumerable<Element> elements)
        {
            foreach (var element in elements)
                UpdateFlag(assets, element);
        }

        /// <summary>
        /// Обновляет признак битых ссылок у одного элемента.
        /// </summary>
        public static void UpdateFlag(AssetLibrary assets, Element element)
        {
            bool hasProblems = GetReferences(element)
                .Any(reference => TryDescribeProblem(
                    assets,
                    reference,
                    out _));

            element.HasBrokenAssets = hasProblems;
        }

        /// <summary>
        /// Возвращает все проблемные ссылки проекта.
        /// </summary>
        public static IReadOnlyList<BrokenAssetReference> FindBroken(
            AssetLibrary assets,
            IEnumerable<Element> elements)
        {
            var result = new List<BrokenAssetReference>();

            foreach (var element in elements)
            {
                foreach (var reference in GetReferences(element))
                {
                    if (TryDescribeProblem(
                            assets,
                            reference,
                            out string problem))
                    {
                        result.Add(new BrokenAssetReference(
                            element,
                            reference.Kind,
                            reference.AssetId,
                            problem));
                    }
                }
            }

            return result;
        }

        /// <summary>
        /// Строит текстовый отчёт для диалога.
        /// </summary>
        public static string BuildReport(
            IReadOnlyList<BrokenAssetReference> problems)
        {
            if (problems.Count == 0)
                return "Все ссылки на ресурсы корректны.";

            int elementCount = problems
                .Select(problem => problem.Element)
                .Distinct()
                .Count();

            var builder = new StringBuilder();
            builder.AppendLine(
                $"Проблемных ссылок: {problems.Count}, элементов: {elementCount}.");
            builder.AppendLine();

            foreach (var group in problems.GroupBy(problem => problem.Element))
            {
                builder.AppendLine(
                    $"• {group.Key.Name} " +
                    $"(стр. {group.Key.Page}, {group.Key.Type})");

                foreach (var problem in group)
                {
                    string kind = problem.Kind switch
                    {
                        AssetKind.Image => "изображение",
                        AssetKind.Font => "шрифт",
                        _ => "цвет"
                    };

                    string asset = string.IsNullOrWhiteSpace(problem.AssetId)
                        ? "ссылка не задана"
                        : problem.AssetId;

                    builder.AppendLine($"    {kind} {asset} — {problem.Problem}");
                }
            }

            builder.AppendLine();
            builder.AppendLine(
                "Назначьте ресурс в панели свойств или удалите элемент.");

            return builder.ToString().TrimEnd();
        }

        private static bool TryDescribeProblem(
            AssetLibrary assets,
            AssetReference reference,
            out string problem)
        {
            problem = "";

            // Пустая ссылка — ресурс ещё не выбран, а не потерян.
            if (string.IsNullOrWhiteSpace(reference.AssetId))
                return false;

            switch (reference.Kind)
            {
                case AssetKind.Image:
                {
                    var asset = assets.FindImageById(reference.AssetId);

                    if (asset is null)
                    {
                        problem = "изображения нет в библиотеке";
                        return true;
                    }

                    if (!File.Exists(asset.FullPath))
                    {
                        problem = "файл изображения отсутствует";
                        return true;
                    }

                    break;
                }

                case AssetKind.Font:
                {
                    var asset = assets.FindFontById(reference.AssetId);

                    if (asset is null)
                    {
                        problem = "шрифта нет в библиотеке";
                        return true;
                    }

                    if (!File.Exists(asset.FullPath))
                    {
                        problem = "файл шрифта отсутствует";
                        return true;
                    }

                    break;
                }

                case AssetKind.Color:
                {
                    if (assets.FindColorById(reference.AssetId) is null)
                    {
                        problem = "цвета нет в библиотеке";
                        return true;
                    }

                    break;
                }
            }

            return false;
        }
    }
}
