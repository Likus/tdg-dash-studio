// ============================================================================
// ExtraNodeTests
// ============================================================================
// Дополнительные ноды логики: поля, порты и строки экспорта.
//
// Автор: Likus
// 28.11.2026
// ============================================================================

using System.Collections.Generic;
using System.Linq;
using tdg_dash_studio.Models.Logic;
using tdg_dash_studio.Services.Export;
using tdg_dash_studio.Services.Import;

internal static partial class Program
{
    private static void TestExtraNodes()
    {
        Check("ноды: цвет нормализуется",
            ExtraNodeCatalog.TryNormalizeHex("00ff00", 6, out string color) &&
            color == "0x00FF00");

        Check("ноды: STD_ID нормализуется",
            ExtraNodeCatalog.TryNormalizeStdId("185", out string stdId) &&
            stdId == "0x185");

        Check("ноды: неверный цвет отклоняется",
            !ExtraNodeCatalog.TryNormalizeHex("GG0000", 6, out _));

        var logic = new LogicState();
        var hi = logic.AddInputNode(LogicNodeKind.ConstantTrue, 0, 0);
        var adc = logic.AddInputNode(LogicNodeKind.Adc, 0, 100);

        var stream = logic.AddInputNode(LogicNodeKind.CanStream, 200, 0);

        Check("CAN_STREAM: восемь битов",
            stream.Inputs.Count == 8 &&
            stream.Inputs[0].Name == "BIT_7");

        Check("CAN_STREAM: имя",
            stream.Title == "CAN_STREAM.1");

        var bit0 = stream.Inputs.First(port => port.Name == "BIT_0");
        logic.Connect(hi, hi.Outputs[0], stream, bit0);

        var canOut = logic.AddInputNode(LogicNodeKind.Can1Out, 400, 0);

        var dlcField = canOut.Fields.First(field =>
            field.Key == ExtraNodeCatalog.DlcKey);

        Check("CAN_OUT: DLC ограничен",
            !ExtraNodeCatalog.TrySetField(canOut, dlcField, "9", out _));

        var stdField = canOut.Fields.First(field =>
            field.Key == ExtraNodeCatalog.StdIdKey);
        ExtraNodeCatalog.TrySetField(canOut, stdField, "185", out _);

        logic.Connect(
            stream,
            stream.Outputs[0],
            canOut,
            canOut.Inputs.First(port => port.Id == LogicState.InputPortId));

        var peak = logic.AddInputNode(LogicNodeKind.Peak, 400, 100);
        logic.Connect(
            adc,
            adc.Outputs[0],
            peak,
            peak.Inputs.First(port => port.Id == LogicState.InputPortId));

        var math = logic.AddInputNode(LogicNodeKind.Math, 400, 200);
        var mathField = math.Fields.First(field =>
            field.Key == ExtraNodeCatalog.ExpressionKey);
        ExtraNodeCatalog.TrySetField(math, mathField, "ADC.1+27*8", out _);

        var memory = logic.AddInputNode(LogicNodeKind.Memory, 400, 300);
        logic.Connect(
            hi,
            hi.Outputs[0],
            memory,
            memory.Inputs.First(port => port.Id == ExtraNodeCatalog.WritePortId));
        logic.Connect(
            adc,
            adc.Outputs[0],
            memory,
            memory.Inputs.First(port => port.Id == LogicState.InputPortId));

        var led = logic.AddInputNode(LogicNodeKind.Led, 400, 400);
        var tv = logic.AddInputNode(LogicNodeKind.TvSetup, 400, 500);

        var lines = LogicTextGenerator.Generate(logic);

        Check("CAN_STREAM: строка битов",
            lines.Any(line => line.Contains(
                "CAN_STREAM.1=BIT_0:HI;",
                System.StringComparison.Ordinal)));

        Check("CAN1_OUT: заголовок кадра",
            lines.Any(line => line.Contains(
                "CAN1_OUT.1=ENABLE:HI|STD_ID:0x185|DLC:8|PERIOD:100|" +
                "BYTE_ORDER:LS|INPUT:CAN_STREAM.1|START_POS:0|" +
                "DATA_TYPE:U16|MULTIPLIER:1|DIVIDER:1|OFFSET:0;",
                System.StringComparison.Ordinal)));

        Check("PEAK: строка",
            lines.Any(line => line.Contains(
                "PEAK.1=ENABLE:HI|INPUT:ADC.1|REMEMBER:0|" +
                "RESET:LO|RESET_VALUE:0|TYPE:MAX;",
                System.StringComparison.Ordinal)));

        Check("MATH: выражение",
            lines.Any(line => line.Contains(
                "MATH.1=ADC.1+27*8;",
                System.StringComparison.Ordinal)));

        Check("MEMORY: строка",
            lines.Any(line => line.Contains(
                "MEMORY.1=WRITE:HI|INPUT:ADC.1|DELAY:100;",
                System.StringComparison.Ordinal)));

        Check("LED: строка",
            lines.Any(line => line.Contains(
                "LED.1=COLOR:0x00FF00|ENABLE:HI;",
                System.StringComparison.Ordinal)));

        Check("TV_SETUP: строка",
            lines.Any(line => line.Contains(
                "TV_SETUP=ENABLE:HI|TYPE:NTSC|FLIP:VH;",
                System.StringComparison.Ordinal)));

        var restored = new LogicState();
        restored.LoadFromDocument(
            logic.ToDocument(),
            System.Array.Empty<tdg_dash_studio.Models.Element>());

        var restoredStream = restored.Nodes.FirstOrDefault(node =>
            node.Kind == LogicNodeKind.CanStream);

        var restoredCanOut = restored.Nodes.FirstOrDefault(node =>
            node.Kind == LogicNodeKind.Can1Out);

        Check("ноды: CAN_STREAM после загрузки",
            restoredStream is not null &&
            restoredStream.Inputs.Count == 8);

        Check("ноды: CAN1_OUT после загрузки",
            restoredCanOut is not null &&
            ExtraNodeCatalog.GetValue(
                restoredCanOut,
                ExtraNodeCatalog.StdIdKey,
                "") == "0x185");

        TestExtraNodeImport();
    }

