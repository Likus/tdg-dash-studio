// ============================================================================
// LogicEditorWindow.Brushes.cs
// ============================================================================
// ????? ? ???????? ??? ??????: ???, ?????, ?????? ? ???????????? ???????.
//
// ?????: Likus
// 28.11.2026
// ============================================================================

using Avalonia.Controls;
using Avalonia.Media;
using tdg_dash_studio.Models.Logic;

namespace tdg_dash_studio.Views
{
    public partial class LogicEditorWindow : Window
    {
            private static IBrush GetNodeBackground(LogicNode node) => node.Kind switch
            {
                LogicNodeKind.ConstantTrue => TrueBackground,
                LogicNodeKind.ConstantFalse => FalseBackground,
                LogicNodeKind.IgnitionSt => IgnitionBackground,
                LogicNodeKind.AlarmSignal => AlarmBackground,
                LogicNodeKind.Adc => AdcBackground,
                LogicNodeKind.Di => DiBackground,
                LogicNodeKind.Data or LogicNodeKind.TimeHHMM or LogicNodeKind.TimeHHMMSS =>
                    SystemBackground,
                LogicNodeKind.Dash => DashBackground,
                LogicNodeKind.Can1Channel or LogicNodeKind.Can2Channel => CanBackground,
                LogicNodeKind.Axis => AxisBackground,
                LogicNodeKind.Convert => ConvertBackground,
                LogicNodeKind.Timer => TimerBackground,
                LogicNodeKind.Counter => CounterBackground,
                LogicNodeKind.Compare or LogicNodeKind.And or
                    LogicNodeKind.Or or LogicNodeKind.Not or
                    LogicNodeKind.CheckBit => GateBackground,
                LogicNodeKind.LoggerSetup or LogicNodeKind.LoggerItem =>
                    LoggerBackground,
                LogicNodeKind.Wifi => WifiBackground,
                LogicNodeKind.CanStream or LogicNodeKind.Can1Out or
                    LogicNodeKind.Can2Out => CanBackground,
                LogicNodeKind.Peak => TimerBackground,
                LogicNodeKind.Math => ConvertBackground,
                LogicNodeKind.Memory => CounterBackground,
                LogicNodeKind.Led => TrueBackground,
                LogicNodeKind.TvSetup => WifiBackground,
                LogicNodeKind.ElementSink => SinkBackground,
                _ => node.Kind == LogicNodeKind.Gps ? GpsBackground : NodeBackground
            };

            private static IBrush GetNodeBorder(LogicNode node) => node.Kind switch
            {
                LogicNodeKind.ConstantTrue => TrueBorder,
                LogicNodeKind.ConstantFalse => FalseBorder,
                LogicNodeKind.IgnitionSt => IgnitionBorder,
                LogicNodeKind.AlarmSignal => AlarmBorder,
                LogicNodeKind.Adc => AdcBorder,
                LogicNodeKind.Di => DiBorder,
                LogicNodeKind.Data or LogicNodeKind.TimeHHMM or LogicNodeKind.TimeHHMMSS =>
                    SystemBorder,
                LogicNodeKind.Dash => DashBorder,
                LogicNodeKind.Can1Channel or LogicNodeKind.Can2Channel => CanBorder,
                LogicNodeKind.Axis => AxisBorder,
                LogicNodeKind.Convert => ConvertBorder,
                LogicNodeKind.Timer => TimerBorder,
                LogicNodeKind.Counter => CounterBorder,
                LogicNodeKind.Compare or LogicNodeKind.And or
                    LogicNodeKind.Or or LogicNodeKind.Not or
                    LogicNodeKind.CheckBit => GateBorder,
                LogicNodeKind.LoggerSetup or LogicNodeKind.LoggerItem =>
                    LoggerBorder,
                LogicNodeKind.Wifi => WifiBorder,
                LogicNodeKind.CanStream or LogicNodeKind.Can1Out or
                    LogicNodeKind.Can2Out => CanBorder,
                LogicNodeKind.Peak => TimerBorder,
                LogicNodeKind.Math => ConvertBorder,
                LogicNodeKind.Memory => CounterBorder,
                LogicNodeKind.Led => TrueBorder,
                LogicNodeKind.TvSetup => WifiBorder,
                LogicNodeKind.ElementSink => SinkBorder,
                _ => node.Kind == LogicNodeKind.Gps ? GpsBorder : NodeBorder
            };

            private static IBrush GetNodeAccent(LogicNode node) => node.Kind switch
            {
                LogicNodeKind.ConstantTrue => PortLogical,
                LogicNodeKind.ConstantFalse => FalseBorder,
                LogicNodeKind.IgnitionSt => IgnitionBorder,
                LogicNodeKind.AlarmSignal => AlarmBorder,
                LogicNodeKind.Adc => AdcBorder,
                LogicNodeKind.Di => DiBorder,
                LogicNodeKind.Data or LogicNodeKind.TimeHHMM or LogicNodeKind.TimeHHMMSS =>
                    SystemBorder,
                LogicNodeKind.Dash => DashBorder,
                LogicNodeKind.Can1Channel or LogicNodeKind.Can2Channel => CanBorder,
                LogicNodeKind.Axis => AxisBorder,
                LogicNodeKind.Convert => ConvertBorder,
                LogicNodeKind.Timer => TimerBorder,
                LogicNodeKind.Counter => CounterBorder,
                LogicNodeKind.Compare or LogicNodeKind.And or
                    LogicNodeKind.Or or LogicNodeKind.Not or
                    LogicNodeKind.CheckBit => GateBorder,
                LogicNodeKind.LoggerSetup or LogicNodeKind.LoggerItem =>
                    LoggerBorder,
                LogicNodeKind.Wifi => WifiBorder,
                LogicNodeKind.CanStream or LogicNodeKind.Can1Out or
                    LogicNodeKind.Can2Out => CanBorder,
                LogicNodeKind.Peak => TimerBorder,
                LogicNodeKind.Math => ConvertBorder,
                LogicNodeKind.Memory => CounterBorder,
                LogicNodeKind.Led => TrueBorder,
                LogicNodeKind.TvSetup => WifiBorder,
                LogicNodeKind.ElementSink => SinkBorder,
                _ => node.Kind == LogicNodeKind.Gps ? GpsBorder : NodeBorder
            };

