using System;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using TimeSync.Core;
using TimeSync.Services;
using TimeSync.Forms;

namespace TimeSync
{
    /// <summary>
    /// Glavni "mozak" koji živi u tray-u: drži ikonicu, tooltip sa statusom,
    /// kontekstni meni, i dva tajmera (vreme + region). Koordinira obaveštenja.
    /// </summary>
    public class TrayManager : IDisposable
    {
        private readonly NotifyIcon _tray;
        private readonly System.Windows.Forms.Timer _timeTimer;
        private readonly System.Windows.Forms.Timer _regionTimer;
        private AppConfig _cfg;

        private TimeSyncService _timeSvc;
        private RegionSettingsService _regionSvc;

        private bool _busy = false;
        private bool _regionBusy = false;
        private string _lastStatus = "Inicijalizacija...";
        private readonly Form _marshal; // nevidljiva forma za invoke na UI nit

        public TrayManager(AppConfig cfg)
        {
            _cfg = cfg;
            _timeSvc = new TimeSyncService(_cfg);
            _regionSvc = new RegionSettingsService(_cfg);

            // skrivena forma koja drži UI nit handle (za bezbedan Invoke sa pozadine)
            _marshal = new Form
            {
                ShowInTaskbar = false,
                FormBorderStyle = FormBorderStyle.None,
                Opacity = 0,
                Size = new System.Drawing.Size(1, 1),
                StartPosition = FormStartPosition.Manual,
                Location = new System.Drawing.Point(-2000, -2000)
            };
            var _h = _marshal.Handle; // forsiraj kreiranje handle-a na UI niti

            _tray = new NotifyIcon
            {
                Icon = IconProvider.Normal(),
                Visible = true,
                Text = "TimeSync — pokretanje..."
            };
            _tray.DoubleClick += (s, e) => OpenSettings();
            _tray.ContextMenuStrip = BuildMenu();

            _timeTimer = new System.Windows.Forms.Timer
            {
                Interval = Math.Max(1, _cfg.SyncIntervalMinutes) * 60 * 1000
            };
            _timeTimer.Tick += async (s, e) => await RunTimeSync(showBalloonOnOk: false);

            _regionTimer = new System.Windows.Forms.Timer
            {
                Interval = Math.Max(1, _cfg.RegionCheckIntervalMinutes) * 60 * 1000
            };
            _regionTimer.Tick += (s, e) => RunRegionCheck();
        }

        public async void Start()
        {
            _timeTimer.Start();
            if (_cfg.EnforceRegionSettings) _regionTimer.Start();

            // odmah uradi prvi ciklus na startu
            await RunTimeSync(showBalloonOnOk: false);
            if (_cfg.EnforceRegionSettings) RunRegionCheck();
        }

        // ---------------- VREME ----------------
        private async Task RunTimeSync(bool showBalloonOnOk)
        {
            if (_busy) return;
            _busy = true;
            try
            {
                SetTooltip("Sinhronizacija vremena...");
                _tray.Icon = IconProvider.Working();

                var result = await Task.Run(() => _timeSvc.SyncWithRetries(CancellationToken.None));

                if (result.Success)
                {
                    _lastStatus = $"Vreme OK ({DateTime.Now:HH:mm}). {result.Message}";
                    _tray.Icon = IconProvider.Normal();
                    SetTooltip(_lastStatus);

                    // rutinska sitnica -> tiho ili balloon niskog nivoa
                    if (result.Adjusted || showBalloonOnOk)
                        Balloon("Vreme sinhronizovano", result.Message, ToolTipIcon.Info);
                }
                else
                {
                    // VAŽNO -> izraženije obaveštenje
                    _lastStatus = $"Greška vremena ({DateTime.Now:HH:mm}). {result.Message}";
                    _tray.Icon = IconProvider.Error();
                    SetTooltip(_lastStatus);
                    Balloon("Vreme nije sinhronizovano", result.Message, ToolTipIcon.Warning);
                }
            }
            catch (Exception ex)
            {
                Logger.Error("RunTimeSync", ex);
            }
            finally
            {
                _busy = false;
            }
        }

