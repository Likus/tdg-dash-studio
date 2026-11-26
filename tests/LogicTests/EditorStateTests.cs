// ============================================================================
// EditorStateTests
// ============================================================================
// Проверки агрегированных событий EditorState: подписка на элементы,
// отписка при удалении и очистке.
//
// Автор: Likus
// 26.11.2026
// ============================================================================

using tdg_dash_studio.Models;

internal static partial class Program
{
    private static void TestEditorEvents()
    {
        var editor = new EditorState();
        ElementChangedEventArgs? received = null;

        editor.ElementChanged += (_, args) => received = args;

        var rectangle = new RectangleElement { Name = "A" };
        editor.AddElement(rectangle);

        rectangle.Name = "B";

        Check("ElementChanged: элемент",
            ReferenceEquals(received?.Element, rectangle));
        Check("ElementChanged: имя свойства",
            received?.PropertyName == nameof(Element.Name));

        editor.RemoveElement(rectangle);
        received = null;

        rectangle.Name = "C";
        Check("ElementChanged: после удаления молчит", received is null);

        editor.AddElement(rectangle);
        received = null;
        editor.Clear();

        Check("Clear: страница сброшена", editor.CurrentPage == 1);
        Check("Clear: элементы удалены", !editor.Elements.Any());

        rectangle.Name = "D";
        Check("ElementChanged: после Clear молчит", received is null);
    }
}
