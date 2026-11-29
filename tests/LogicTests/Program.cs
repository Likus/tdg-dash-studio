// ============================================================================
// LogicTests
// ============================================================================
// Поведенческие тесты графа логики: создание нод, порты, поля, экспорт,
// импорт, round-trip и удаление. Без UI и без внешних тестовых пакетов.
//
// Автор: Likus
// 28.11.2026
// ============================================================================

using System.Text.Json;
using tdg_dash_studio.Models;
using tdg_dash_studio.Models.Logic;
using tdg_dash_studio.Services.Export;
using tdg_dash_studio.Services.Import;

internal static partial class Program
{
    private static int _failures;
    private static int _checks;

    private static void Main()
    {
        Run("Создание всех типов нод", TestCreateAllNodes);
        Run("Таймер и счётчик", TestTimerAndCounter);
        Run("Экспорт строк логики", TestExportLines);
        Run("JSON round-trip", TestRoundTrip);
        Run("Импорт логики", TestImport);
        Run("Дублирование и удаление", TestDuplicateAndDelete);
        Run("Документ и элементы", TestDocuments);
        Run("Логика: отмена и повтор", TestLogicHistory);
        Run("Логика: дополнительные ноды", TestExtraNodes);
        Run("Симуляция: входные сигналы", TestSimulation);
        Run("Проект: сохранение и открытие", TestProjectStorageRoundTrip);
        Run("Проект: битые элементы и версии", TestProjectLoadIsolation);
        Run("Проект: неудачное открытие", TestProjectLoadFailureKeepsWork);
        Run("Сеанс: недавние проекты", TestRecentProjects);
        Run("Сценарий: импорт → сохранение → экспорт", TestFullScenario);
        Run("Запуск: аргументы командной строки", TestLaunchArguments);
        Run("Ресурсы: битые ссылки", TestAssetReferences);
        Run("Редактор: агрегированные события", TestEditorEvents);
        Run("Холст: выравнивание и групповые команды", TestArrangement);
        Run("Холст: группы элементов", TestGroups);
        Run("Логика: позиции выходных нод", TestElementSinkPositions);
        Run("Стрелка: сигнальный поворот", TestArrowPreview);
        Run("BAR_T: ход маркера", TestBarTTravel);
        Run("TICKS: геометрия H/V/C", TestTicksGeometry);
        Run("Изображение: подложка-макет", TestImageOverlay);
        Run("Запекание: сглаживание поворота", TestBaking);
        Run("Запекание: стрелка вокруг точки вращения", TestArrowBaking);
        Run("Библиотека: общая палитра цветов", TestColors);

        Console.WriteLine();
        Console.WriteLine(_failures == 0
            ? $"ALL TESTS PASSED ({_checks} checks)"
            : $"{_failures} FAILURES of {_checks} checks");

        Environment.Exit(_failures == 0 ? 0 : 1);
    }

