using System.Drawing;
using System.Windows.Forms;

namespace TimeSync.UI
{
    /// <summary>
    /// Centralna paleta i fontovi. Boje izvedene iz BKC Soft loga.
    /// Cilj: moderan, ravan (flat) izgled umesto sivog sistemskog.
    /// </summary>
    public static class Theme
    {
        // Boje iz loga
        public static readonly Color Accent = Color.FromArgb(228, 0, 1);     // crvena (BKC)
        public static readonly Color AccentDark = Color.FromArgb(176, 0, 1);
        public static readonly Color Yellow = Color.FromArgb(228, 226, 1);

        // Pozadine / tekst (tamna, moderna shema)
        public static readonly Color Bg = Color.FromArgb(248, 249, 251);     // glavna pozadina
        public static readonly Color Card = Color.White;                     // kartice/polja
        public static readonly Color HeaderBg = Color.FromArgb(33, 37, 43);  // tamni header
        public static readonly Color HeaderText = Color.White;
        public static readonly Color Text = Color.FromArgb(33, 37, 43);
        public static readonly Color TextMuted = Color.FromArgb(120, 128, 138);
        public static readonly Color Border = Color.FromArgb(220, 224, 230);
        public static readonly Color FieldBg = Color.FromArgb(245, 246, 248);

        // Statusne boje
        public static readonly Color Ok = Color.FromArgb(46, 160, 67);
        public static readonly Color Warn = Color.FromArgb(210, 153, 34);
        public static readonly Color Err = Color.FromArgb(218, 54, 51);

        // Fontovi
        public static Font Title => new Font("Segoe UI Semibold", 14F, FontStyle.Regular);
        public static Font Subtitle => new Font("Segoe UI", 9F, FontStyle.Regular);
        public static Font Label => new Font("Segoe UI", 9.5F, FontStyle.Regular);
        public static Font LabelBold => new Font("Segoe UI Semibold", 9.5F, FontStyle.Regular);
        public static Font Body => new Font("Segoe UI", 9F, FontStyle.Regular);
        public static Font ButtonFont => new Font("Segoe UI Semibold", 9.5F, FontStyle.Regular);
        public static Font TabFont => new Font("Segoe UI", 10F, FontStyle.Regular);
    }
}
