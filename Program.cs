using System;
using System.Windows.Forms;
using MuhasebeOtomasyonu.Data;
using MuhasebeOtomasyonu.Forms;

namespace MuhasebeOtomasyonu
{
    internal static class Program
    {
        /// <summary>
        ///  Uygulamanın ana giriş noktası.
        /// </summary>
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // Veritabanı ve tabloların otomatik ilklendirilmesi (Auto-Init)
            DbHelper.InitializeDatabase();

            Application.Run(new FormMain());
        }
    }
}