    private static void TestCreateAllNodes()
    {
        var kinds = new[]
        {
            LogicNodeKind.ConstantTrue,
            LogicNodeKind.ConstantFalse,
            LogicNodeKind.IgnitionSt,
            LogicNodeKind.AlarmSignal,
            LogicNodeKind.Adc,
            LogicNodeKind.Di,
            LogicNodeKind.Data,
            LogicNodeKind.TimeHHMM,
            LogicNodeKind.TimeHHMMSS,
            LogicNodeKind.Gps,
            LogicNodeKind.Dash,
            LogicNodeKind.Can1Channel,
            LogicNodeKind.Can2Channel,
            LogicNodeKind.Axis,
            LogicNodeKind.Convert,
            LogicNodeKind.Compare,
            LogicNodeKind.And,
            LogicNodeKind.Or,
            LogicNodeKind.Not,
            LogicNodeKind.CheckBit,
            LogicNodeKind.LoggerSetup,
            LogicNodeKind.LoggerItem,
            LogicNodeKind.Wifi,
            LogicNodeKind.Timer,
            LogicNodeKind.Counter
        };

        var logic = new LogicState();

        foreach (var kind in kinds)
        {
            var node = logic.AddInputNode(kind, 10, 10)!;

            Check($"{kind}: создана", node is not null);
            Check($"{kind}: заголовок", !string.IsNullOrWhiteSpace(node!.Title));

            bool serviceNode = kind is LogicNodeKind.LoggerSetup
                or LogicNodeKind.LoggerItem or LogicNodeKind.Wifi;

            Check($"{kind}: выход",
                serviceNode ? node.Outputs.Count == 0 : node.Outputs.Count > 0);

            if (node.Outputs.Count > 0)
            {
                var expected = kind switch
                {
                    LogicNodeKind.Counter => LogicValueType.Numeric,
                    LogicNodeKind.Axis => LogicValueType.Axis,
                    LogicNodeKind.Adc or LogicNodeKind.Dash or LogicNodeKind.Data or
                        LogicNodeKind.TimeHHMM or LogicNodeKind.TimeHHMMSS or
                        LogicNodeKind.Gps or LogicNodeKind.Can1Channel or
                        LogicNodeKind.Can2Channel or LogicNodeKind.Convert or
                        LogicNodeKind.LoggerItem => LogicValueType.Numeric,
                    _ => LogicValueType.Logical
                };

                Check($"{kind}: тип выхода",
                    node.Outputs[0].ValueType == expected,
                    $"{node.Outputs[0].ValueType} вместо {expected}");
            }
        }

        Check("TIM: ENABLE", HasPort(Find(logic, LogicNodeKind.Timer), LogicState.EnablePortId));
        Check("COUNTER: UP/DOWN/RESET",
            HasPort(Find(logic, LogicNodeKind.Counter), LogicState.UpPortId) &&
            HasPort(Find(logic, LogicNodeKind.Counter), LogicState.DownPortId) &&
            HasPort(Find(logic, LogicNodeKind.Counter), LogicState.ResetPortId));
        Check("COMPARE: LEFT/RIGHT",
            HasPort(Find(logic, LogicNodeKind.Compare), LogicState.LeftPortId) &&
            HasPort(Find(logic, LogicNodeKind.Compare), LogicState.RightPortId));
        Check("NOT: INPUT", HasPort(Find(logic, LogicNodeKind.Not), LogicState.InputPortId));
        Check("CHECK_BIT: INPUT", HasPort(Find(logic, LogicNodeKind.CheckBit), LogicState.InputPortId));
        Check("CONVERT: INPUT/AXIS_X/AXIS_Y",
            HasPort(Find(logic, LogicNodeKind.Convert), LogicState.InputPortId) &&
            HasPort(Find(logic, LogicNodeKind.Convert), LogicState.AxisXPortId) &&
            HasPort(Find(logic, LogicNodeKind.Convert), LogicState.AxisYPortId));
        Check("AND: минимум 2 входа", Find(logic, LogicNodeKind.And)!.Inputs.Count >= 2);
        Check("OR: минимум 2 входа", Find(logic, LogicNodeKind.Or)!.Inputs.Count >= 2);

        var dash = Find(logic, LogicNodeKind.Dash);
        logic.SetDashSignal(dash, "DASH_SPEED");
        Check("DASH: смена сигнала",
            LogicState.GetDashSignal(dash) == "DASH_SPEED" &&
            dash.Title == "DASH_SPEED");

        var gps = Find(logic, LogicNodeKind.Gps);
        logic.SetGpsSignal(gps, "GPS_Speed");
        Check("GPS: смена сигнала",
            LogicState.GetGpsSignal(gps) == "GPS_Speed" &&
            gps.Title == "GPS_Speed");
    }