        // ---------------- REGION ----------------
        private void RunRegionCheck()
        {
            if (_regionBusy) return;
            _regionBusy = true;

            // celi region check (uključujući PowerShell) ide na pozadinsku nit
            System.Threading.ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    var res = _regionSvc.CheckAndFix();

                    if (res.AllCorrect)
                        return; // sve ok, ne dosađujemo

                    if (res.LocaleChangePending)
                    {
                        string promene = "• " + string.Join("\n• ", res.Changes);
                        Ui(() => MessageBox.Show(
                            "Regionalna podešavanja su vraćena na ispravne vrednosti:\n\n" + promene +
                            "\n\nIzmena formata/sistemskog lokala se u potpunosti primenjuje " +
                            "nakon ponovnog pokretanja računara.",
                            "TimeSync — promena regionalnih podešavanja",
                            MessageBoxButtons.OK, MessageBoxIcon.Warning));
                    }
                    else if (res.Changes.Count > 0)
                    {
                        string promene = "• " + string.Join("\n• ", res.Changes);
                        Ui(() => Balloon("Regionalna podešavanja vraćena", promene, ToolTipIcon.Info));
                    }
                }
                catch (Exception ex)
                {
                    Logger.Error("RunRegionCheck", ex);
                }
                finally
                {
                    _regionBusy = false;
                }
            });
        }

        /// <summary>Izvrši akciju na UI niti (bezbedno sa pozadinske niti).</summary>
        private void Ui(Action action)
        {
            try
            {
                if (_marshal.IsHandleCreated && _marshal.InvokeRequired)
                    _marshal.BeginInvoke(action);
                else
                    action();
            }
            catch (Exception ex) { Logger.Error("UI invoke", ex); }
        }

        // ---------------- UI helpers ----------------
        private void SetTooltip(string text)
        {
            // NotifyIcon.Text ima limit od 63 karaktera
            if (text.Length > 63) text = text.Substring(0, 60) + "...";
            _tray.Text = text;
        }

        private void Balloon(string title, string body, ToolTipIcon icon)
        {
            try
            {
                _tray.BalloonTipTitle = title;
                _tray.BalloonTipText = body;
                _tray.BalloonTipIcon = icon;
                _tray.ShowBalloonTip(5000);
            }
            catch { }
        }

        private ContextMenuStrip BuildMenu()
        {
            var menu = new ContextMenuStrip();

            var miSyncNow = new ToolStripMenuItem("Sinhronizuj vreme sada");
            miSyncNow.Click += async (s, e) => await RunTimeSync(showBalloonOnOk: true);

            var miRegionNow = new ToolStripMenuItem("Proveri regionalna podešavanja");
            miRegionNow.Click += (s, e) =>
            {
                RunRegionCheck();
                Balloon("Provera završena", "Regionalna podešavanja proverena.", ToolTipIcon.Info);
            };

            var miSettings = new ToolStripMenuItem("Podešavanja...");
            miSettings.Click += (s, e) => OpenSettings();

            var miStatus = new ToolStripMenuItem("Prikaži status");
            miStatus.Click += (s, e) =>
                MessageBox.Show(_lastStatus, "TimeSync — status",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);

            var miExit = new ToolStripMenuItem("Izlaz");
            miExit.Click += (s, e) =>
            {
                _tray.Visible = false;
                Application.Exit();
            };

            menu.Items.Add(miSyncNow);
            menu.Items.Add(miRegionNow);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(miStatus);
            menu.Items.Add(miSettings);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(miExit);
            return menu;
        }

        private void OpenSettings()
        {
            using (var form = new SettingsForm(_cfg))
            {
                if (form.ShowDialog() == DialogResult.OK)
                {
                    _cfg = form.Config;
                    _cfg.Save();

                    // ponovo napravi servise sa novim configom
                    _timeSvc = new TimeSyncService(_cfg);
                    _regionSvc = new RegionSettingsService(_cfg);

                    _timeTimer.Interval = Math.Max(1, _cfg.SyncIntervalMinutes) * 60 * 1000;
                    _regionTimer.Interval = Math.Max(1, _cfg.RegionCheckIntervalMinutes) * 60 * 1000;
                    if (_cfg.EnforceRegionSettings) _regionTimer.Start(); else _regionTimer.Stop();

                    StartupManager.Set(_cfg.RunOnStartup);
                    Balloon("Podešavanja sačuvana", "Primenjujem nove vrednosti...", ToolTipIcon.Info);

                    // odmah primeni regionalna podešavanja sa novim vrednostima (pozadina)
                    if (_cfg.EnforceRegionSettings)
                        RunRegionCheck();
                }
            }
        }

        public void Dispose()
        {
            _timeTimer?.Dispose();
            _regionTimer?.Dispose();
            _tray?.Dispose();
            _marshal?.Dispose();
        }
    }
}
