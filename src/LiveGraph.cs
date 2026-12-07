using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace TaskManagerPro
{
    /// <summary>
    /// Hardware-accelerated WPF clone of Windows 11 Task Manager's live scrolling telemetry graph.
    /// Supports sparkline mode, full scrolling grid mode, kernel-time fill overlay, and dashed secondary curves (Send / Write).
    /// </summary>
    public class TaskGraphControl : FrameworkElement
    {
        private double[] _primary = new double[60];
        private double[] _secondary = null;
        private double _maxValue = 100.0;
        private long _gridTick = 0;

        public Color StrokeColor { get; set; }
        public Color FillColor { get; set; }
        public Color SecondaryColor { get; set; }
        public Color BorderColor { get; set; }
        public bool ShowGrid { get; set; }
        public bool SecondaryIsFilledOverlay { get; set; }
        public bool SecondaryIsDashedLine { get; set; }
        public double StrokeThickness { get; set; }

        public TaskGraphControl()
        {
            StrokeColor = Theme.C_CpuStroke;
            FillColor = Theme.C_CpuFill;
            SecondaryColor = Theme.C_CpuKernel;
            BorderColor = Theme.C_CpuBorder;
            ShowGrid = true;
            StrokeThickness = 1.4;
            SnapsToDevicePixels = true;
            ClipToBounds = true;
        }

        public void SetData(double[] primary, double[] secondary, double maxValue, long tick)
        {
            _primary = primary ?? new double[60];
            _secondary = secondary;
            _maxValue = maxValue > 0 ? maxValue : 100.0;
            _gridTick = tick;
            InvalidateVisual();
        }

        public void SetColors(Color stroke, Color fill, Color border, Color secondary)
        {
            StrokeColor = stroke;
            FillColor = fill;
            BorderColor = border;
            SecondaryColor = secondary;
            InvalidateVisual();
        }

        protected override void OnRender(DrawingContext dc)
        {
            double w = ActualWidth;
            double h = ActualHeight;
            if (w <= 2 || h <= 2) return;

            // 1. Dark Graph Background
            dc.DrawRectangle(Theme.BgGraph, null, new Rect(0, 0, w, h));

            double innerX = 0.5;
            double innerY = 0.5;
            double innerW = Math.Max(1, w - 1.0);
            double innerH = Math.Max(1, h - 1.0);

            // 2. Smooth Scrolling Task Manager Grid Lines
            if (ShowGrid)
            {
                Pen gridPen = new Pen(new SolidColorBrush(Color.FromRgb(0x28, 0x28, 0x28)), 1.0);
                gridPen.Freeze();

                // Horizontal lines (4 divisions = 25%, 50%, 75%)
                int hDivs = innerH > 120 ? 5 : 4;
                for (int i = 1; i < hDivs; i++)
                {
                    double y = Math.Floor(innerY + (innerH * i / (double)hDivs)) + 0.5;
                    dc.DrawLine(gridPen, new Point(innerX, y), new Point(innerX + innerW, y));
                }

                // Vertical lines scrolling right-to-left (each 6-second interval = 10% of 60s!)
                int points = Math.Max(2, _primary.Length);
                double stepPx = innerW / (double)(points - 1);
                int ticksPerCol = 6;
                double colWidth = stepPx * ticksPerCol;
                if (colWidth > 8)
                {
                    double shift = ((_gridTick % ticksPerCol) * stepPx);
                    for (double x = innerX + innerW - shift; x > innerX + 1; x -= colWidth)
                    {
                        double snapped = Math.Floor(x) + 0.5;
                        dc.DrawLine(gridPen, new Point(snapped, innerY), new Point(snapped, innerY + innerH));
                    }
                }
            }

            // 3. Draw Primary Area + Stroke
            if (_primary != null && _primary.Length >= 2)
            {
                DrawSeries(dc, _primary, innerX, innerY, innerW, innerH, StrokeColor, FillColor, false, true);
            }

            // 4. Draw Secondary Series (Kernel fill overlay OR Dashed line for Send/Write)
            if (_secondary != null && _secondary.Length >= 2)
            {
                if (SecondaryIsFilledOverlay)
                {
                    Color kernStroke = Color.FromArgb(0xB0, StrokeColor.R, StrokeColor.G, StrokeColor.B);
                    DrawSeries(dc, _secondary, innerX, innerY, innerW, innerH, kernStroke, SecondaryColor, false, true);
                }
                else if (SecondaryIsDashedLine)
                {
                    DrawSeries(dc, _secondary, innerX, innerY, innerW, innerH, SecondaryColor, Colors.Transparent, true, false);
                }
            }

            // 5. Crisp Outer Border (tinted with hardware accent like Windows 11 Task Manager!)
            Pen borderPen = new Pen(new SolidColorBrush(BorderColor), 1.0);
            borderPen.Freeze();
            dc.DrawRectangle(null, borderPen, new Rect(0.5, 0.5, w - 1.0, h - 1.0));
        }

        private void DrawSeries(DrawingContext dc, double[] values, double x0, double y0, double w, double h,
            Color strokeCol, Color fillCol, bool dashed, bool drawFill)
        {
            int n = values.Length;
            double dx = w / (double)(n - 1);
            double bottom = y0 + h;

            StreamGeometry lineGeom = new StreamGeometry();
            StreamGeometry fillGeom = drawFill ? new StreamGeometry() : null;

            Point firstPt = new Point(x0, MapY(values[0], y0, h));

            using (StreamGeometryContext lc = lineGeom.Open())
            {
                lc.BeginFigure(firstPt, false, false);
                for (int i = 1; i < n; i++)
                {
                    double px = x0 + i * dx;
                    double py = MapY(values[i], y0, h);
                    lc.LineTo(new Point(px, py), true, false);
                }
            }
            lineGeom.Freeze();

            if (drawFill && fillCol.A > 0)
            {
                using (StreamGeometryContext fc = fillGeom.Open())
                {
                    fc.BeginFigure(new Point(x0, bottom), true, true);
                    fc.LineTo(firstPt, false, false);
                    for (int i = 1; i < n; i++)
                    {
                        double px = x0 + i * dx;
                        double py = MapY(values[i], y0, h);
                        fc.LineTo(new Point(px, py), false, false);
                    }
                    fc.LineTo(new Point(x0 + w, bottom), false, false);
                }
                fillGeom.Freeze();

                SolidColorBrush fb = new SolidColorBrush(fillCol);
                fb.Freeze();
                dc.DrawGeometry(fb, null, fillGeom);
            }

            SolidColorBrush sb = new SolidColorBrush(strokeCol);
            sb.Freeze();
            Pen pen = new Pen(sb, StrokeThickness);
            if (dashed)
                pen.DashStyle = new DashStyle(new double[] { 3.0, 2.5 }, 0);
            pen.LineJoin = PenLineJoin.Round;
            pen.Freeze();
            dc.DrawGeometry(null, pen, lineGeom);
        }

        private double MapY(double val, double y0, double h)
        {
            double ratio = val / _maxValue;
            if (ratio < 0) ratio = 0;
            if (ratio > 1) ratio = 1;
            // Keep top 1px visible even at 100%
            return y0 + h - (ratio * (h - 1.5)) - 0.5;
        }
    }

    /// <summary>
    /// Exact Windows 11 Task Manager Memory Composition horizontal bar (In Use | Modified | Standby | Free).
    /// </summary>
    public class MemoryCompositionBar : FrameworkElement
    {
        private double _inUseMB = 1;
        private double _modifiedMB = 0;
        private double _standbyMB = 0;
        private double _freeMB = 1;

        public MemoryCompositionBar()
        {
            Height = 28;
            SnapsToDevicePixels = true;
        }

        public void SetBreakdown(double inUseMB, double modifiedMB, double standbyMB, double freeMB)
        {
            _inUseMB = Math.Max(0, inUseMB);
            _modifiedMB = Math.Max(0, modifiedMB);
            _standbyMB = Math.Max(0, standbyMB);
            _freeMB = Math.Max(0, freeMB);
            ToolTip = string.Format(
                "In use: {0:0.0} GB\nModified: {1:0} MB\nStandby: {2:0.0} GB\nFree: {3:0.0} GB",
                _inUseMB / 1024.0, _modifiedMB, _standbyMB / 1024.0, _freeMB / 1024.0);
            InvalidateVisual();
        }

        protected override void OnRender(DrawingContext dc)
        {
            double w = ActualWidth;
            double h = ActualHeight;
            if (w <= 2 || h <= 2) return;

            double total = _inUseMB + _modifiedMB + _standbyMB + _freeMB;
            if (total <= 0) total = 1;

            dc.DrawRectangle(Theme.BgGraph, null, new Rect(0, 0, w, h));

            double x = 1;
            double innerW = Math.Max(1, w - 2);
            double innerH = Math.Max(1, h - 2);

            double wUse = innerW * (_inUseMB / total);
            double wMod = innerW * (_modifiedMB / total);
            double wStd = innerW * (_standbyMB / total);

            SolidColorBrush bUse = Theme.Brush(Color.FromArgb(0x90, 0x9E, 0x52, 0xC4));
            SolidColorBrush bMod = Theme.Brush(Color.FromArgb(0xC0, 0xC2, 0x7A, 0xE8));
            SolidColorBrush bStd = Theme.Brush(Color.FromArgb(0x38, 0x9E, 0x52, 0xC4));

            if (wUse > 0.5)
            {
                dc.DrawRectangle(bUse, null, new Rect(x, 1, wUse, innerH));
                x += wUse;
            }
            if (wMod > 0.5)
            {
                dc.DrawRectangle(bMod, null, new Rect(x, 1, Math.Max(2, wMod), innerH));
                x += Math.Max(2, wMod);
            }
            if (wStd > 0.5)
            {
                double avail = Math.Max(0, innerW + 1 - x);
                dc.DrawRectangle(bStd, null, new Rect(x, 1, Math.Min(avail, wStd), innerH));
            }

            Pen bp = new Pen(Theme.Brush(Theme.C_MemBorder), 1.0);
            bp.Freeze();
            dc.DrawRectangle(null, bp, new Rect(0.5, 0.5, w - 1, h - 1));
        }
    }
}