    private static void TestTimerAndCounter()
    {
        var logic = new LogicState();
        var timer = Add(logic, LogicNodeKind.Timer);
        Connect(logic, Add(logic, LogicNodeKind.ConstantTrue), timer, LogicState.EnablePortId);

        Check("TIM.1 в экспорте",
            HasLine(logic, "TIM.1=HI:1000|LO:500|ENABLE:HI;"));

        SetTimer(logic, timer, TimerCatalog.HighKey, "R");
        SetTimer(logic, timer, TimerCatalog.NumberKey, "7");
        Check("TIM.7=HI:R",
            HasLine(logic, "TIM.7=HI:R|LO:500|ENABLE:HI;"));

        Check("TIM: неверная длительность",
            !TrySetTimer(logic, timer, TimerCatalog.LowKey, "abc"));

        var counter = Add(logic, LogicNodeKind.Counter);
        Connect(logic, Add(logic, LogicNodeKind.Di), counter, LogicState.UpPortId);

        SetCounter(logic, counter, CounterCatalog.MaxKey, "2");
        SetCounter(logic, counter, CounterCatalog.TypeKey, "LIMIT");
        SetCounter(logic, counter, CounterCatalog.RememberKey, "1");

        Check("COUNTER.1 в экспорте",
            HasLine(logic,
                "COUNTER.1=UP:DI.1|DOWN_F:NULL|RESET_F:NULL|DEF:0|MIN:0|MAX:2|TYPE:LIMIT|REMEMBER:1;"));

        Check("COUNTER: MIN > MAX запрещён",
            !TrySetCounter(logic, counter, CounterCatalog.MaxKey, "-1"));
    }

    private static void TestExportLines()
    {
        var logic = new LogicState();

        var can = Add(logic, LogicNodeKind.Can1Channel);
        Check("CAN1 экспорт", HasLine(logic, "CAN1_CHANNEL.1=") && can.Title.StartsWith("CAN1_CHANNEL"));

        var axis1 = Add(logic, LogicNodeKind.Axis);
        var axis2 = Add(logic, LogicNodeKind.Axis);
        SetAxisNumber(logic, axis2, 2);

        var adc = Add(logic, LogicNodeKind.Adc);
        var convert = Add(logic, LogicNodeKind.Convert);
        Connect(logic, adc, convert, LogicState.InputPortId);
        Connect(logic, axis1, convert, LogicState.AxisXPortId);
        Connect(logic, axis2, convert, LogicState.AxisYPortId);
        Check("CONVERT экспорт", HasLine(logic, "CONVERT.1=INPUT:ADC.1|AXIS_X:1|AXIS_Y:2;"));

        Add(logic, LogicNodeKind.Compare);
        var compareLines = LogicTextGenerator.Generate(logic);
        Check("COMPARE экспорт",
            compareLines.Any(line =>
                line.StartsWith("COMPARE.1=", StringComparison.Ordinal) &&
                line.Contains('>')),
            string.Join(" | ", compareLines));

        var and = Add(logic, LogicNodeKind.And);
        Connect(logic, Add(logic, LogicNodeKind.ConstantTrue), and, LogicState.GetGateInputPortId(1));
        Connect(logic, Add(logic, LogicNodeKind.ConstantTrue), and, LogicState.GetGateInputPortId(2));
        Check("AND экспорт", HasLine(logic, "AND.1=HI|HI;"));

        var andCount = and.Fields.First(field => field.Key == GateCatalog.InputCountKey);
        Check("AND: смена числа входов",
            logic.TrySetGateField(and, andCount, "3", out _) &&
            and.Inputs.Count == 3);

        var or = Add(logic, LogicNodeKind.Or);
        Connect(logic, Add(logic, LogicNodeKind.ConstantTrue), or, LogicState.GetGateInputPortId(1));
        Connect(logic, Add(logic, LogicNodeKind.ConstantFalse), or, LogicState.GetGateInputPortId(2));
        Check("OR экспорт", HasLine(logic, "OR.1=HI|LO;"));

        var not = Add(logic, LogicNodeKind.Not);
        Connect(logic, Add(logic, LogicNodeKind.ConstantTrue), not, LogicState.InputPortId);
        Check("NOT экспорт", HasLine(logic, "NOT.1=HI;"));

        var checkBit = Add(logic, LogicNodeKind.CheckBit);
        Connect(logic, Add(logic, LogicNodeKind.Adc), checkBit, LogicState.InputPortId);
        Check("CHECK_BIT экспорт", HasLine(logic, "CHECK_BIT.1=INPUT:ADC.1|BIT:0;"));

        var timer = Add(logic, LogicNodeKind.Timer);
        Connect(logic, Add(logic, LogicNodeKind.ConstantTrue), timer, LogicState.EnablePortId);
        Check("TIM экспорт", HasLine(logic, "TIM.1="));

        var counter = Add(logic, LogicNodeKind.Counter);
        Connect(logic, Add(logic, LogicNodeKind.Di), counter, LogicState.UpPortId);
        Check("COUNTER экспорт", HasLine(logic, "COUNTER.1="));

        var loggerSetup = Add(logic, LogicNodeKind.LoggerSetup);
        Connect(logic, Add(logic, LogicNodeKind.ConstantTrue), loggerSetup, LogicState.EnablePortId);
        Check("LOGGER_SETUP экспорт", HasLine(logic, "LOGGER_SETUP=ENABLE:HI;"));

        var loggerItem = Add(logic, LogicNodeKind.LoggerItem);
        Connect(logic, Add(logic, LogicNodeKind.Adc), loggerItem, LogicState.InputPortId);
        Check("LOGGER_ITEM экспорт", HasLine(logic, "LOGGER_ITEM="));

        var wifi = Add(logic, LogicNodeKind.Wifi);
        Check("WIFI экспорт", HasLine(logic, "WIFI_SETUP=") || !string.IsNullOrWhiteSpace(wifi.Title));

        var dash = Add(logic, LogicNodeKind.Dash);
        Connect(logic, Add(logic, LogicNodeKind.Adc), dash, LogicState.InputPortId);
        Check("DASH экспорт", HasLine(logic, $"{LogicState.GetDashSignal(dash)}="));
    }

