// ============================================================================
// ScrImportResult.cs
// ============================================================================
// Результат импорта scr.txt: новые ассеты, элементы и диагностика.
// Импорт всегда создаёт новый проект, а не вливает данные в текущий.
// 
// Автор: Likus
// 28.11.2026
// ============================================================================

using System.Collections.Generic;
using System.Linq;
using tdg_dash_studio.Models;
using tdg_dash_studio.Models.Logic;

namespace tdg_dash_studio.Services.Import
{
    /// <summary>
    /// Данные нового проекта, полученные из scr.txt.
    /// </summary>
    public sealed class ScrImportResult
    {
        /// <summary>Путь к исходному scr.txt.</summary>
        public string? SourcePath { get; set; }

        /// <summary>Имя будущего проекта.</summary>
        public string ProjectName { get; set; } = "Imported";

        /// <summary>Версия из //Ver.</summary>
        public string? Version { get; set; }

        /// <summary>Всего страниц в новом проекте.</summary>
        public int TotalPages { get; set; } = 10;

        /// <summary>Библиотека ресурсов нового проекта.</summary>
        public AssetLibrary Assets { get; } = new();

        /// <summary>Элементы нового проекта в порядке страниц.</summary>
        public List<Element> Elements { get; } = new();

        /// <summary>Импортированный граф логики и CAN.</summary>
        public LogicGraphDocument? Logic { get; set; }

        /// <summary>Имя файла заставки, найденного рядом с scr.txt.</summary>
        public string? SplashFileName { get; set; }

        /// <summary>Путь к заставке внутри рабочей папки проекта.</summary>
        public string? SplashRelativePath { get; set; }

        /// <summary>Сообщения парсера и маппинга.</summary>
        public List<ScrDiagnostic> Diagnostics { get; } = new();

        /// <summary>Есть ли ошибки, при которых импорт нельзя считать успешным.</summary>
        public bool HasErrors => Diagnostics.Any(item => item.IsError);

        /// <summary>Количество предупреждений.</summary>
        public int WarningCount => Diagnostics.Count(item => !item.IsError);
    }
}
