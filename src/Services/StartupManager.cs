using System;
using System.Diagnostics;
using TimeSync.Core;

namespace TimeSync.Services
{
    /// <summary>
    /// Registruje aplikaciju da se pokreće na logon preko Task Scheduler-a
    /// sa "highest privileges" — tako nema UAC prompta na svakom startu
    /// (što bi se desilo sa običnim HKCU\Run unosom za admin aplikaciju).
    /// </summary>
    public static class StartupManager
    {
        private const string TaskName = "TimeSyncAutoStart";

        public static bool IsEnabled()
        {
            try
            {
                var psi = NewSchtasks($"/Query /TN \"{TaskName}\"");
                using (var p = Process.Start(psi))
                {
                    p.WaitForExit(5000);
                    return p.ExitCode == 0;
                }
            }
            catch { return false; }
        }

        public static void Enable()
        {
            try
            {
                string exe = Process.GetCurrentProcess().MainModule.FileName;
                // /RL HIGHEST = pokreni sa najvišim pravima (bez UAC-a)
                // /SC ONLOGON = na prijavu korisnika
                string args =
                    $"/Create /F /TN \"{TaskName}\" /TR \"\\\"{exe}\\\"\" /SC ONLOGON /RL HIGHEST";
                Run(args);
                Logger.Info("Startup zadatak kreiran.");
            }
            catch (Exception ex)
            {
                Logger.Error("Ne mogu da kreiram startup zadatak", ex);
            }
        }

        public static void Disable()
        {
            try
            {
                Run($"/Delete /F /TN \"{TaskName}\"");
                Logger.Info("Startup zadatak obrisan.");
            }
            catch (Exception ex)
            {
                Logger.Error("Ne mogu da obrišem startup zadatak", ex);
            }
        }

        public static void Set(bool enabled)
        {
            if (enabled && !IsEnabled()) Enable();
            else if (!enabled && IsEnabled()) Disable();
        }

        private static void Run(string args)
        {
            using (var p = Process.Start(NewSchtasks(args)))
            {
                p.WaitForExit(8000);
            }
        }

        private static ProcessStartInfo NewSchtasks(string args)
        {
            return new ProcessStartInfo
            {
                FileName = "schtasks.exe",
                Arguments = args,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
        }
    }
}