    private static void TestRoundTrip()
    {
        var logic = BuildFullGraph();
        var before = Normalize(LogicTextGenerator.Generate(logic)).ToList();

        string json = JsonSerializer.Serialize(logic.ToDocument());
        var document = JsonSerializer.Deserialize<LogicGraphDocument>(json)!;

        var loaded = new LogicState();
        loaded.LoadFromDocument(document, Array.Empty<Element>());
        var after = Normalize(LogicTextGenerator.Generate(loaded)).ToList();

        Check("round-trip: число нод", logic.Nodes.Count == loaded.Nodes.Count,
            $"{logic.Nodes.Count} → {loaded.Nodes.Count}");
        Check("round-trip: состав нод",
            logic.Nodes.Select(node => node.Kind).OrderBy(kind => kind)
                .SequenceEqual(loaded.Nodes.Select(node => node.Kind).OrderBy(kind => kind)));
        Check("round-trip: строки логики",
            before.SequenceEqual(after),
            string.Join(" | ", before.Except(after)) + " / " + string.Join(" | ", after.Except(before)));
    }

    private static void TestImport()
    {
        const string text = """
            DASH_RPM=ADC.1;
            CAN1_CHANNEL.1=STD_ID:0x102|BYTE_ORDER:LS|START_POS:0|DATA_TYPE:U16|MULTIPLIER:1|DIVIDER:1|OFFSET:0|DATA_MASK:0xFFFFFFFF;
            AXIS.1=0|1;
            AXIS.2=0|1;
            CONVERT.1=INPUT:ADC.1|AXIS_X:1|AXIS_Y:2;
            COMPARE.1=ADC.1>0|0;
            AND.1=HI|HI;
            OR.1=HI|LO;
            NOT.1=HI;
            CHECK_BIT.1=INPUT:ADC.1|BIT:3;
            TIM.1=HI:200|LO:R|ENABLE:HI;
            COUNTER.1=UP:DI.1|DOWN_F:DI.2|RESET_F:NULL|DEF:1|MIN:0|MAX:2|TYPE:LIMIT|REMEMBER:1;
            LOGGER_SETUP=ENABLE:HI;
            LOGGER_ITEM=NAME:"RPM"|UNIT:"rpm"|RATE:20|DATA_TYPE:U16|INPUT:ADC.1|DECIMAL:0|MIN:0|MAX:10000;
            WIFI_SETUP=MODE:AP|SSID:"TDG"|PASSWORD:"12345678"|CHANNEL:6|IP:"192.168.4.1";
            END;
            """;

        var parsed = new ScrParser().Parse(text);
        var diagnostics = new List<ScrDiagnostic>();
        var graph = new ScrLogicImporter().Import(parsed.Statements, diagnostics);

        Check("импорт: граф создан", graph is not null);

        if (graph is null)
            return;

        var logic = new LogicState();
        logic.LoadFromDocument(graph, Array.Empty<Element>());

        Check("импорт: нет ошибок",
            diagnostics.All(item => !item.IsError),
            string.Join(" | ", diagnostics.Select(item => item.Message)));

        Check("импорт: DASH", HasLine(logic, "DASH_RPM=ADC.1;"));
        Check("импорт: CAN", HasLine(logic, "CAN1_CHANNEL.1="));
        Check("импорт: CONVERT", HasLine(logic, "CONVERT.1=INPUT:ADC.1|AXIS_X:1|AXIS_Y:2;"));
        Check("импорт: COMPARE", HasLine(logic, "COMPARE.1=ADC.1>0|0;"));
        Check("импорт: AND", HasLine(logic, "AND.1=HI|HI;"));
        Check("импорт: OR", HasLine(logic, "OR.1=HI|LO;"));
        Check("импорт: NOT", HasLine(logic, "NOT.1=HI;"));
        Check("импорт: CHECK_BIT", HasLine(logic, "CHECK_BIT.1=INPUT:ADC.1|BIT:3;"));
        Check("импорт: TIM", HasLine(logic, "TIM.1=HI:200|LO:R|ENABLE:HI;"));
        Check("импорт: COUNTER", HasLine(logic,
            "COUNTER.1=UP:DI.1|DOWN_F:DI.2|RESET_F:NULL|DEF:1|MIN:0|MAX:2|TYPE:LIMIT|REMEMBER:1;"));
        Check("импорт: LOGGER_SETUP", HasLine(logic, "LOGGER_SETUP=ENABLE:HI;"));
        Check("импорт: LOGGER_ITEM", HasLine(logic, "LOGGER_ITEM=NAME:\"RPM\""));
        Check("импорт: WIFI", HasLine(logic, "WIFI_SETUP="));
    }

