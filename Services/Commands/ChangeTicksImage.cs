// ============================================================================
// ChangeTicksImage.cs
// ============================================================================
// Отменяемая смена изображения деления у TICKS.
// 
// Автор: Likus
// 07.11.2026
// ============================================================================

using System;
using tdg_dash_studio.Models;

namespace tdg_dash_studio.Services.Commands
{
    /// <summary>
    /// Меняет изображение TICKS и запоминает его натуральный размер
    /// для отрисовки шкалы в редакторе.
    /// </summary>
    public class ChangeTicksImage : IEditorCommand
    {
        private readonly TicksElement _element;
        private readonly string _oldId;
        private readonly string _newId;
        private readonly double _oldWidth;
        private readonly double _oldHeight;
        private readonly double _newWidth;
        private readonly double _newHeight;

        public string Description => string.IsNullOrEmpty(_oldId)
            ? $"Назначено изображение деления у \"{_element.Name}\""
            : $"Заменено изображение деления у \"{_element.Name}\"";

        /// <summary>
        /// Создаёт команду смены изображения TICKS.
        /// </summary>
        public ChangeTicksImage(
            TicksElement element,
            string oldId,
            string newId,
            double imageWidth,
            double imageHeight)
        {
            _element = element ?? throw new ArgumentNullException(nameof(element));
            _oldId = oldId ?? "";
            _newId = newId ?? "";
            _oldWidth = element.ImageWidth;
            _oldHeight = element.ImageHeight;
            _newWidth = imageWidth;
            _newHeight = imageHeight;
        }

        public void Execute()
        {
            _element.ImageAssetId = _newId;
            _element.ImageWidth = _newWidth;
            _element.ImageHeight = _newHeight;
        }

        public void Undo()
        {
            _element.ImageAssetId = _oldId;
            _element.ImageWidth = _oldWidth;
            _element.ImageHeight = _oldHeight;
        }
    }
}
