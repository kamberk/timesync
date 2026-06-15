using System;
using System.Drawing;
using System.IO;
using System.Reflection;

namespace TimeSync.UI
{
    /// <summary>
    /// Učitava embedovane resurse (logo, ikonicu). Logo i .ico su ugrađeni
    /// u .exe kao Embedded Resource, pa nema eksternih fajlova.
    /// </summary>
    public static class Assets
    {
        private static Image _logo;
        private static Icon _appIcon;

        public static Image Logo
        {
            get
            {
                if (_logo == null) _logo = Load("TimeSync.Resources.logo_64.png");
                return _logo;
            }
        }

        public static Icon AppIcon
        {
            get
            {
                if (_appIcon == null)
                {
                    try
                    {
                        using (var s = Stream("TimeSync.Resources.app.ico"))
                            if (s != null) _appIcon = new Icon(s);
                    }
                    catch { }
                }
                return _appIcon;
            }
        }

        private static Image Load(string resName)
        {
            try
            {
                using (var s = Stream(resName))
                    if (s != null) return Image.FromStream(s);
            }
            catch { }
            return null;
        }

        private static Stream Stream(string resName)
        {
            var asm = Assembly.GetExecutingAssembly();
            return asm.GetManifestResourceStream(resName);
        }
    }
}