    private static void TestDuplicateAndDelete()
    {
        var logic = new LogicState();
        var timer = Add(logic, LogicNodeKind.Timer);
        Connect(logic, Add(logic, LogicNodeKind.ConstantTrue), timer, LogicState.EnablePortId);

        int nodes = logic.Nodes.Count;
        var copy = logic.DuplicateNode(timer);

        Check("дубликат создан", copy is not null && logic.Nodes.Count == nodes + 1);
        Check("дубликат без связей",
            copy is not null &&
            !logic.Connections.Any(connection => connection.SourceNodeId == copy.Id));

        Check("удаление свободной ноды", copy is not null && logic.DeleteNode(copy));
        Check("удаление уменьшает граф", logic.Nodes.Count == nodes);

        Check("удаление связанной ноды", logic.DeleteNode(timer));
        Check("связи удалены",
            !logic.Connections.Any(connection => connection.TargetNodeId == timer.Id));
    }

    private static void TestDocuments()
    {
        var logic = new LogicState();
        int changed = 0;
        int refreshed = 0;
        logic.Changed += (_, _) => changed++;
        logic.Refreshed += (_, _) => refreshed++;

        var digit = new DigitElement
        {
            Id = "el_test",
            Name = "Speed"
        };

        logic.Reconcile(new[] { digit });

        var sink = logic.FindElementNode("el_test");
        Check("reconcile: нода элемента", sink is not null);
        Check("reconcile: два входа", sink?.Inputs.Count == 2);
        Check("reconcile: ENABLE",
            logic.HasDirectInput(sink!, LogicState.EnablePortId));
        Check("reconcile: INPUT",
            logic.HasDirectInput(sink!, LogicState.InputPortId));
        Check("reconcile: выражение в элементе", digit.Input == "ADC.1");
        Check("reconcile: событие", refreshed > 0);

        var document = logic.ToDocument();
        Check("документ: ID элемента", document.ElementIds.Contains("el_test"));

        digit.Name = "Speed 2";
        Check("переименование: заголовок", sink?.Title == "Speed 2 (стр. 1)");
        Check("переименование: событие", refreshed > 1);

        logic.NotifyChanged();
        Check("NotifyChanged: Changed", changed > 0);

        var loaded = new LogicState();
        loaded.LoadFromDocument(document, new[] { digit });
        Check("загрузка: нода элемента", loaded.FindElementNode("el_test") is not null);
        Check("загрузка: выражение",
            loaded.GetInputExpression(
                loaded.FindElementNode("el_test")!,
                LogicState.InputPortId) == "ADC.1");

        logic.Clear();
        Check("очистка: ноды", logic.Nodes.Count == 0);
        Check("очистка: связи", logic.Connections.Count == 0);
        Check("очистка: элементы", logic.ToDocument().ElementIds.Count == 0);

        var suspended = new LogicState();
        suspended.BeginLoad();
        suspended.Reconcile(new[] { digit });
        Check("BeginLoad: reconcile пропущен", suspended.Nodes.Count == 0);
        suspended.EndLoad();
        suspended.Reconcile(new[] { digit });
        Check("EndLoad: reconcile работает", suspended.FindElementNode("el_test") is not null);
    }

