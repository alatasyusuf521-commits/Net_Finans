using System;
using System.Configuration;
using System.Data.SQLite;
using System.IO;

namespace MuhasebeOtomasyonu.Data
{
    public static class DbHelper
    {
        private static string? _cachedConnectionString;
        private static readonly object _lockObj = new object();

        static DbHelper()
        {
            try
            {
                SQLitePCL.Batteries.Init();
            }
            catch { }
        }

        public static string GetConnectionString()
        {
            if (!string.IsNullOrEmpty(_cachedConnectionString))
            {
                return _cachedConnectionString;
            }

            lock (_lockObj)
            {
                if (!string.IsNullOrEmpty(_cachedConnectionString))
                {
                    return _cachedConnectionString;
                }

                string? configuredConnStr = null;
                try
                {
                    configuredConnStr = ConfigurationManager.ConnectionStrings["MuhasebeConnection"]?.ConnectionString
                                     ?? ConfigurationManager.ConnectionStrings["MuhasebeDB"]?.ConnectionString;
                }
                catch
                {
                }

                string dbPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "NetFinans.db");

                if (string.IsNullOrWhiteSpace(configuredConnStr) || configuredConnStr.Contains("localhost"))
                {
                    configuredConnStr = $"Data Source={dbPath};Version=3;";
                }
                else if (configuredConnStr.Contains("Data Source=NetFinans.db"))
                {
                    configuredConnStr = configuredConnStr.Replace("Data Source=NetFinans.db", $"Data Source={dbPath}");
                }

                _cachedConnectionString = configuredConnStr;
                return _cachedConnectionString;
            }
        }

        public static string GetDatabasePath()
        {
            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "NetFinans.db");
        }

        public static void ClearAllPools()
        {
            SQLiteConnection.ClearAllPools();
        }

        public static SQLiteConnection GetConnection()
        {
            return new SQLiteConnection(GetConnectionString());
        }

        public static void InitializeDatabase()
        {
            lock (_lockObj)
            {
                using (var conn = GetConnection())
                {
                    conn.Open();

                    using (var pragmaCmd = new SQLiteCommand("PRAGMA foreign_keys = ON;", conn))
                    {
                        pragmaCmd.ExecuteNonQuery();
                    }

                    string createTablesSql = @"
                        CREATE TABLE IF NOT EXISTS Cariler (
                            Id INTEGER PRIMARY KEY AUTOINCREMENT,
                            CariKod TEXT NOT NULL UNIQUE,
                            Unvan TEXT NOT NULL,
                            YetkiliKisi TEXT,
                            Telefon TEXT,
                            Eposta TEXT,
                            Adres TEXT,
                            AylikUcret NUMERIC DEFAULT 0.00,
                            BorclanmaAySayisi INTEGER DEFAULT 1,
                            DevirBakiye NUMERIC DEFAULT 0.00,
                            ToplamBorc NUMERIC DEFAULT 0.00,
                            ToplamAlacak NUMERIC DEFAULT 0.00,
                            Bakiye NUMERIC DEFAULT 0.00,
                            Durum INTEGER DEFAULT 1,
                            OlusturmaTarihi TEXT DEFAULT (datetime('now', 'localtime')),
                            Donem INTEGER DEFAULT 2026,
                            SonDevirTarihi TEXT,
                            SilinmeTarihi TEXT
                        );

                        CREATE TABLE IF NOT EXISTS CariHareketler (
                            Id INTEGER PRIMARY KEY AUTOINCREMENT,
                            CariId INTEGER NOT NULL,
                            IslemTipi TEXT NOT NULL,
                            IslemTarihi TEXT DEFAULT (datetime('now', 'localtime')),
                            Aciklama TEXT,
                            Borc NUMERIC DEFAULT 0.00,
                            Alacak NUMERIC DEFAULT 0.00,
                            Tutar NUMERIC DEFAULT 0.00,
                            KaydedenKullanici TEXT,
                            FOREIGN KEY (CariId) REFERENCES Cariler(Id) ON DELETE CASCADE
                        );

                        CREATE TABLE IF NOT EXISTS CariAylikUcretler (
                            Id INTEGER PRIMARY KEY AUTOINCREMENT,
                            CariID INTEGER NOT NULL,
                            AyIndex INTEGER NOT NULL,
                            AyAdi TEXT NOT NULL,
                            Ucret NUMERIC DEFAULT 0.00,
                            FOREIGN KEY (CariID) REFERENCES Cariler(Id) ON DELETE CASCADE
                        );

                        CREATE TABLE IF NOT EXISTS CariDevirArsiv (
                            Id INTEGER PRIMARY KEY AUTOINCREMENT,
                            CariID INTEGER NOT NULL,
                            EskiDevirBakiye NUMERIC DEFAULT 0.00,
                            YeniDevirBakiye NUMERIC DEFAULT 0.00,
                            KalanBakiye NUMERIC DEFAULT 0.00,
                            EskiToplamBorc NUMERIC DEFAULT 0.00,
                            EskiToplamAlacak NUMERIC DEFAULT 0.00,
                            DevirYili INTEGER NOT NULL,
                            DevirTarihi TEXT DEFAULT (datetime('now', 'localtime')),
                            FOREIGN KEY (CariID) REFERENCES Cariler(Id) ON DELETE CASCADE
                        );

                        CREATE VIEW IF NOT EXISTS vw_CariListesiWithBakiye AS
                        SELECT 
                            c.Id,
                            c.Id AS CariID,
                            c.CariKod,
                            c.CariKod AS CariKodu,
                            c.Unvan,
                            c.Telefon,
                            c.AylikUcret,
                            COALESCE(SUM(h.Borc), 0) AS ToplamBorc,
                            COALESCE(SUM(h.Alacak), 0) AS ToplamAlacak,
                            (COALESCE(SUM(h.Borc), 0) - COALESCE(SUM(h.Alacak), 0)) AS Bakiye
                        FROM Cariler c
                        LEFT JOIN CariHareketler h ON c.Id = h.CariId
                        WHERE c.Durum = 1
                        GROUP BY c.Id, c.CariKod, c.Unvan, c.Telefon, c.AylikUcret;
                    ";

                    using (var cmd = new SQLiteCommand(createTablesSql, conn))
                    {
                        cmd.ExecuteNonQuery();
                    }
                }
            }
        }

        public static bool TestConnection(out string errorMessage)
        {
            try
            {
                using (var conn = GetConnection())
                {
                    conn.Open();
                    errorMessage = string.Empty;
                    return true;
                }
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
                return false;
            }
        }
    }
}