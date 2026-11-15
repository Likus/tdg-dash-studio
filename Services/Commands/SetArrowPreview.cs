// ============================================================================
// SetArrowPreview.cs
// ============================================================================
// Отменяемое изменение тестового входа ARROW при перетаскивании
// наконечника направляющей на холсте.
// 
// Автор: Likus
// 07.11.2026
// ============================================================================

using tdg_dash_studio.Models;

namespace tdg_dash_studio.Services.Commands
{
    /// <summary>
    /// Меняет тестовый вход и включает сигнальный предпросмотр стрелки.
    /// </summary>
    public class SetArrowPreview : IEditorCommand
    {
        private readonly ArrowElement _element;
        private readonly bool _oldShowSignalPreview;
        private readonly bool _newShowSignalPreview;
        private readonly double _oldPreviewInput;
        private readonly double _newPreviewInput;

        public string Description => $"Изменён тестовый вход у \"{_element.Name}\"";

        /// <summary>
        /// Создаёт команду изменения предпросмотра ARROW.
        /// </summary>
        public SetArrowPreview(
            ArrowElement element,
            bool oldShowSignalPreview,
            bool newShowSignalPreview,
            double oldPreviewInput,
            double newPreviewInput)
        {
            _element = element;
            _oldShowSignalPreview = oldShowSignalPreview;
            _newShowSignalPreview = newShowSignalPreview;
            _oldPreviewInput = oldPreviewInput;
            _newPreviewInput = newPreviewInput;
        }

        public void Execute()
        {
            _element.PreviewInput = _newPreviewInput;
            _element.ShowSignalPreview = _newShowSignalPreview;
        }

        public void Undo()
        {
            _element.PreviewInput = _oldPreviewInput;
            _element.ShowSignalPreview = _oldShowSignalPreview;
        }
    }
}