    private static void TestExtraNodeImport()
    {
        const string text =
            "GREND;\n" +
            "CAN_STREAM.1=BIT_0:HI;\n" +
            "CAN1_OUT.1=ENABLE:HI|STD_ID:0x185|DLC:8|PERIOD:100|" +
            "BYTE_ORDER:LS|INPUT:CAN_STREAM.1|START_POS:0|" +
            "DATA_TYPE:U16|MULTIPLIER:1|DIVIDER:1|OFFSET:0;\n" +
            "PEAK.1=ENABLE:HI|INPUT:ADC.1|REMEMBER:0|" +
            "RESET:LO|RESET_VALUE:0|TYPE:MAX;\n" +
            "MATH.1=ADC.1+27*8;\n" +
            "MEMORY.1=WRITE:HI|INPUT:ADC.1|DELAY:100;\n" +
            "LED.1=COLOR:0x00FF00|ENABLE:HI;\n" +
            "TV_SETUP=ENABLE:HI|TYPE:NTSC|FLIP:VH;\n" +
            "END;\n";

        var document = new ScrParser().Parse(text);
        var diagnostics = new List<ScrDiagnostic>();
        var imported = new ScrLogicImporter().Import(document.Logic, diagnostics);

        Check("импорт: CAN_STREAM",
            imported?.Nodes.Any(node =>
                node.Kind == LogicNodeKind.CanStream &&
                node.Title == "CAN_STREAM.1") == true);

        Check("импорт: CAN1_OUT",
            imported?.Nodes.Any(node =>
                node.Kind == LogicNodeKind.Can1Out &&
                node.Title == "CAN1_OUT.1") == true);

        Check("импорт: PEAK",
            imported?.Nodes.Any(node =>
                node.Kind == LogicNodeKind.Peak &&
                node.Title == "PEAK.1") == true);

        Check("импорт: MATH",
            imported?.Nodes.Any(node =>
                node.Kind == LogicNodeKind.Math &&
                node.Title == "MATH.1") == true);

        Check("импорт: MEMORY",
            imported?.Nodes.Any(node =>
                node.Kind == LogicNodeKind.Memory &&
                node.Title == "MEMORY.1") == true);

        Check("импорт: LED",
            imported?.Nodes.Any(node =>
                node.Kind == LogicNodeKind.Led &&
                node.Title == "LED.1") == true);

        Check("импорт: TV_SETUP",
            imported?.Nodes.Any(node =>
                node.Kind == LogicNodeKind.TvSetup &&
                node.Title == "TV_SETUP") == true);

        Check("импорт: без ошибок", diagnostics.Count == 0);
    }
}
