// ============================================================================
// SimulationTests
// ============================================================================
// Симуляция ADC/DI/DASH и подстановка значений в предпросмотр элементов.
//
// Автор: Likus
// 28.11.2026
// ============================================================================

using System;
using tdg_dash_studio.Models;
using tdg_dash_studio.ViewModels;

internal static partial class Program
{
    private static void TestSimulation()
    {
        var editor = new EditorState();

        var bar = new BarTElement
        {
            Name = "Speed",
            Input = "DASH_SPEED",
            PreviewInput = 0
        };

        var digit = new DigitElement
        {
            Name = "Odometer",
            Input = "DASH_ODO",
            PreviewValue = 0
        };

        var adcDigit = new DigitElement
        {
            Name = "AdcValue",
            Input = "ADC.1",
            PreviewValue = 0
        };

        var arrow = new ArrowElement
        {
            Name = "Direction",
            Input = "DI.1",
            PreviewInput = 0
        };

        var alarm = new ArrowElement
        {
            Name = "OilPressureAlarm",
            Input = "ALARM_OILP",
            PreviewInput = 0
        };

        var warning = new TextElement
        {
            Name = "AlarmWarning",
            Text = "ALARM",
            EnableExpression = "ALARM_OILP"
        };

        editor.AddElement(bar);
        editor.AddElement(digit);
        editor.AddElement(adcDigit);
        editor.AddElement(arrow);
        editor.AddElement(alarm);
        editor.AddElement(warning);

        var simulation = new SimulationViewModel(editor, new AssetLibrary());

        simulation.Find("DASH_SPEED")!.Value = 120;
        Check("симуляция: в свёрнутой панели не применяется",
            bar.PreviewInput == 0);

        simulation.SetActive(true);
        Check("симуляция: при раскрытии значения применяются",
            bar.PreviewInput == 120);

        simulation.Find("ADC.1")!.Value = 500;
        simulation.Find("ADC.8")!.Value = 500;
        simulation.Find("DI.1")!.Value = 1;
        simulation.Find("ALARM_OILP")!.Value = 1;

        Check("симуляция: ADC.1 ограничен 5",
            Math.Abs(simulation.Find("ADC.1")!.Value - 5) < 0.001);
        Check("симуляция: ADC.8 ограничен 20",
            Math.Abs(simulation.Find("ADC.8")!.Value - 20) < 0.001);
        Check("симуляция: DASH в BAR_T", bar.PreviewInput == 120);
        Check("симуляция: ADC в DIGT", adcDigit.PreviewValue == 5);
        Check("симуляция: DI в ARROW", arrow.PreviewInput == 1);
        Check("симуляция: ALARM в ARROW", alarm.PreviewInput == 1);
        Check("симуляция: ALARM включает ENABLE", warning.IsEnabledByExpression);

        simulation.Find("ALARM_OILP")!.Value = 0;
        Check("симуляция: ALARM выключает ENABLE",
            !warning.IsEnabledByExpression);
        simulation.Find("ALARM_OILP")!.Value = 1;

        simulation.Find("DASH_ODO")!.Value = 1;
        double digitWidth = digit.Width;
        simulation.Find("DASH_ODO")!.Value = 987654;
        Check("симуляция: ширина DIGT обновляется",
            digit.Width > digitWidth);

        simulation.SetActive(false);
        simulation.Find("ADC.1")!.Value = 42;
        Check("симуляция: после сворачивания не применяется",
            adcDigit.PreviewValue == 5);
        Check("симуляция: ENABLE возвращается при сворачивании",
            warning.IsEnabledByExpression);

        simulation.SetActive(true);
        simulation.Reset();

        Check("симуляция: сброс BAR_T", bar.PreviewInput == 0);
        Check("симуляция: сброс DIGT", digit.PreviewValue == 0);
        Check("симуляция: сброс ADC в DIGT", adcDigit.PreviewValue == 0);
        Check("симуляция: сброс ARROW", arrow.PreviewInput == 0);
        Check("симуляция: сброс ALARM", alarm.PreviewInput == 0);
        Check("симуляция: сброс ALARM в ENABLE",
            !warning.IsEnabledByExpression);

        simulation.Dispose();
    }
}
