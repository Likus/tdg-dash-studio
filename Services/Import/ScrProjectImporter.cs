// ============================================================================
// ScrProjectImporter.cs
// ============================================================================
// Применяет результат импорта scr.txt к новому проекту:
// очищает рабочую папку, копирует ресурсы, заполняет модели и сохраняет
// project.json в _work/.
// 
// Автор: Likus
// 28.11.2026
// ============================================================================

using System;
using System.Collections.Generic;
using System.IO;
using tdg_dash_studio.Models;
using tdg_dash_studio.Models.Logic;
using tdg_dash_studio.Services;
using tdg_dash_studio.Services.Fonts;

namespace tdg_dash_studio.Services.Import
{
    /// <summary>
    /// Заполняет новый проект данными импорта.
    /// </summary>
    public sealed class ScrProjectImporter
    {
        /// <summary>
        /// Применяет импорт к чистому проекту.
        /// </summary>
        /// <returns>Предупреждения о ресурсах, которых не оказалось в System/.</returns>
        public IReadOnlyList<ScrDiagnostic> Apply(
            ScrImportResult result,
            string? systemDirectory,
            EditorState editor,
            AssetLibrary assets,
            LogicState logic,
            ProjectStorage storage,
            Func<ProjectDocument> snapshot)
        {
            if (result is null)
                throw new ArgumentNullException(nameof(result));
            if (editor is null)
                throw new ArgumentNullException(nameof(editor));
            if (assets is null)
                throw new ArgumentNullException(nameof(assets));
            if (logic is null)
                throw new ArgumentNullException(nameof(logic));
            if (storage is null)
                throw new ArgumentNullException(nameof(storage));
            if (snapshot is null)
                throw new ArgumentNullException(nameof(snapshot));

            var diagnostics = new List<ScrDiagnostic>();

            assets.ReleaseResources();
            TextBitmapCache.Clear();
            storage.ClearWorkDirectory();
            CopyResources(result, storage, systemDirectory, diagnostics);

            logic.BeginLoad();

            try
            {
                editor.Clear();
                assets.Clear();
                logic.Clear();

                foreach (var image in result.Assets.Images)
                    assets.AddImage(image);

                foreach (var color in result.Assets.Colors)
                    assets.AddColor(color);

                foreach (var font in result.Assets.Fonts)
                    assets.AddFont(font);

                foreach (var element in result.Elements)
                    editor.AddElement(element);
            }
            finally
            {
                logic.EndLoad();
            }

            ElementAutoSizeService.Fit(editor.Elements, assets);
            logic.LoadFromDocument(result.Logic, editor.Elements);

            // Сразу фиксируем импорт в _work/, чтобы он восстановился
            // при следующем запуске даже без сохранения .tdgds.
            storage.SaveProjectJson(snapshot());

            return diagnostics;
        }


        private static void CopyResources(
            ScrImportResult result,
            ProjectStorage storage,
            string? systemDirectory,
            List<ScrDiagnostic> diagnostics)
        {
            if (string.IsNullOrWhiteSpace(systemDirectory))
            {
                diagnostics.Add(new ScrDiagnostic
                {
                    Message = "Папка System не найдена: ресурсы не скопированы.",
                    IsError = false
                });
                return;
            }

            foreach (var image in result.Assets.Images)
            {
                string source = Path.Combine(systemDirectory, image.FileName);

                if (!File.Exists(source))
                {
                    diagnostics.Add(new ScrDiagnostic
                    {
                        Message = $"Изображение не найдено: {source}",
                        IsError = false
                    });
                    continue;
                }

                try
                {
                    image.RelativePath = storage.CopyImageToWork(
                        source,
                        image.FileName);
                }
                catch (Exception ex)
                {
                    diagnostics.Add(new ScrDiagnostic
                    {
                        Message = $"Не удалось скопировать изображение " +
                                  $"«{image.FileName}»: {ex.Message}",
                        IsError = false
                    });
                }
            }

            foreach (var font in result.Assets.Fonts)
            {
                string source = Path.Combine(systemDirectory, font.FileName);

                if (!File.Exists(source))
                {
                    diagnostics.Add(new ScrDiagnostic
                    {
                        Message = $"Шрифт не найден: {source}",
                        IsError = false
                    });
                    continue;
                }

                try
                {
                    font.RelativePath = storage.CopyFontToWork(
                        source,
                        font.FileName);
                }
                catch (Exception ex)
                {
                    diagnostics.Add(new ScrDiagnostic
                    {
                        Message = $"Не удалось скопировать шрифт " +
                                  $"«{font.FileName}»: {ex.Message}",
                        IsError = false
                    });
                }
            }

            string splashSource = Path.Combine(systemDirectory, "logo.png");

            if (File.Exists(splashSource))
            {
                try
                {
                    result.SplashFileName = "logo.png";
                    result.SplashRelativePath =
                        storage.CopySplashToWork(splashSource);
                }
                catch (Exception ex)
                {
                    diagnostics.Add(new ScrDiagnostic
                    {
                        Message = $"Не удалось скопировать заставку " +
                                  $"«logo.png»: {ex.Message}",
                        IsError = false
                    });
                }
            }
        }
    }
}
