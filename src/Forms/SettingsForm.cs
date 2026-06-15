using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using TimeSync.Core;
using TimeSync.UI;

namespace TimeSync.Forms
{
    /// <summary>
    /// Moderno dizajniran prozor za podešavanja: tamni header sa logom,
    /// flat kartice, BKC Soft paleta. Koristi se i kao prvo-pokretanje wizard.
    /// </summary>
    public class SettingsForm : Form
    {
        public AppConfig Config { get; private set; }
        private readonly bool _firstRun;

        private TextBox txtNtp, txtShortDate, txtLongDate, txtShortTime, txtLongTime,
                        txtDecimal, txtGroup, txtList, txtNeg, txtLocale,
                        txtCurDecimal, txtCurGroup;
        private NumericUpDown numInterval, numRetries, numRetryDelay, numDrift, numDecimals, numRegionInterval;
        private ComboBox cmbNtpPreset;
        private CheckBox chkStartup, chkEnforceRegion, chkManageLocale;
        private TabControl _tabs;

        public SettingsForm(AppConfig cfg, bool firstRun = false)
        {
            Config = cfg;
            _firstRun = firstRun;
            BuildUi();
            LoadFromConfig();
        }

        private void BuildUi()
        {
            Text = "TimeSync — BKC Soft";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(500, 680);
            BackColor = Theme.Bg;
            Font = Theme.Body;
            if (Assets.AppIcon != null) Icon = Assets.AppIcon;
            DoubleBuffered = true;

            BuildHeader();

            _tabs = new TabControl
            {
                Location = new Point(16, 104),
                Size = new Size(468, 510),
                Font = Theme.TabFont
            };
            FlatTabRenderer.Attach(_tabs);
            _tabs.TabPages.Add(BuildTimeTab());
            _tabs.TabPages.Add(BuildRegionTab());
            _tabs.TabPages.Add(BuildGeneralTab());
            Controls.Add(_tabs);

            BuildFooter();
        }

        private void BuildHeader()
        {
            var header = new Panel
            {
                Location = new Point(0, 0),
                Size = new Size(500, 88),
                BackColor = Theme.HeaderBg
            };
            header.Paint += (s, e) =>
            {
                // tanka accent linija na dnu headera (crvena iz loga)
                using (var b = new SolidBrush(Theme.Accent))
                    e.Graphics.FillRectangle(b, 0, header.Height - 3, header.Width, 3);
            };

            var pic = new PictureBox
            {
                Image = Assets.Logo,
                SizeMode = PictureBoxSizeMode.Zoom,
                Location = new Point(20, 14),
                Size = new Size(58, 58),
                BackColor = Color.Transparent
            };
            header.Controls.Add(pic);

            var lblTitle = new Label
            {
                Text = _firstRun ? "Početno podešavanje" : "Podešavanja",
                Font = Theme.Title,
                ForeColor = Theme.HeaderText,
                AutoSize = true,
                Location = new Point(90, 22),
                BackColor = Color.Transparent
            };
            var lblSub = new Label
            {
                Text = "TimeSync — sinhronizacija vremena i regiona",
                Font = Theme.Subtitle,
                ForeColor = Color.FromArgb(170, 176, 184),
                AutoSize = true,
                Location = new Point(92, 50),
                BackColor = Color.Transparent
            };
            header.Controls.Add(lblTitle);
            header.Controls.Add(lblSub);
            Controls.Add(header);
        }

        private void BuildFooter()
        {
            var btnOk = new FlatButton(primary: true)
            {
                Text = _firstRun ? "Sačuvaj i pokreni" : "Sačuvaj",
                Location = new Point(290, 628),
                Size = new Size(130, 38)
            };
            btnOk.Click += (s, e) => { SaveToConfig(); DialogResult = DialogResult.OK; };

            var btnCancel = new FlatButton(primary: false)
            {
                Text = "Otkaži",
                Location = new Point(428, 628),
                Size = new Size(56, 38)
            };
            btnCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; };

