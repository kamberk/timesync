using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace TimeSync.UI
{
    /// <summary>Ravno (flat) dugme sa zaobljenim uglovima i hover efektom.</summary>
    public class FlatButton : Button
    {
        private bool _hover;
        private readonly bool _primary;

        public FlatButton(bool primary = false)
        {
            _primary = primary;
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            FlatAppearance.MouseOverBackColor = Color.Transparent;
            FlatAppearance.MouseDownBackColor = Color.Transparent;
            Font = Theme.ButtonFont;
            Cursor = Cursors.Hand;
            ForeColor = primary ? Color.White : Theme.Text;
            BackColor = Theme.Bg;
            Height = 38;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);
            MouseEnter += (s, e) => { _hover = true; Invalidate(); };
            MouseLeave += (s, e) => { _hover = false; Invalidate(); };
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Theme.Bg);

            Color fill;
            if (_primary)
                fill = _hover ? Theme.AccentDark : Theme.Accent;
            else
                fill = _hover ? Color.FromArgb(235, 237, 240) : Theme.Card;

            var rect = new Rectangle(0, 0, Width - 1, Height - 1);
            using (var path = Rounded(rect, 8))
            using (var b = new SolidBrush(fill))
            {
                g.FillPath(b, path);
                if (!_primary)
                    using (var pen = new Pen(Theme.Border)) g.DrawPath(pen, path);
            }

            TextRenderer.DrawText(g, Text, Font, rect,
                _primary ? Color.White : Theme.Text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        private static GraphicsPath Rounded(Rectangle r, int radius)
        {
            int d = radius * 2;
            var p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
    }

    /// <summary>Panel sa zaobljenim uglovima (kartica).</summary>
    public class CardPanel : Panel
    {
        public int Radius { get; set; } = 10;

        public CardPanel()
        {
            BackColor = Theme.Bg;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Theme.Bg);
            var rect = new Rectangle(0, 0, Width - 1, Height - 1);
            int d = Radius * 2;
            using (var path = new GraphicsPath())
            {
                path.AddArc(rect.X, rect.Y, d, d, 180, 90);
                path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
                path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
                path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
                path.CloseFigure();
                using (var b = new SolidBrush(Theme.Card)) g.FillPath(b, path);
                using (var pen = new Pen(Theme.Border)) g.DrawPath(pen, path);
            }
        }
    }

    /// <summary>Custom renderer za TabControl — ravne kartice sa accent linijom.</summary>
    public class FlatTabRenderer
    {
        public static void Attach(TabControl tc)
        {
            tc.SizeMode = TabSizeMode.Fixed;
            tc.ItemSize = new Size(150, 36);
            tc.DrawMode = TabDrawMode.OwnerDrawFixed;
            tc.Padding = new Point(0, 0);
            tc.DrawItem += (s, e) =>
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                var tab = tc.GetTabRect(e.Index);
                bool selected = (e.Index == tc.SelectedIndex);

                using (var bg = new SolidBrush(selected ? Theme.Card : Theme.Bg))
                    g.FillRectangle(bg, tab);

                if (selected)
                {
                    using (var accent = new SolidBrush(Theme.Accent))
                        g.FillRectangle(accent, tab.X, tab.Bottom - 3, tab.Width, 3);
                }

                TextRenderer.DrawText(g, tc.TabPages[e.Index].Text, Theme.TabFont, tab,
                    selected ? Theme.Text : Theme.TextMuted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            };
        }
    }

    /// <summary>Stilizovani TextBox bez 3D bordera (borderless u panelu).</summary>
    public static class FieldStyler
    {
        public static void Style(TextBox tb)
        {
            tb.BorderStyle = BorderStyle.FixedSingle;
            tb.Font = Theme.Body;
            tb.BackColor = Theme.FieldBg;
            tb.ForeColor = Theme.Text;
        }

        public static void Style(NumericUpDown n)
        {
            n.BorderStyle = BorderStyle.FixedSingle;
            n.Font = Theme.Body;
            n.BackColor = Theme.FieldBg;
            n.ForeColor = Theme.Text;
        }

        public static void Style(ComboBox c)
        {
            c.FlatStyle = FlatStyle.Flat;
            c.Font = Theme.Body;
            c.BackColor = Theme.FieldBg;
            c.ForeColor = Theme.Text;
        }
    }
}
