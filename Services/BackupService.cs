using System;
using System.Data.SQLite;
using System.IO;
using System.Linq;
using System.Threading;
using MuhasebeOtomasyonu.Data;

namespace MuhasebeOtomasyonu.Services
{
    public class BackupService
    {
        private const string OtoYedekOneki = "NetFinans_Oto_";
        private const string OtoYedekDeseni = "NetFinans_Oto_*.db";

        public string GetOtomatikYedekKlasoru()
        {
            string klasor = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "NetFinans",
                "Yedekler");

            if (!Directory.Exists(klasor))
            {
                Directory.CreateDirectory(klasor);
            }

            return klasor;
        }

        public void YedekAl(string hedefDosyaYolu)
        {
            if (string.IsNullOrWhiteSpace(hedefDosyaYolu))
                throw new ArgumentException("Geçerli bir yedek dosya yolu belirtilmelidir.", nameof(hedefDosyaYolu));

            string? hedefKlasor = Path.GetDirectoryName(hedefDosyaYolu);
            if (!string.IsNullOrEmpty(hedefKlasor) && !Directory.Exists(hedefKlasor))
            {
                Directory.CreateDirectory(hedefKlasor);
            }

            string kaynakYol = DbHelper.GetDatabasePath();
            if (!File.Exists(kaynakYol))
                throw new FileNotFoundException("Veritabanı dosyası bulunamadı.", kaynakYol);

            string geciciDosya = hedefDosyaYolu + ".tmp";
            if (File.Exists(geciciDosya))
            {
                File.Delete(geciciDosya);
            }

            try
            {
                using (var kaynakConn = DbHelper.GetConnection())
                using (var hedefConn = new SQLiteConnection($"Data Source={geciciDosya};Version=3;Pooling=False;"))
                {
                    kaynakConn.Open();
                    hedefConn.Open();
                    kaynakConn.BackupDatabase(hedefConn, "main", "main", -1, null, 0);
                }

                SQLiteConnection.ClearAllPools();
                File.Move(geciciDosya, hedefDosyaYolu, overwrite: true);
            }
            catch
            {
                try
                {
                    if (File.Exists(geciciDosya))
                        File.Delete(geciciDosya);
                }
                catch { }
                throw;
            }
        }

        public void OtomatikYedekAl(int maksimumAdet = 20)
        {
            try
            {
                string kaynakYol = DbHelper.GetDatabasePath();
                if (!File.Exists(kaynakYol)) return;

                string klasor = GetOtomatikYedekKlasoru();
                string dosyaAdi = $"{OtoYedekOneki}{DateTime.Now:yyyy-MM-dd_HH-mm-ss}.db";
                string hedefYol = Path.Combine(klasor, dosyaAdi);

                YedekAl(hedefYol);
                EskiOtomatikYedekleriTemizle(klasor, maksimumAdet);
            }
            catch
            {
                // Kapanışta sessiz yedekleme; uygulama kapanışını engellemez.
            }
        }

        private void EskiOtomatikYedekleriTemizle(string klasor, int maksimumAdet)
        {
            if (maksimumAdet <= 0) return;

            try
            {
                var dosyalar = new DirectoryInfo(klasor)
                    .GetFiles(OtoYedekDeseni)
                    .OrderByDescending(f => f.LastWriteTimeUtc)
                    .ThenByDescending(f => f.Name, StringComparer.OrdinalIgnoreCase)
                    .Skip(maksimumAdet)
                    .ToList();

                foreach (var dosya in dosyalar)
                {
                    try { dosya.Delete(); } catch { }
                }
            }
            catch { }
        }

        public bool YedekDosyasiGecerliMi(string dosyaYolu, out string hataMesaji)
        {
            hataMesaji = string.Empty;

            if (string.IsNullOrWhiteSpace(dosyaYolu) || !File.Exists(dosyaYolu))
            {
                hataMesaji = "Seçilen yedek dosyası bulunamadı.";
                return false;
            }

            try
            {
                var fileInfo = new FileInfo(dosyaYolu);
                if (fileInfo.Length == 0)
                {
                    hataMesaji = "Seçilen yedek dosyası boş.";
                    return false;
                }

                string connStr = $"Data Source={dosyaYolu};Version=3;Read Only=True;Pooling=False;";
                using (var conn = new SQLiteConnection(connStr))
                {
                    conn.Open();
                    using (var cmd = new SQLiteCommand(
                        "SELECT name FROM sqlite_master WHERE type='table' AND name='Cariler';", conn))
                    {
                        var sonuc = cmd.ExecuteScalar();
                        if (sonuc == null || sonuc == DBNull.Value)
                        {
                            hataMesaji = "Seçilen dosya geçerli bir NetFinans yedeği değil ('Cariler' tablosu bulunamadı).";
                            return false;
                        }
                    }
                }

                return true;
            }
            catch (Exception ex)
            {
                hataMesaji = $"Seçilen dosya geçerli bir SQLite veritabanı olarak açılamadı:\n{ex.Message}";
                return false;
            }
        }

        public void YedektenGeriYukle(string yedekDosyaYolu, out string guvenlikYedekYolu)
        {
            if (!YedekDosyasiGecerliMi(yedekDosyaYolu, out string hataMesaji))
            {
                throw new InvalidOperationException(hataMesaji);
            }

            string hedefDbYolu = DbHelper.GetDatabasePath();
            string yedekKlasoru = GetOtomatikYedekKlasoru();
            guvenlikYedekYolu = Path.Combine(
                yedekKlasoru,
                $"NetFinans_GeriYuklemeOncesi_{DateTime.Now:yyyy-MM-dd_HH-mm-ss}.db");

            if (File.Exists(hedefDbYolu))
            {
                YedekAl(guvenlikYedekYolu);
            }

            string geciciRestoreYolu = hedefDbYolu + ".restore.tmp";
            File.Copy(yedekDosyaYolu, geciciRestoreYolu, overwrite: true);

            DbHelper.ClearAllPools();
            GC.Collect();
            GC.WaitForPendingFinalizers();

            Exception? sonHata = null;
            bool basarili = false;

            for (int deneme = 0; deneme < 3; deneme++)
            {
                try
                {
                    foreach (var ek in new[] { "-wal", "-shm", "-journal" })
                    {
                        string yanDosya = hedefDbYolu + ek;
                        if (File.Exists(yanDosya))
                        {
                            File.Delete(yanDosya);
                        }
                    }

                    File.Move(geciciRestoreYolu, hedefDbYolu, overwrite: true);
                    basarili = true;
                    break;
                }
                catch (IOException ex)
                {
                    sonHata = ex;
                    DbHelper.ClearAllPools();
                    GC.Collect();
                    GC.WaitForPendingFinalizers();
                    Thread.Sleep(250);
                }
            }

            if (!basarili)
            {
                try
                {
                    if (File.Exists(geciciRestoreYolu))
                        File.Delete(geciciRestoreYolu);
                }
                catch { }

                throw new IOException(
                    "Veritabanı dosyası başka bir işlem tarafından kilitli olduğu için değiştirilemedi. " +
                    "Lütfen açık pencereleri kapatıp tekrar deneyiniz.",
                    sonHata);
            }
        }
    }
}
