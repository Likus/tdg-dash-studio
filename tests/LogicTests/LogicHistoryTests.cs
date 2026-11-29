// ============================================================================
// LogicHistoryTests
// ============================================================================
// Снимки графа логики и история отмены/повтора без UI.
//
// Автор: Likus
// 28.11.2026
// ============================================================================

using tdg_dash_studio.Models.Logic;

internal static partial class Program
{
    private static void TestLogicHistory()
    {
        var document = new LogicGraphDocument
        {
            Nodes =
            {
                new LogicNode { Title = "A", X = 10 }
            },
            Connections =
            {
                new LogicConnection
                {
                    SourceNodeId = "a",
                    TargetNodeId = "b"
                }
            }
        };

        var clone = LogicSnapshotService.Clone(document);
        document.Nodes[0].Title = "B";
        document.Nodes[0].X = 99;

        Check("снимок: независимая копия",
            clone.Nodes[0].Title == "A" && clone.Nodes[0].X == 10);

        Check("снимок: связи копируются",
            clone.Connections.Count == 1 &&
            clone.Connections[0].SourceNodeId == "a");

        var history = new LogicHistory();
        var first = new LogicGraphDocument
        {
            Nodes = { new LogicNode { Title = "one" } }
        };

        var second = new LogicGraphDocument
        {
            Nodes = { new LogicNode { Title = "two" } }
        };

        history.Reset(first);
        history.Record(second);

        Check("история: отмена доступна", history.CanUndo);

        var undone = history.Undo(second);
        Check("история: откат к первому",
            undone?.Nodes[0].Title == "one");

        Check("история: повтор доступен", history.CanRedo);

        var redone = history.Redo(undone!);
        Check("история: повтор второго",
            redone?.Nodes[0].Title == "two");
    }
}