            Controls.Add(btnOk);
            Controls.Add(btnCancel);
            AcceptButton = btnOk;
            CancelButton = btnCancel;
        }

        // ---- TAB: Vreme ----
        private TabPage BuildTimeTab()
        {
            var tab = NewTab("Vreme");
            var card = NewCard(tab, out int innerW);
            int y = 18;

            AddSectionTitle(card, "NTP sinhronizacija", ref y);

            AddLabel(card, "Predefinisani server", y);
            cmbNtpPreset = new ComboBox
            {
                Left = 200, Top = y - 3, Width = innerW - 220,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            FieldStyler.Style(cmbNtpPreset);
            cmbNtpPreset.Items.AddRange(new object[]
            {
                "rs.pool.ntp.org (Srbija)",
                "pool.ntp.org (globalni)",
                "time.windows.com",
                "Ručni unos ispod"
            });
            cmbNtpPreset.SelectedIndexChanged += (s, e) =>
            {
                switch (cmbNtpPreset.SelectedIndex)
                {
                    case 0: txtNtp.Text = "rs.pool.ntp.org"; break;
                    case 1: txtNtp.Text = "pool.ntp.org"; break;
                    case 2: txtNtp.Text = "time.windows.com"; break;
                }
            };
            card.Controls.Add(cmbNtpPreset);
            y += 38;

            txtNtp = AddTextRow(card, "Server (ručno)", ref y, innerW);
            numInterval = AddNumRow(card, "Interval (min)", ref y, 1, 1440, 60, innerW);
            numRetries = AddNumRow(card, "Pokušaja pre reset-a", ref y, 1, 10, 3, innerW);
            numRetryDelay = AddNumRow(card, "Pauza (sek)", ref y, 1, 120, 10, innerW);
            numDrift = AddNumRow(card, "Min. odstupanje (sek)", ref y, 1, 60, 2, innerW);

            AddHint(card, "Ako sinhronizacija ne uspe nakon zadatog broja pokušaja, brojač se " +
                          "resetuje i pokušaj se ponavlja nakon punog intervala. Aplikacija " +
                          "nikada ne prekida rad zbog nedostupne mreže.", ref y, innerW);

            SizeCard(card, y);
            return tab;
        }

        // ---- TAB: Region ----
        private TabPage BuildRegionTab()
        {
            var tab = NewTab("Region");
            var card = NewCard(tab, out int innerW);
            int y = 18;

            AddSectionTitle(card, "Format (Region)", ref y);
            txtLocale = AddTextRow(card, "Locale (npr. sr-Latn-RS)", ref y, innerW);

            y += 6;
            AddSectionTitle(card, "Formati datuma i vremena", ref y);
            txtShortDate = AddTextRow(card, "Kratak datum", ref y, innerW);
            txtLongDate = AddTextRow(card, "Dug datum", ref y, innerW);
            txtShortTime = AddTextRow(card, "Kratko vreme", ref y, innerW);
            txtLongTime = AddTextRow(card, "Dugo vreme", ref y, innerW);

            y += 6;
            AddSectionTitle(card, "Brojevi", ref y);
            txtDecimal = AddTextRow(card, "Decimalni separator", ref y, innerW);
            txtGroup = AddTextRow(card, "Separator hiljada", ref y, innerW);
            numDecimals = AddNumRow(card, "Broj decimala", ref y, 0, 9, 2, innerW);
            txtList = AddTextRow(card, "Separator liste", ref y, innerW);
            txtNeg = AddTextRow(card, "Znak za negativno", ref y, innerW);

            y += 6;
            AddSectionTitle(card, "Valuta", ref y);
            txtCurDecimal = AddTextRow(card, "Decimalni separator", ref y, innerW);
            txtCurGroup = AddTextRow(card, "Separator hiljada", ref y, innerW);

            y += 6;
            AddSectionTitle(card, "Sistemski lokal (ne-Unicode)", ref y);
            chkManageLocale = AddCheck(card, "Postavi i sistemski lokal (zahteva restart računara)", ref y, innerW);

            SizeCard(card, y);
            return tab;
        }

        // ---- TAB: Opšte ----
        private TabPage BuildGeneralTab()
        {
            var tab = NewTab("Opšte");
            var card = NewCard(tab, out int innerW);
            int y = 18;

            AddSectionTitle(card, "Ponašanje", ref y);
            chkStartup = AddCheck(card, "Pokreni automatski pri pokretanju računara", ref y, innerW);
            chkEnforceRegion = AddCheck(card, "Nadgledaj i automatski ispravljaj regionalna podešavanja", ref y, innerW);
            numRegionInterval = AddNumRow(card, "Provera regiona (min)", ref y, 1, 1440, 30, innerW);

            y += 10;
            AddSectionTitle(card, "Sistemska traka", ref y);
            AddHint(card, "Aplikacija radi u sistemskoj traci. Dvoklik na ikonicu otvara ovaj " +
                          "prozor, a prelaskom miša vidi se trenutni status.", ref y, innerW);

            // legenda statusnih boja
            AddLegend(card, ref y, innerW);

            SizeCard(card, y);
            return tab;
        }

        // ================= helpers =================
        private TabPage NewTab(string title)
        {
            return new TabPage(title) { BackColor = Theme.Bg, Padding = new Padding(12), AutoScroll = true };
        }

        private CardPanel NewCard(TabPage tab, out int innerW)
        {
            var card = new CardPanel
            {
                Location = new Point(12, 12),
                Size = new Size(428, 420),
                Padding = new Padding(20)
            };
            innerW = card.Width - 40;
            tab.Controls.Add(card);
            return card;
        }

        private void SizeCard(CardPanel card, int contentBottom)
        {
            card.Height = Math.Max(card.Height, contentBottom + 20);
        }

        private void AddSectionTitle(Control parent, string text, ref int y)
        {
            var l = new Label
            {
                Text = text, Font = Theme.LabelBold, ForeColor = Theme.Accent,
                AutoSize = true, Location = new Point(20, y), BackColor = Color.Transparent
            };
            parent.Controls.Add(l);
            y += 28;
        }

        private void AddLabel(Control parent, string text, int y)
        {
            parent.Controls.Add(new Label
            {
                Text = text, Font = Theme.Label, ForeColor = Theme.Text,
                Location = new Point(20, y + 2), Width = 175, BackColor = Color.Transparent
            });
        }

        private TextBox AddTextRow(Control parent, string label, ref int y, int innerW)
        {
            AddLabel(parent, label, y);
            var tb = new TextBox { Left = 200, Top = y - 1, Width = innerW - 220 };
            FieldStyler.Style(tb);
            parent.Controls.Add(tb);
            y += 34;
            return tb;
        }

        private NumericUpDown AddNumRow(Control parent, string label, ref int y, int min, int max, int val, int innerW)
        {
            AddLabel(parent, label, y);
            var n = new NumericUpDown
            {
                Left = 200, Top = y - 1, Width = 90,
                Minimum = min, Maximum = max, Value = val
            };
            FieldStyler.Style(n);
            parent.Controls.Add(n);
            y += 34;
            return n;
        }

        private CheckBox AddCheck(Control parent, string text, ref int y, int innerW)
        {
            var c = new CheckBox
            {
                Text = text, Font = Theme.Label, ForeColor = Theme.Text,
                Location = new Point(20, y), Width = innerW, Height = 26,
                BackColor = Color.Transparent, FlatStyle = FlatStyle.Flat
            };
            parent.Controls.Add(c);
            y += 32;
            return c;
        }

        private void AddHint(Control parent, string text, ref int y, int innerW)
        {
            var l = new Label
            {
                Text = text, Font = Theme.Body, ForeColor = Theme.TextMuted,
                Location = new Point(20, y), Width = innerW, Height = 60,
                BackColor = Color.Transparent
            };
            parent.Controls.Add(l);
            y += 64;
        }

        private void AddLegend(Control parent, ref int y, int innerW)
        {
            var items = new (Color c, string t)[]
            {
                (Theme.Ok, "sve u redu"),
                (Theme.Warn, "u toku"),
                (Theme.Err, "greška (npr. nema mreže)")
            };
            foreach (var it in items)
            {
                var dot = new Panel { Location = new Point(20, y + 2), Size = new Size(12, 12), BackColor = it.c };
                dot.Paint += (s, e) =>
                {
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    using (var b = new SolidBrush(it.c))
                        e.Graphics.FillEllipse(b, 0, 0, 11, 11);
                };
                dot.BackColor = Color.Transparent;
                parent.Controls.Add(dot);
                parent.Controls.Add(new Label
                {
                    Text = it.t, Font = Theme.Body, ForeColor = Theme.Text,
                    Location = new Point(40, y), AutoSize = true, BackColor = Color.Transparent
                });
                y += 24;
            }
        }

        private void LoadFromConfig()
        {
            txtNtp.Text = Config.NtpServer;
            numInterval.Value = Clamp(Config.SyncIntervalMinutes, 1, 1440);
            numRetries.Value = Clamp(Config.MaxRetries, 1, 10);
            numRetryDelay.Value = Clamp(Config.RetryDelaySeconds, 1, 120);
            numDrift.Value = Clamp(Config.MaxAllowedDriftSeconds, 1, 60);

            txtShortDate.Text = Config.ShortDate;
            txtLongDate.Text = Config.LongDate;
            txtShortTime.Text = Config.ShortTime;
            txtLongTime.Text = Config.LongTime;
            txtDecimal.Text = Config.DecimalSymbol;
            txtGroup.Text = Config.DigitGroupSymbol;
            numDecimals.Value = Clamp(Config.DecimalDigits, 0, 9);
            txtList.Text = Config.ListSeparator;
            txtNeg.Text = Config.NegativeSign;
            txtCurDecimal.Text = Config.CurrencyDecimalSymbol;
            txtCurGroup.Text = Config.CurrencyGroupSymbol;
            txtLocale.Text = Config.LocaleName;
            chkManageLocale.Checked = Config.ManageSystemLocale;

            chkStartup.Checked = Config.RunOnStartup;
            chkEnforceRegion.Checked = Config.EnforceRegionSettings;
            numRegionInterval.Value = Clamp(Config.RegionCheckIntervalMinutes, 1, 1440);
        }

        private void SaveToConfig()
        {
            Config.NtpServer = txtNtp.Text.Trim();
            Config.SyncIntervalMinutes = (int)numInterval.Value;
            Config.MaxRetries = (int)numRetries.Value;
            Config.RetryDelaySeconds = (int)numRetryDelay.Value;
            Config.MaxAllowedDriftSeconds = (int)numDrift.Value;

            Config.ShortDate = txtShortDate.Text;
            Config.LongDate = txtLongDate.Text;
            Config.ShortTime = txtShortTime.Text;
            Config.LongTime = txtLongTime.Text;
            Config.DecimalSymbol = txtDecimal.Text;
            Config.DigitGroupSymbol = txtGroup.Text;
            Config.DecimalDigits = (int)numDecimals.Value;
            Config.ListSeparator = txtList.Text;
            Config.NegativeSign = txtNeg.Text;
            Config.CurrencyDecimalSymbol = txtCurDecimal.Text;
            Config.CurrencyGroupSymbol = txtCurGroup.Text;
            Config.LocaleName = txtLocale.Text.Trim();
            Config.ManageSystemLocale = chkManageLocale.Checked;

            Config.RunOnStartup = chkStartup.Checked;
            Config.EnforceRegionSettings = chkEnforceRegion.Checked;
            Config.RegionCheckIntervalMinutes = (int)numRegionInterval.Value;
            Config.FirstRunCompleted = true;
        }

        private static decimal Clamp(int v, int min, int max)
            => v < min ? min : (v > max ? max : v);
    }
}
