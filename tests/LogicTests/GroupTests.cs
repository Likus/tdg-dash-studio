// ============================================================================
// GroupTests
// ============================================================================
// Группы элементов: выбор имени, состав группы и обратимая команда.
//
// Автор: Likus
// 26.11.2026
// ============================================================================

using System.Collections.Generic;
using tdg_dash_studio.Models;
using tdg_dash_studio.Services;
using tdg_dash_studio.Services.Commands;

internal static partial class Program
{
    private static void TestGroups()
    {
        var a = new RectangleElement { Name = "A", Page = 1 };
        var b = new RectangleElement { Name = "B", Page = 1 };
        var c = new RectangleElement { Name = "C", Page = 2 };
        var all = new List<Element> { a, b, c };

        Check("группа: первое имя",
            ElementGroupService.ResolveGroupName(new[] { a, b }, all) == "Группа 1");

        a.Group = "RPM";
        b.Group = "RPM";

        Check("группа: общее имя сохраняется",
            ElementGroupService.ResolveGroupName(new[] { a, b }, all) == "RPM");

        Check("группа: состав",
            ElementGroupService.GetGroupMembers(all, a).Count == 2);

        c.Group = "RPM";
        Check("группа: другая страница не входит",
            ElementGroupService.GetGroupMembers(all, a).Count == 2);

        var d = new RectangleElement { Name = "D", Page = 1, Group = "Группа 1" };
        var e = new RectangleElement { Name = "E", Page = 1, Group = "Группа 2" };

        Check("группа: следующее свободное имя",
            ElementGroupService.ResolveGroupName(
                new Element[] { d, e },
                new Element[] { a, b, d, e }) == "Группа 3");

        Check("группа: уникальная группа — один элемент",
            ElementGroupService.GetGroupMembers(
                new Element[] { a, b, c, d },
                d).Count == 1);

        a.Group = "";
        b.Group = "";

        var command = new SetElementGroup(new (Element, string, string)[]
        {
            (a, "", "Группа 1"),
            (b, "", "Группа 1")
        });

        command.Execute();
        Check("группа: команда присваивает",
            a.Group == "Группа 1" && b.Group == "Группа 1");

        command.Undo();
        Check("группа: команда откатывает",
            a.Group == "" && b.Group == "");
    }
}
