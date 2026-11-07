// ============================================================================
// ChangeBarLImage.cs
// ============================================================================
// Отменяемая смена одного из двух изображений BAR_L.
// 
// Автор: Likus
// 07.11.2026
// ============================================================================

using System;
using tdg_dash_studio.Models;

namespace tdg_dash_studio.Services.Commands
{
    /// <summary>
    /// Меняет фоновое изображение или изображение заливки BAR_L,
    /// а также размеры фона и заливки.
    /// </summary>
    public class ChangeBarLImage : IEditorCommand
    {
        private readonly BarLElement _element;
        private readonly bool _isFirst;
        private readonly string _oldId;
        private readonly string _newId;
        private readonly double _oldWidth;
        private readonly double _oldHeight;
        private readonly double _oldFillWidth;
        private readonly double _oldFillHeight;
        private readonly double _newWidth;
        private readonly double _newHeight;
        private readonly double _newFillWidth;
        private readonly double _newFillHeight;

        public string Description
        {
            get
            {
                string slot = _isFirst ? "фона" : "заливки";
                return string.IsNullOrEmpty(_oldId)
                    ? $"Назначено изображение {slot} у \"{_element.Name}\""
                    : $"Заменено изображение {slot} у \"{_element.Name}\"";
            }
        }

        /// <summary>
        /// Создаёт команду смены изображения BAR_L.
        /// </summary>
        public ChangeBarLImage(
            BarLElement element,
            bool isFirst,
            string oldId,
            string newId,
            double newWidth,
            double newHeight,
            double newFillWidth,
            double newFillHeight)
        {
            _element = element ?? throw new ArgumentNullException(nameof(element));
            _isFirst = isFirst;
            _oldId = oldId ?? "";
            _newId = newId ?? "";
            _oldWidth = element.Width;
            _oldHeight = element.Height;
            _oldFillWidth = element.FillWidth;
            _oldFillHeight = element.FillHeight;
            _newWidth = newWidth;
            _newHeight = newHeight;
            _newFillWidth = newFillWidth;
            _newFillHeight = newFillHeight;
        }

        public void Execute()
        {
            SetImageId(_newId);
            ApplySizes(_newWidth, _newHeight, _newFillWidth, _newFillHeight);
        }

        public void Undo()
        {
            SetImageId(_oldId);
            ApplySizes(_oldWidth, _oldHeight, _oldFillWidth, _oldFillHeight);
        }

        private void SetImageId(string id)
        {
            if (_isFirst)
                _element.Image1AssetId = id;
            else
                _element.Image2AssetId = id;
        }

        private void ApplySizes(
            double width,
            double height,
            double fillWidth,
            double fillHeight)
        {
            if (width > 0)
                _element.Width = width;

            if (height > 0)
                _element.Height = height;

            _element.FillWidth = fillWidth > 0 ? fillWidth : 0;
            _element.FillHeight = fillHeight > 0 ? fillHeight : 0;
        }
    }
}
