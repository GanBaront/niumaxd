using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace NiuMa
{
    public partial class MainWindow
    {
        const string EyeOutline = "M1,10 Q10,-3 19,10 Q10,23 1,10 Z " +
            "M13,10 A3,3 0 1 1 7,10 A3,3 0 1 1 13,10 Z";
        static readonly Geometry OpenEye = Geometry.Parse(EyeOutline);
        static readonly Geometry HiddenEye = Geometry.Parse(EyeOutline + " M2,2 L18,18");

        Button CreateEyeButton()
        {
            var button = Ui.IconButton("", "", ToggleMask);
            button.Content = new Path
            {
                Width = 20, Height = 20, Stroke = Ui.Ink, StrokeThickness = 1.65,
                StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round,
                StrokeLineJoin = PenLineJoin.Round
            };
            return button;
        }

        static void SetEyeState(Button button, bool masked)
        {
            ((Path)button.Content).Data = masked ? HiddenEye : OpenEye;
            button.ToolTip = (masked ? "显示金额" : "隐藏金额") + " (Ctrl+Alt+H)";
            System.Windows.Automation.AutomationProperties.SetName(button, (string)button.ToolTip);
        }
    }
}