    private static LogicState BuildFullGraph()
    {
        var logic = new LogicState();

        Add(logic, LogicNodeKind.ConstantTrue);
        Add(logic, LogicNodeKind.ConstantFalse);
        Add(logic, LogicNodeKind.IgnitionSt);
        Add(logic, LogicNodeKind.AlarmSignal);
        Add(logic, LogicNodeKind.Di);
        Add(logic, LogicNodeKind.Data);
        Add(logic, LogicNodeKind.TimeHHMM);
        Add(logic, LogicNodeKind.TimeHHMMSS);
        Add(logic, LogicNodeKind.Gps);
        Add(logic, LogicNodeKind.Can1Channel);
        Add(logic, LogicNodeKind.Can2Channel);
        Add(logic, LogicNodeKind.Axis);

        var convert = Add(logic, LogicNodeKind.Convert);
        Connect(logic, Add(logic, LogicNodeKind.Adc), convert, LogicState.InputPortId);
        Connect(logic, Add(logic, LogicNodeKind.Axis), convert, LogicState.AxisXPortId);
        Connect(logic, Add(logic, LogicNodeKind.Axis), convert, LogicState.AxisYPortId);

        Add(logic, LogicNodeKind.Compare);

        var and = Add(logic, LogicNodeKind.And);
        Connect(logic, Add(logic, LogicNodeKind.ConstantTrue), and, LogicState.GetGateInputPortId(1));
        Connect(logic, Add(logic, LogicNodeKind.ConstantTrue), and, LogicState.GetGateInputPortId(2));

        var or = Add(logic, LogicNodeKind.Or);
        Connect(logic, Add(logic, LogicNodeKind.ConstantTrue), or, LogicState.GetGateInputPortId(1));
        Connect(logic, Add(logic, LogicNodeKind.ConstantFalse), or, LogicState.GetGateInputPortId(2));

        var not = Add(logic, LogicNodeKind.Not);
        Connect(logic, Add(logic, LogicNodeKind.ConstantTrue), not, LogicState.InputPortId);

        var checkBit = Add(logic, LogicNodeKind.CheckBit);
        Connect(logic, Add(logic, LogicNodeKind.Adc), checkBit, LogicState.InputPortId);

        var timer = Add(logic, LogicNodeKind.Timer);
        Connect(logic, Add(logic, LogicNodeKind.ConstantTrue), timer, LogicState.EnablePortId);

        var counter = Add(logic, LogicNodeKind.Counter);
        Connect(logic, Add(logic, LogicNodeKind.Di), counter, LogicState.UpPortId);

        var loggerSetup = Add(logic, LogicNodeKind.LoggerSetup);
        Connect(logic, Add(logic, LogicNodeKind.ConstantTrue), loggerSetup, LogicState.EnablePortId);

        var loggerItem = Add(logic, LogicNodeKind.LoggerItem);
        Connect(logic, Add(logic, LogicNodeKind.Adc), loggerItem, LogicState.InputPortId);

        Add(logic, LogicNodeKind.Wifi);

        var dash = Add(logic, LogicNodeKind.Dash);
        Connect(logic, Add(logic, LogicNodeKind.Adc), dash, LogicState.InputPortId);

        return logic;
    }

