// ============================================================================
// LogicDocumentTests
// ============================================================================
// Сохранение ручной позиции выходных нод элементов в графе логики.
//
// Автор: Likus
// 28.11.2026
// ============================================================================

using System;
using System.Collections.Generic;
using System.Linq;
using tdg_dash_studio.Models;
using tdg_dash_studio.Models.Logic;

internal static partial class Program
{
    private static void TestElementSinkPositions()
    {
        var element = new RectangleElement
        {
            Id = "sink-element",
            Name = "Прямоугольник",
            Page = 1
        };

        var elements = new List<Element> { element };
        var logic = new LogicState();
        logic.Reconcile(elements);

        var sink = logic.Nodes.FirstOrDefault(node =>
            node.Kind == LogicNodeKind.ElementSink &&
            node.ElementId == element.Id);

        Check("выходная нода существует", sink is not null);

        if (sink is null)
            return;

        element.Group = "RPM";
        logic.Reconcile(elements);

        Check("нода элемента: группа и страница в названии",
            sink.Title == "Прямоугольник (RPM, стр. 1)");

        element.Group = "";
        logic.Reconcile(elements);

        Check("нода элемента: без группы",
            sink.Title == "Прямоугольник (стр. 1)");

        element.Page = 5;
        logic.Reconcile(elements);

        Check("нода элемента: страница обновляется",
            sink.Title == "Прямоугольник (стр. 5)");

        sink.X = 700;
        sink.Y = 320;
        sink.HasManualPosition = true;

        var document = logic.ToDocument();
        Check("выходная нода сохраняется в документе",
            document.Nodes.Any(node => node.Id == sink.Id));

        var restored = new LogicState();
        restored.LoadFromDocument(document, elements);

        var restoredSink = restored.Nodes.FirstOrDefault(node =>
            node.Kind == LogicNodeKind.ElementSink &&
            node.ElementId == element.Id);

        Check("выходная нода восстановлена", restoredSink is not null);
        Check("выходная нода: X", SameCoordinate(restoredSink?.X, 700));
        Check("выходная нода: Y", SameCoordinate(restoredSink?.Y, 320));
        Check("выходная нода: ручная позиция", restoredSink?.HasManualPosition == true);
        Check("выходная нода: без дубликата",
            restored.Nodes.Count(node =>
                node.Kind == LogicNodeKind.ElementSink &&
                node.ElementId == element.Id) == 1);
    }

    private static bool SameCoordinate(double? value, double expected) =>
        value is { } actual && Math.Abs(actual - expected) < 0.01;
}
