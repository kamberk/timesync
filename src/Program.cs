using System;
using System.Threading;
using System.Windows.Forms;
using TimeSync.Core;
using TimeSync.Services;
using TimeSync.Forms;

namespace TimeSync
{
    internal static class Program
    {
        private static Mutex _mutex;

        [STAThread]
        static void Main()
        {
            // single instance — da se ne pokrene dvaput
            bool isNew;
            _mutex = new Mutex(true, "TimeSync_SingleInstance_Mutex", out isNew);
            if (!isNew)
            {
                MessageBox.Show("TimeSync je već pokrenut.", "TimeSync",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // globalni hvatač grešaka — aplikacija ne sme da "pukne"
            Application.ThreadException += (s, e) =>
                Logger.Error("Neuhvaćena UI greška", e.Exception);
            AppDomain.CurrentDomain.UnhandledException += (s, e) =>
                Logger.Error("Neuhvaćena greška: " + (e.ExceptionObject as Exception)?.Message);

            var cfg = AppConfig.Load();

            // PRVO POKRETANJE: prikaži wizard sa default vrednostima
            if (!cfg.FirstRunCompleted)
            {
                using (var wizard = new SettingsForm(cfg, firstRun: true))
                {
                    if (wizard.ShowDialog() != DialogResult.OK)
                    {
                        // korisnik otkazao prvo podešavanje -> ne pokrećemo
                        return;
                    }
                    cfg = wizard.Config;
                    cfg.Save();
                }

                // postavi startup prema izboru (brzo, schtasks)
                StartupManager.Set(cfg.RunOnStartup);

                // primeni regionalna podešavanja na POZADINSKOJ niti da UI ne blokira;
                // poruku prikazujemo kad završi, ali tray se već podigao.
                var cfgForRegion = cfg;
                System.Threading.ThreadPool.QueueUserWorkItem(_ =>
                {
                    try
                    {
                        var region = new RegionSettingsService(cfgForRegion);
                        var res = region.ApplyAll();
                        string poruka = "Regionalna podešavanja su primenjena (format, brojevi, valuta, datum).";
                        if (res.LocaleChangePending)
                            poruka += "\n\nFormat i sistemski lokal u potpunosti se primenjuju " +
                                      "nakon ponovnog pokretanja računara.";
                        if (res.AnyError)
                            poruka += "\n\nNapomena: deo podešavanja možda nije primenjen — " +
                                      "proverite da li je program pokrenut kao administrator.";
                        MessageBox.Show(poruka, "TimeSync",
                            MessageBoxButtons.OK,
                            res.AnyError ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
                    }
                    catch (Exception ex) { Logger.Error("ApplyAll na prvom pokretanju", ex); }
                });
            }

            // pokreni tray aplikaciju
            using (var tray = new TrayManager(cfg))
            {
                tray.Start();
                Application.Run(); // bez glavnog prozora — živi u tray-u
            }

            _mutex.ReleaseMutex();
        }
    }
}