    private static LogicNode Add(LogicState logic, LogicNodeKind kind) =>
        logic.AddInputNode(kind, 10, 10);

    private static LogicNode Find(LogicState logic, LogicNodeKind kind) =>
        logic.Nodes.First(node => node.Kind == kind);

    private static bool HasPort(LogicNode node, string portId) =>
        node.Inputs.Any(port => port.Id == portId);

    private static void Connect(
        LogicState logic,
        LogicNode source,
        LogicNode target,
        string portId)
    {
        var port = target.Inputs.First(item => item.Id == portId);
        logic.Connect(source, source.Outputs[0], target, port);
    }

    private static bool TrySetTimer(
        LogicState logic,
        LogicNode node,
        string key,
        string value)
    {
        var field = node.Fields.First(item => item.Key == key);
        return logic.TrySetTimerField(node, field, value, out _);
    }

    private static void SetTimer(
        LogicState logic,
        LogicNode node,
        string key,
        string value)
    {
        if (!TrySetTimer(logic, node, key, value))
            Fail($"{node.Title}.{key} = {value}");
    }

    private static bool TrySetCounter(
        LogicState logic,
        LogicNode node,
        string key,
        string value)
    {
        var field = node.Fields.First(item => item.Key == key);
        return logic.TrySetCounterField(node, field, value, out _);
    }

    private static void SetCounter(
        LogicState logic,
        LogicNode node,
        string key,
        string value)
    {
        if (!TrySetCounter(logic, node, key, value))
            Fail($"{node.Title}.{key} = {value}");
    }

    private static void SetAxisNumber(LogicState logic, LogicNode node, int number)
    {
        var field = node.Fields.First(item => item.Key == AxisCatalog.NumberKey);
        if (!logic.TrySetAxisField(node, field, number.ToString(), out string error))
            Fail($"AXIS.{number}: {error}");
    }

    private static IEnumerable<string> Normalize(IEnumerable<string> lines) =>
        lines
            .Select(line =>
            {
                int comment = line.IndexOf("//", StringComparison.Ordinal);
                return (comment >= 0 ? line[..comment] : line).Trim();
            })
            .Where(line => line.Length > 0)
            .OrderBy(line => line, StringComparer.Ordinal);

    private static bool HasLine(LogicState logic, string prefix) =>
        LogicTextGenerator.Generate(logic)
            .Any(line => line.StartsWith(prefix, StringComparison.Ordinal));

    private static void Run(string name, Action test)
    {
        Console.WriteLine();
        Console.WriteLine($"== {name} ==");

        try
        {
            test();
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex);
            Fail($"{name}: {ex.GetType().Name}: {ex.Message}");
        }
    }

    private static void Check(string name, bool condition, string? message = null)
    {
        _checks++;

        if (condition)
            return;

        Fail(message is null ? name : $"{name}: {message}");
    }

    private static void Fail(string message)
    {
        _failures++;
        Console.WriteLine($"  FAIL {message}");
    }
}
