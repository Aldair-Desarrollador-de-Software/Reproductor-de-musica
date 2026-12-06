using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MinimalPlayer
{
    /// <summary>Panel sin parpadeo.</summary>
    public class DBPanel : Panel
    {
        public DBPanel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }
    }

    public static class Gfx
    {
        public static GraphicsPath Round(RectangleF r, float radius)
        {
            float d = radius * 2;
            var p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
    }

    /// <summary>Barra deslizante minimalista (progreso y volumen).</summary>
    public class SliderBar : Control
    {
        double val;
        bool drag;
        public Color A = Color.FromArgb(124, 77, 255);
        public Color B = Color.FromArgb(255, 64, 129);

        public event EventHandler Changing;   // mientras se arrastra
        public event EventHandler Committed;  // al soltar

        public bool Dragging { get { return drag; } }

        public double Value
        {
            get { return val; }
            set
            {
                if (drag) return;
                val = Math.Max(0, Math.Min(1, value));
                Invalidate();
            }
        }

        public SliderBar()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            Height = 22;
            Cursor = Cursors.Hand;
            TabStop = false;
        }

        void SetFromX(int x)
        {
            val = Math.Max(0, Math.Min(1, (x - 9.0) / Math.Max(1, Width - 18)));
            Invalidate();
            if (Changing != null) Changing(this, EventArgs.Empty);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            drag = true; Capture = true; SetFromX(e.X);
        }
        protected override void OnMouseMove(MouseEventArgs e) { if (drag) SetFromX(e.X); }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (!drag) return;
            drag = false; Capture = false;
            if (Committed != null) Committed(this, EventArgs.Empty);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float x0 = 9, x1 = Width - 9, cy = Height / 2f;
            float w = x1 - x0;
            using (var p = Gfx.Round(new RectangleF(x0, cy - 3, w, 6), 3))
            using (var b = new SolidBrush(Color.FromArgb(48, 48, 70)))
                g.FillPath(b, p);

            float fw = (float)(w * val);
            if (fw > 1)
            {
                var r = new RectangleF(x0, cy - 3, fw, 6);
                using (var p = Gfx.Round(r, 3))
                using (var b = new LinearGradientBrush(new RectangleF(x0, cy - 3, Math.Max(2, w), 6), A, B, 0f))
                    g.FillPath(b, p);
            }
            float tx = x0 + fw;
            float s = drag ? 9 : 7;
            using (var b = new SolidBrush(Color.White))
                g.FillEllipse(b, tx - s, cy - s, s * 2, s * 2);
        }
    }

    public enum BtnKind { Play, Pause, Prev, Next, Shuffle, Repeat }

    /// <summary>Boton redondo dibujado con geometria (sin imagenes).</summary>
    public class RoundButton : Control
    {
        bool hover, down;
        BtnKind kind;
        public Color A = Color.FromArgb(124, 77, 255);
        public Color B = Color.FromArgb(255, 64, 129);
        public bool Filled;
        public bool Active;

        public BtnKind Kind { get { return kind; } set { kind = value; Invalidate(); } }

        public RoundButton(BtnKind k)
        {
            kind = k;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            TabStop = false;
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { down = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            float d = Math.Min(Width, Height) - 2;
            float sc = down ? 0.94f : 1f;
            float cx = Width / 2f, cy = Height / 2f;
            var rect = new RectangleF(cx - d * sc / 2, cy - d * sc / 2, d * sc, d * sc);

            Color fg;
            if (Filled)
            {
                using (var b = new LinearGradientBrush(rect, A, B, 45f))
                    g.FillEllipse(b, rect);
                fg = Color.White;
            }
            else
            {
                if (hover)
                    using (var b = new SolidBrush(Color.FromArgb(40, 40, 62)))
                        g.FillEllipse(b, rect);
                fg = Active ? A : (hover ? Color.White : Color.FromArgb(150, 150, 178));
            }

            float s = d * (Filled ? 0.20f : 0.17f);
            using (var br = new SolidBrush(fg))
            {
                switch (kind)
                {
                    case BtnKind.Play:
                        g.FillPolygon(br, new[] {
                            new PointF(cx - s * 0.6f, cy - s), new PointF(cx - s * 0.6f, cy + s), new PointF(cx + s, cy) });
                        break;
                    case BtnKind.Pause:
                        g.FillRectangle(br, cx - s * 0.8f, cy - s, s * 0.6f, s * 2);
                        g.FillRectangle(br, cx + s * 0.2f, cy - s, s * 0.6f, s * 2);
                        break;
                    case BtnKind.Prev:
                        g.FillRectangle(br, cx - s, cy - s, s * 0.25f, s * 2);
                        g.FillPolygon(br, new[] {
                            new PointF(cx + s, cy - s), new PointF(cx + s, cy + s), new PointF(cx - s * 0.6f, cy) });
                        break;
                    case BtnKind.Next:
                        g.FillPolygon(br, new[] {
                            new PointF(cx - s, cy - s), new PointF(cx - s, cy + s), new PointF(cx + s * 0.6f, cy) });
                        g.FillRectangle(br, cx + s * 0.75f, cy - s, s * 0.25f, s * 2);
                        break;
                    case BtnKind.Shuffle:
                    case BtnKind.Repeat:
                        string t = kind == BtnKind.Shuffle ? "\u21C4" : "\u21BB";
                        using (var f = new Font("Segoe UI Symbol", d * 0.38f, FontStyle.Regular, GraphicsUnit.Pixel))
                        using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                            g.DrawString(t, f, br, new RectangleF(0, 0, Width, Height), sf);
                        break;
                }
            }
        }
    }

    /// <summary>Visualizador de barras con degradado.</summary>
    public class Viz : Control
    {
        public float[] Bars = new float[40];
        public Color A = Color.FromArgb(124, 77, 255);
        public Color B = Color.FromArgb(255, 64, 129);

        public Viz()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int n = Bars.Length;
            float gap = 4f;
            float bw = (Width - gap * (n - 1)) / n;
            if (bw < 1) return;
            using (var br = new LinearGradientBrush(new Rectangle(0, 0, Math.Max(2, Width), Math.Max(2, Height)), A, B, 0f))
            {
                for (int i = 0; i < n; i++)
                {
                    float h = Math.Max(3f, Bars[i] * Height);
                    float x = i * (bw + gap);
                    float y = (Height - h) / 2f;   // simetrico respecto al centro
                    using (var p = Gfx.Round(new RectangleF(x, y, bw, h), Math.Min(bw / 2f, h / 2f)))
                        g.FillPath(br, p);
                }
            }
        }
    }
}
