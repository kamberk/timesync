using System;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Threading;
using TimeSync.Core;

namespace TimeSync.Services
{
    public class TimeSyncResult
    {
        public bool Success { get; set; }
        public double DriftSeconds { get; set; }   // razlika pre korekcije
        public bool Adjusted { get; set; }          // da li smo stvarno menjali sat
        public string Message { get; set; }
        public DateTime SyncTimeUtc { get; set; }
    }

    /// <summary>
    /// Povlači tačno vreme sa NTP servera (UDP 123, čist protokol bez biblioteka)
    /// i po potrebi postavlja sistemski sat. Sadrži retry logiku.
    /// </summary>
    public class TimeSyncService
    {
        private readonly AppConfig _cfg;

        public TimeSyncService(AppConfig cfg)
        {
            _cfg = cfg;
        }

        /// <summary>
        /// Pokušava da sinhronizuje vreme. Probaće MaxRetries puta sa pauzom između.
        /// Vraća rezultat — nikad ne baca exception.
        /// </summary>
        public TimeSyncResult SyncWithRetries(CancellationToken token = default(CancellationToken))
        {
            for (int attempt = 1; attempt <= _cfg.MaxRetries; attempt++)
            {
                if (token.IsCancellationRequested)
                    return new TimeSyncResult { Success = false, Message = "Otkazano." };

                try
                {
                    DateTime networkUtc = QueryNtp(_cfg.NtpServer);
                    DateTime localUtc = DateTime.UtcNow;
                    double drift = (networkUtc - localUtc).TotalSeconds;

                    var result = new TimeSyncResult
                    {
                        Success = true,
                        DriftSeconds = drift,
                        SyncTimeUtc = networkUtc
                    };

                    if (Math.Abs(drift) >= _cfg.MaxAllowedDriftSeconds)
                    {
                        bool ok = SetSystemUtcTime(networkUtc);
                        result.Adjusted = ok;
                        result.Message = ok
                            ? $"Sat korigovan za {drift:+0.0;-0.0} s."
                            : "Vreme povučeno, ali postavljanje sata nije uspelo (prava?).";
                        if (!ok) result.Success = false;
                    }
                    else
                    {
                        result.Adjusted = false;
                        result.Message = $"Sat je tačan (odstupanje {drift:+0.0;-0.0} s).";
                    }

                    Logger.Info($"NTP OK ({_cfg.NtpServer}) pokušaj {attempt}: {result.Message}");
                    return result;
                }
                catch (Exception ex)
                {
                    Logger.Warn($"NTP pokušaj {attempt}/{_cfg.MaxRetries} neuspeo: {ex.Message}");
                    if (attempt < _cfg.MaxRetries)
                    {
                        // pauza pre sledećeg pokušaja (prekidljiva)
                        token.WaitHandle.WaitOne(TimeSpan.FromSeconds(_cfg.RetryDelaySeconds));
                    }
                }
            }

            return new TimeSyncResult
            {
                Success = false,
                Message = $"Nije moguće povući vreme nakon {_cfg.MaxRetries} pokušaja. Sledeći ciklus za {_cfg.SyncIntervalMinutes} min."
            };
        }

        /// <summary>NTP klijent: šalje 48-bajtni paket, parsira timestamp odgovora.</summary>
        private static DateTime QueryNtp(string server)
        {
            const int NtpPort = 123;
            byte[] ntpData = new byte[48];
            ntpData[0] = 0x1B; // LI=0, VN=3, Mode=3 (client)

            var addresses = Dns.GetHostAddresses(server);
            if (addresses.Length == 0)
                throw new Exception("NTP server se ne može razrešiti (DNS).");

            var ipEndPoint = new IPEndPoint(addresses[0], NtpPort);

            using (var socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp))
            {
                socket.ReceiveTimeout = 3000;
                socket.SendTimeout = 3000;
                socket.Connect(ipEndPoint);
                socket.Send(ntpData);
                socket.Receive(ntpData);
            }

            // transmit timestamp = bajtovi 40..47
            ulong intPart = BytesToUInt32(ntpData, 40);
            ulong fractPart = BytesToUInt32(ntpData, 44);

            ulong milliseconds = (intPart * 1000) + ((fractPart * 1000) / 0x100000000UL);

            // NTP epoha je 1.1.1900
            var networkDateTime = new DateTime(1900, 1, 1, 0, 0, 0, DateTimeKind.Utc)
                .AddMilliseconds((long)milliseconds);

            return networkDateTime;
        }

        private static uint BytesToUInt32(byte[] buf, int offset)
        {
            // NTP je big-endian
            return (uint)(
                (buf[offset] << 24) |
                (buf[offset + 1] << 16) |
                (buf[offset + 2] << 8) |
                buf[offset + 3]);
        }

        // ---- Win32 SetSystemTime (radi u UTC) ----
        [StructLayout(LayoutKind.Sequential)]
        private struct SYSTEMTIME
        {
            public short wYear, wMonth, wDayOfWeek, wDay, wHour, wMinute, wSecond, wMilliseconds;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool SetSystemTime(ref SYSTEMTIME st);

        private static bool SetSystemUtcTime(DateTime utc)
        {
            var st = new SYSTEMTIME
            {
                wYear = (short)utc.Year,
                wMonth = (short)utc.Month,
                wDay = (short)utc.Day,
                wDayOfWeek = (short)utc.DayOfWeek,
                wHour = (short)utc.Hour,
                wMinute = (short)utc.Minute,
                wSecond = (short)utc.Second,
                wMilliseconds = (short)utc.Millisecond
            };
            bool ok = SetSystemTime(ref st);
            if (!ok)
                Logger.Error("SetSystemTime nije uspeo. Win32 error: " + Marshal.GetLastWin32Error());
            return ok;
        }
    }
}
