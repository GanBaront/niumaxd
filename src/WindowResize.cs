using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace NiuMa
{
    public partial class MainWindow
    {
        Vector _resizeEdge;
        Rect _resizeBounds;
        Point _resizeOrigin;
        double _resizeZoom;
        Matrix _fromPixels;

        // 在可见圆角矩形内判断，窗口外侧还有一圈阴影留白。
        Vector ResizeEdge(Point p)
        {
            if (_s.Mini || _s.ClickThrough) return new Vector();
            double w = _root.ActualWidth, h = _root.ActualHeight;
            double edge = Math.Min(10, Math.Max(5, 7 / _scale.ScaleX));
            double corner = Math.Max(17, edge * 2);
            if (p.X < 0 || p.Y < 0 || p.X > w || p.Y > h) return new Vector();
            double dx = Math.Min(p.X, w - p.X), dy = Math.Min(p.Y, h - p.Y);
            if (dx > edge && dy > edge && (dx > corner || dy > corner))
                return new Vector();
            return new Vector(p.X < corner ? -1 : p.X > w - corner ? 1 : 0,
                              p.Y < corner ? -1 : p.Y > h - corner ? 1 : 0);
        }

        void EnableResize()
        {
            var grip = new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse("M 0,9 L 9,0 M 5,9 L 9,5"),
                Stroke = Ui.B("#649AC5"), StrokeThickness = 1.5,
                StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round,
                HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(0, 0, 6, 6), IsHitTestVisible = false
            };
            grip.SetBinding(VisibilityProperty, new System.Windows.Data.Binding("Visibility") { Source = _full });
            ((System.Windows.Controls.Grid)_root.Child).Children.Add(grip);
            _root.QueryCursor += (o, e) =>
            {
                var edge = _resizeEdge.LengthSquared > 0 ? _resizeEdge : ResizeEdge(e.GetPosition(_root));
                if (edge.LengthSquared == 0) return;
                e.Cursor = edge.X == 0 ? Cursors.SizeNS : edge.Y == 0 ? Cursors.SizeWE :
                    edge.X == edge.Y ? Cursors.SizeNWSE : Cursors.SizeNESW;
                e.Handled = true;
            };
            _root.PreviewMouseLeftButtonDown += (o, e) =>
            {
                var edge = ResizeEdge(e.GetPosition(_root));
                if (edge.LengthSquared == 0 || !_root.CaptureMouse()) return;
                e.Handled = true;
                _resizeEdge = edge;
                _resizeBounds = new Rect(Left, Top, ActualWidth, ActualHeight);
                _resizeOrigin = PointToScreen(e.GetPosition(this));
                _fromPixels = PresentationSource.FromVisual(this).CompositionTarget.TransformFromDevice;
                _resizeZoom = _scale.ScaleX / AutoScale(CurrentWorkArea());
            };
            _root.PreviewMouseMove += (o, e) =>
            {
                if (_resizeEdge.LengthSquared == 0) return;
                ResizeBy(_fromPixels.Transform(PointToScreen(e.GetPosition(this)) - _resizeOrigin));
                e.Handled = true;
            };
            _root.PreviewMouseLeftButtonUp += (o, e) =>
            {
                if (_resizeEdge.LengthSquared == 0) return;
                e.Handled = true;
                _root.ReleaseMouseCapture();
            };
            _root.LostMouseCapture += (o, e) =>
            {
                if (_resizeEdge.LengthSquared == 0) return;
                _resizeEdge = new Vector();
                if (_settingsWin == null) SavePosition();
                else _settingsWin.PreviewZoom(_s.UiZoom);
                Mouse.UpdateCursor();
            };
        }

        void ResizeBy(Vector delta)
        {
            var b = _resizeBounds;
            var edge = _resizeEdge;
            // 将拖动距离投影到原始对角线上，固定对侧边或对角，避免拉伸文字。
            var axis = new Vector(edge.X * b.Width, edge.Y * b.Height);
            double ratio = 1 + Vector.Multiply(delta, axis) / axis.LengthSquared;
            double zoom = Math.Round(Math.Max(0.5, Math.Min(2, _resizeZoom * ratio)), 2);
            if (_s.UiZoom == zoom) return;
            _s.UiZoom = zoom;
            ApplyScale();
            Left = b.Left + (b.Width - ActualWidth) * (1 - edge.X) / 2;
            Top = b.Top + (b.Height - ActualHeight) * (1 - edge.Y) / 2;
            KeepOnScreen();
        }
    }
}
