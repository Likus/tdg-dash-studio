// ============================================================================
// LogicEditorWindow.axaml.Part5.cs
// ============================================================================
// Часть partial-класса LogicEditorWindow.
//
// Автор: Likus
// 18.11.2026
// ============================================================================

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using tdg_dash_studio.Models;
using tdg_dash_studio.Models.Logic;
using tdg_dash_studio.Services.Export;
using tdg_dash_studio.ViewModels;

namespace tdg_dash_studio.Views
{
    public partial class LogicEditorWindow : Window
    {
        private static IBrush GetPortBrush(LogicNodeKind kind) => kind switch
        {
            LogicNodeKind.ConstantTrue => PortLogical,
            LogicNodeKind.ConstantFalse => PortLogical,
            LogicNodeKind.IgnitionSt => PortLogical,
            LogicNodeKind.AlarmSignal => PortLogical,
            LogicNodeKind.Laptime => PortNumeric,
            LogicNodeKind.Wifi => PortAny,
            LogicNodeKind.Adc => PortNumeric,
            LogicNodeKind.Di => PortLogical,
            LogicNodeKind.Data or LogicNodeKind.TimeHHMM or LogicNodeKind.TimeHHMMSS =>
                PortNumeric,
            LogicNodeKind.Dash => PortNumeric,
            LogicNodeKind.Can1Channel or LogicNodeKind.Can2Channel => PortNumeric,
            LogicNodeKind.Axis => PortAxis,
            LogicNodeKind.Convert => PortNumeric,
            LogicNodeKind.Timer => PortLogical,
            LogicNodeKind.Counter => PortNumeric,
            LogicNodeKind.CanStream => PortNumeric,
            LogicNodeKind.Can1Out or LogicNodeKind.Can2Out => PortAny,
            LogicNodeKind.Peak => PortNumeric,
            LogicNodeKind.Math => PortNumeric,
            LogicNodeKind.Memory => PortNumeric,
            LogicNodeKind.Led or LogicNodeKind.TvSetup => PortAny,
            LogicNodeKind.Compare or LogicNodeKind.And or
                LogicNodeKind.Or or LogicNodeKind.Not or
                LogicNodeKind.CheckBit => PortLogical,
            LogicNodeKind.LoggerSetup => PortLogical,
            LogicNodeKind.LoggerItem => PortNumeric,
            _ => kind == LogicNodeKind.Gps ? PortNumeric : PortAny
        };
    }
}
