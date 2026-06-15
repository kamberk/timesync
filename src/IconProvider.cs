using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace TimeSync
{
    /// <summary>
    /// Generiše tray ikonice programski (sat sa statusnom tačkom),
    /// da projekat ne zavisi od eksternih .ico fajlova.
    /// </summary>
    public static class IconProvider
    {
        public static Icon Normal() => Build(Color.FromArgb(46, 160, 67));   // zelena
        public static Icon Working() => Build(Color.FromArgb(210, 153, 34)); // žuta
        public static Icon Error() => Build(Color.FromArgb(218, 54, 51));    // crvena

        private static Icon Build(Color statusColor)
        {
            using (var bmp = new Bitmap(32, 32))
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);

                // krug sata
                using (var face = new SolidBrush(Color.FromArgb(240, 240, 240)))
                using (var ring = new Pen(Color.FromArgb(80, 80, 80), 2f))
                {
                    g.FillEllipse(face, 3, 3, 26, 26);
                    g.DrawEllipse(ring, 3, 3, 26, 26);
                }

                // kazaljke
                using (var hand = new Pen(Color.FromArgb(40, 40, 40), 2f))
                {
                    g.DrawLine(hand, 16, 16, 16, 8);   // velika
                    g.DrawLine(hand, 16, 16, 22, 18);  // mala
                }

                // statusna tačka dole-desno
                using (var dot = new SolidBrush(statusColor))
                using (var dotEdge = new Pen(Color.White, 1.5f))
                {
                    g.FillEllipse(dot, 19, 19, 11, 11);
                    g.DrawEllipse(dotEdge, 19, 19, 11, 11);
                }

                IntPtr hIcon = bmp.GetHicon();
                using (var tmp = Icon.FromHandle(hIcon))
                {
                    // kopiramo da možemo bezbedno da oslobodimo handle
                    return (Icon)tmp.Clone();
                }
            }
        }
    }
}
