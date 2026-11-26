// ============================================================================
// ArrangementTests
// ============================================================================
// Выравнивание, распределение и групповые команды перемещения/удаления.
//
// Автор: Likus
// 26.11.2026
// ============================================================================

using System;
using System.Collections.Generic;
using System.Linq;
using tdg_dash_studio.Models;
using tdg_dash_studio.Services;
using tdg_dash_studio.Services.Commands;

internal static partial class Program
{
    private static void TestArrangement()
    {
        var a = new RectangleElement { Name = "A", X = 10, Y = 10, Width = 50, Height = 20 };
        var b = new RectangleElement { Name = "B", X = 100, Y = 60, Width = 30, Height = 40 };
        var c = new RectangleElement { Name = "C", X = 200, Y = 120, Width = 70, Height = 10 };
        var elements = new List<Element> { a, b, c };

        Apply(ElementArrangementService.Align(elements, ElementAlignment.Left));
        Check("выравнивание: левый край",
            Same(ElementGeometry.GetBounds(a).X, ElementGeometry.GetBounds(b).X) &&
            Same(ElementGeometry.GetBounds(a).X, ElementGeometry.GetBounds(c).X));

        var leftCenter = 20.0;
        var leftTop = 100.0;
        a.X = 10; a.Y = leftTop;
        b.X = 100; b.Y = 160;
        c.X = 200; c.Y = 240;
        Apply(ElementArrangementService.Align(elements, ElementAlignment.Top));
        Check("выравнивание: верхний край",
            Same(ElementGeometry.GetBounds(a).Y, ElementGeometry.GetBounds(b).Y) &&
            Same(ElementGeometry.GetBounds(a).Y, ElementGeometry.GetBounds(c).Y));

        a.X = leftCenter; a.Y = 10;
        b.X = 100; b.Y = 60;
        c.X = 200; c.Y = 120;
        Apply(ElementArrangementService.Align(elements, ElementAlignment.Right));
        double rightA = ElementGeometry.GetBounds(a).X + ElementGeometry.GetBounds(a).Width;
        double rightB = ElementGeometry.GetBounds(b).X + ElementGeometry.GetBounds(b).Width;
        double rightC = ElementGeometry.GetBounds(c).X + ElementGeometry.GetBounds(c).Width;
        Check("выравнивание: правый край",
            Same(rightA, rightB) && Same(rightA, rightC));

        a.X = 10; a.Y = 10;
        b.X = 100; b.Y = 60;
        c.X = 200; c.Y = 120;
        Apply(ElementArrangementService.Distribute(elements, horizontal: true));
        double centerA = CenterX(a);
        double centerB = CenterX(b);
        double centerC = CenterX(c);
        Check("распределение: равный шаг",
            Math.Abs((centerB - centerA) - (centerC - centerB)) <= 1.0);
        Check("распределение: крайние на месте",
            Same(ElementGeometry.GetBounds(a).X, 10) &&
            Same(ElementGeometry.GetBounds(c).X, 200));

        a.X = 10; a.Y = 10;
        b.X = 100; b.Y = 60;
        c.X = 200; c.Y = 120;
        Apply(ElementArrangementService.Distribute(elements, horizontal: false));
        Check("распределение по вертикали",
            Math.Abs((CenterY(b) - CenterY(a)) - (CenterY(c) - CenterY(b))) <= 1.0);

        Check("мало элементов: выравнивание пусто",
            ElementArrangementService.Align(new Element[] { a }, ElementAlignment.Left).Count == 0);
        Check("мало элементов: распределение пусто",
            ElementArrangementService.Distribute(new Element[] { a, b }, horizontal: true).Count == 0);

        TestGroupCommands(a, b, c);
    }

    private static void TestGroupCommands(Element a, Element b, Element c)
    {
        var editor = new EditorState();
        editor.AddElement(a);
        editor.AddElement(b);
        editor.AddElement(c);

        var moves = new List<(Element, double, double, double, double)>
        {
            (a, 10, 10, 40, 50),
            (b, 100, 60, 130, 100)
        };

        var move = new MoveElements(moves);
        move.Execute();
        Check("MoveElements: новые координаты", a.X == 40 && b.Y == 100);
        move.Undo();
        Check("MoveElements: откат", a.X == 10 && b.Y == 60);

        var delete = new DeleteElements(editor, new Element[] { a, c });
        delete.Execute();
        Check("DeleteElements: удалено", editor.Elements.Count == 1 && editor.Elements[0] == b);
        delete.Undo();
        Check("DeleteElements: восстановлен порядок",
            editor.Elements.Count == 3 &&
            editor.Elements[0] == a &&
            editor.Elements[1] == b &&
            editor.Elements[2] == c);
    }

    private static void Apply(IReadOnlyList<ElementPlacement> placements)
    {
        foreach (var placement in placements)
        {
            placement.Element.X = placement.NewX;
            placement.Element.Y = placement.NewY;
        }
    }

    private static bool Same(double left, double right) =>
        Math.Abs(left - right) < 0.51;

    private static double CenterX(Element element)
    {
        var bounds = ElementGeometry.GetBounds(element);
        return bounds.X + bounds.Width / 2.0;
    }

    private static double CenterY(Element element)
    {
        var bounds = ElementGeometry.GetBounds(element);
        return bounds.Y + bounds.Height / 2.0;
    }
}