            /// <summary>
            /// Свечение выбранной ноды и связанных экземпляров DASH.
            /// </summary>
            private static BoxShadows GetNodeGlow(bool isSelected, bool isSharedPeer)
            {
                if (isSelected)
                {
                    return new BoxShadows(new BoxShadow
                    {
                        Blur = 14,
                        Spread = 2,
                        Color = Color.Parse("#AAFFD166")
                    });
                }

                if (isSharedPeer)
                {
                    return new BoxShadows(new BoxShadow
                    {
                        Blur = 10,
                        Spread = 1,
                        Color = Color.Parse("#66E0C8FF")
                    });
                }

                return default;
            }

            private static IBrush GetBackground(LogicNodeKind kind) => kind switch
            {
                LogicNodeKind.ConstantTrue => TrueBackground,
                LogicNodeKind.ConstantFalse => FalseBackground,
                LogicNodeKind.IgnitionSt => IgnitionBackground,
                LogicNodeKind.AlarmSignal => AlarmBackground,
                LogicNodeKind.Adc => AdcBackground,
                LogicNodeKind.Di => DiBackground,
                LogicNodeKind.Data or LogicNodeKind.TimeHHMM or LogicNodeKind.TimeHHMMSS =>
                    SystemBackground,
                LogicNodeKind.Dash => DashBackground,
                LogicNodeKind.Can1Channel or LogicNodeKind.Can2Channel => CanBackground,
                LogicNodeKind.Axis => AxisBackground,
                LogicNodeKind.Convert => ConvertBackground,
                LogicNodeKind.Timer => TimerBackground,
                LogicNodeKind.Counter => CounterBackground,
                LogicNodeKind.Compare or LogicNodeKind.And or
                    LogicNodeKind.Or or LogicNodeKind.Not or
                    LogicNodeKind.CheckBit => GateBackground,
                LogicNodeKind.LoggerSetup or LogicNodeKind.LoggerItem =>
                    LoggerBackground,
                LogicNodeKind.Wifi => WifiBackground,
                LogicNodeKind.CanStream or LogicNodeKind.Can1Out or
                    LogicNodeKind.Can2Out => CanBackground,
                LogicNodeKind.Peak => TimerBackground,
                LogicNodeKind.Math => ConvertBackground,
                LogicNodeKind.Memory => CounterBackground,
                LogicNodeKind.Led => TrueBackground,
                LogicNodeKind.TvSetup => WifiBackground,
                _ => kind == LogicNodeKind.Gps ? GpsBackground : NodeBackground
            };

            private static IBrush GetBorder(LogicNodeKind kind) => kind switch
            {
                LogicNodeKind.ConstantTrue => TrueBorder,
                LogicNodeKind.ConstantFalse => FalseBorder,
                LogicNodeKind.IgnitionSt => IgnitionBorder,
                LogicNodeKind.AlarmSignal => AlarmBorder,
                LogicNodeKind.Adc => AdcBorder,
                LogicNodeKind.Di => DiBorder,
                LogicNodeKind.Data or LogicNodeKind.TimeHHMM or LogicNodeKind.TimeHHMMSS =>
                    SystemBorder,
                LogicNodeKind.Dash => DashBorder,
                LogicNodeKind.Can1Channel or LogicNodeKind.Can2Channel => CanBorder,
                LogicNodeKind.Axis => AxisBorder,
                LogicNodeKind.Convert => ConvertBorder,
                LogicNodeKind.Timer => TimerBorder,
                LogicNodeKind.Counter => CounterBorder,
                LogicNodeKind.Compare or LogicNodeKind.And or
                    LogicNodeKind.Or or LogicNodeKind.Not or
                    LogicNodeKind.CheckBit => GateBorder,
                LogicNodeKind.LoggerSetup or LogicNodeKind.LoggerItem =>
                    LoggerBorder,
                LogicNodeKind.Wifi => WifiBorder,
                LogicNodeKind.CanStream or LogicNodeKind.Can1Out or
                    LogicNodeKind.Can2Out => CanBorder,
                LogicNodeKind.Peak => TimerBorder,
                LogicNodeKind.Math => ConvertBorder,
                LogicNodeKind.Memory => CounterBorder,
                LogicNodeKind.Led => TrueBorder,
                LogicNodeKind.TvSetup => WifiBorder,
                _ => kind == LogicNodeKind.Gps ? GpsBorder : NodeBorder
            };
    }
}
