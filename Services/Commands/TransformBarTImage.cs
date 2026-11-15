// ============================================================================
// TransformBarTImage.cs
// ============================================================================
// Отменяемое изменение размера и поворота картинки BAR_T.
// 
// Автор: Likus
// 07.11.2026
// ============================================================================

using System;
using tdg_dash_studio.Models;

namespace tdg_dash_studio.Services.Commands
{
    /// <summary>
    /// Меняет размер и поворот картинки BAR_T одной командой.
    /// </summary>
    public class TransformBarTImage : IEditorCommand
    {
        private readonly BarTElement _element;
        private readonly double _oldWidth;
        private readonly double _oldHeight;
        private readonly double _oldRotation;
        private readonly double _newWidth;
        private readonly double _newHeight;
        private readonly double _newRotation;

        public string Description => $"Изменена картинка у \"{_element.Name}\"";

        /// <summary>
        /// Создаёт команду преобразования картинки BAR_T.
        /// </summary>
        public TransformBarTImage(
            BarTElement element,
            double oldWidth,
            double oldHeight,
            double oldRotation,
            double newWidth,
            double newHeight,
            double newRotation)
        {
            _element = element ?? throw new ArgumentNullException(nameof(element));
            _oldWidth = oldWidth;
            _oldHeight = oldHeight;
            _oldRotation = oldRotation;
            _newWidth = newWidth;
            _newHeight = newHeight;
            _newRotation = newRotation;
        }

        public void Execute()
        {
            _element.ImageWidth = _newWidth;
            _element.ImageHeight = _newHeight;
            _element.ImageRotation = _newRotation;
        }

        public void Undo()
        {
            _element.ImageWidth = _oldWidth;
            _element.ImageHeight = _oldHeight;
            _element.ImageRotation = _oldRotation;
        }
    }
}
