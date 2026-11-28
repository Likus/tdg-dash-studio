// ============================================================================
// ProjectDocument.cs
// ============================================================================
// Модели данных (DTO) для сериализации и десериализации проекта в формат JSON.
// Не содержат бизнес-логики, используются исключительно для сохранения/загрузки.
// 
// Автор: Likus
// 28.11.2026
// ============================================================================

using System.Collections.Generic;
using tdg_dash_studio.Models.Logic;

namespace tdg_dash_studio.Models
{
    /// <summary>
    /// Корневой объект для сохранения и загрузки проекта (project.json внутри .tdgds).
    /// </summary>
    public class ProjectDocument
    {
        /// <summary>
        /// Метаданные проекта (версия формата, приложение, даты создания/изменения).
        /// </summary>
        public ProjectMetadata? Metadata { get; set; }

        /// <summary>
        /// Глобальные настройки холста (ширина, высота).
        /// </summary>
        public CanvasSettings? Canvas { get; set; }

        /// <summary>
        /// Заставка панели. Хранится в проекте отдельно от библиотеки ресурсов.
        /// </summary>
        public ProjectSplash? Splash { get; set; }

        /// <summary>
        /// Библиотека ресурсов проекта (изображения, цвета, шрифты).
        /// </summary>
        public ProjectAssets? Assets { get; set; }

        /// <summary>
        /// Плоский список всех элементов на всех страницах.
        /// Страница элемента определяется его свойством Page.
        /// Конвертер списка регистрируется в <see cref="ProjectJsonSerializer"/>.
        /// </summary>
        public List<Element>? Elements { get; set; }

        /// <summary>
        /// Граф логики. Хранится отдельно от элементов.
        /// </summary>
        public LogicGraphDocument? Logic { get; set; }
    }
    /// <summary>
    /// Метаданные файла проекта для валидации целостности и отслеживания версий.
    /// </summary>
    public class ProjectMetadata
    {
        /// <summary>
        /// Идентификатор формата (должен быть "TDG_DASH_STUDIO_PROJECT").
        /// </summary>
        public string? Format { get; set; }

        /// <summary>
        /// Версия формата файла (например, "1.0"). Позволяет делать миграции в будущем.
        /// </summary>
        public string? Version { get; set; }

        /// <summary>
        /// Название приложения, создавшего или изменившего файл.
        /// </summary>
        public string? App { get; set; }

        /// <summary>
        /// Дата и время создания проекта в формате ISO 8601.
        /// </summary>
        public string? CreatedAt { get; set; }

        /// <summary>
        /// Дата и время последнего изменения в формате ISO 8601.
        /// </summary>
        public string? ModifiedAt { get; set; }

        /// <summary>
        /// Общее количество страниц в проекте (стандартно 10).
        /// </summary>
        public int TotalPages { get; set; }
    }
    /// <summary>
    /// Настройки визуального холста редактора.
    /// </summary>
    public class CanvasSettings
    {
        /// <summary>
        /// Ширина холста в пикселях.
        /// </summary>
        public int Width { get; set; }

        /// <summary>
        /// Высота холста в пикселях.
        /// </summary>
        public int Height { get; set; }
    }

    /// <summary>
    /// Заставка панели, сохранённая вместе с проектом.
    /// </summary>
    public class ProjectSplash
    {
        /// <summary>
        /// Исходное имя файла для отображения в редакторе.
        /// </summary>
        public string? FileName { get; set; }

        /// <summary>
        /// Путь к PNG внутри архива проекта.
        /// </summary>
        public string? RelativePath { get; set; }
    }
}