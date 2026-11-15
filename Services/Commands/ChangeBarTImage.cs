// ============================================================================
// ChangeBarTImage.cs
// ============================================================================
// Отменяемая смена изображения BAR_T с запоминанием его размеров.
// 
// Автор: Likus
// 07.11.2026
// ============================================================================

using System;
using tdg_dash_studio.Models;

namespace tdg_dash_studio.Services.Commands
{
    /// <summary>
    /// Меняет картинку BAR_T и её размеры, сохраняя поворот.
    /// </summary>
    public class ChangeBarTImage : IEditorCommand
    {
        private readonly BarTElement _element;
        private readonly string _oldId;
        private readonly string _newId;
        private readonly double _oldWidth;
        private readonly double _oldHeight;
        private readonly double _newWidth;
        private readonly double _newHeight;
        private readonly double _oldBoxWidth;
        private readonly double _oldBoxHeight;

        public string Description => string.IsNullOrEmpty(_oldId)
            ? $"Назначено изображение у \"{_element.Name}\""
            : $"Заменено изображение у \"{_element.Name}\"";

        /// <summary>
        /// Создаёт команду смены изображения BAR_T.
        /// </summary>
        public ChangeBarTImage(
            BarTElement element,
            string oldId,
            string newId,
            double newWidth,
            double newHeight)
        {
            _element = element ?? throw new ArgumentNullException(nameof(element));
            _oldId = oldId ?? "";
            _newId = newId ?? "";
            _oldWidth = element.ImageWidth;
            _oldHeight = element.ImageHeight;
            _newWidth = newWidth;
            _newHeight = newHeight;
            _oldBoxWidth = element.Width;
            _oldBoxHeight = element.Height;
        }

        public void Execute()
        {
            _element.ImageAssetId = _newId;

            if (!string.IsNullOrEmpty(_newId) && _newWidth > 0 && _newHeight > 0)
            {
                _element.ImageWidth = _newWidth;
                _element.ImageHeight = _newHeight;
            }
            else if (string.IsNullOrEmpty(_newId))
            {
                _element.ImageWidth = 0;
                _element.ImageHeight = 0;
            }

            _element.UpdateBounds();
        }

        public void Undo()
        {
            _element.ImageAssetId = _oldId;

            if (!string.IsNullOrEmpty(_oldId) && _oldWidth > 0 && _oldHeight > 0)
            {
                _element.ImageWidth = _oldWidth;
                _element.ImageHeight = _oldHeight;
            }
            else
            {
                _element.ImageWidth = 0;
                _element.ImageHeight = 0;
                _element.Width = _oldBoxWidth;
                _element.Height = _oldBoxHeight;
            }

            _element.UpdateBounds();
        }
    }
}
