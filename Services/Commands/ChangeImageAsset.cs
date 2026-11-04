// ============================================================================
// ChangeImageAsset.cs
// ============================================================================
// Отменяемая смена изображения у элемента.
// При первом назначении подставляет натуральный размер картинки.
// 
// Автор: Likus
// 04.11.2026
// ============================================================================

using System;
using tdg_dash_studio.Models;

namespace tdg_dash_studio.Services.Commands
{
    /// <summary>
    /// Меняет ссылку на изображение и при первом назначении задаёт натуральный размер.
    /// </summary>
    public class ChangeImageAsset : IEditorCommand
    {
        private readonly Element _element;
        private readonly IImageAssetElement _imageElement;
        private readonly string _oldId;
        private readonly string _newId;
        private readonly double _oldWidth;
        private readonly double _oldHeight;
        private readonly double _newWidth;
        private readonly double _newHeight;
        private readonly bool _resize;

        public string Description => string.IsNullOrEmpty(_oldId)
            ? $"Назначено изображение у \"{_element.Name}\""
            : $"Заменено изображение у \"{_element.Name}\"";

        /// <summary>
        /// Создаёт команду смены изображения.
        /// </summary>
        public ChangeImageAsset(
            Element element,
            string oldId,
            string newId,
            double? naturalWidth,
            double? naturalHeight)
        {
            _element = element ?? throw new ArgumentNullException(nameof(element));
            _imageElement = element as IImageAssetElement
                ?? throw new ArgumentException("Элемент не поддерживает изображения.", nameof(element));

            _oldId = oldId ?? "";
            _newId = newId ?? "";
            _oldWidth = element.Width;
            _oldHeight = element.Height;

            _resize = string.IsNullOrEmpty(_oldId) &&
                      !string.IsNullOrEmpty(_newId) &&
                      naturalWidth.HasValue &&
                      naturalHeight.HasValue;

            _newWidth = _resize ? naturalWidth!.Value : _oldWidth;
            _newHeight = _resize ? naturalHeight!.Value : _oldHeight;
        }

        public void Execute()
        {
            _imageElement.ImageAssetId = _newId;

            if (_resize)
            {
                _element.Width = _newWidth;
                _element.Height = _newHeight;
            }
        }

        public void Undo()
        {
            _imageElement.ImageAssetId = _oldId;

            if (_resize)
            {
                _element.Width = _oldWidth;
                _element.Height = _oldHeight;
            }
        }
    }
}
