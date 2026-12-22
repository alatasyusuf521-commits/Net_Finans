using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SQLite;
using System.Globalization;
using System.Linq;
using Dapper;
using MuhasebeOtomasyonu.Data;
using MuhasebeOtomasyonu.Models;

namespace MuhasebeOtomasyonu.Services
{
    public class CariService
    {
        private static readonly CultureInfo TrCulture = new CultureInfo("tr-TR");
        private static readonly StringComparer TrIgnoreCaseComparer = StringComparer.Create(TrCulture, true);

        private static string MetinTemizle(string? deger)
        {
            return (deger ?? string.Empty).Trim();
        }

        public Cari? UnvanVeYetkiliIleBul(string unvan, string? yetkiliKisi, bool aktifMi, int? haricCariId = null)
        {
            string temizUnvan = MetinTemizle(unvan);
            if (string.IsNullOrEmpty(temizUnvan))
                return null;

            string temizYetkili = MetinTemizle(yetkiliKisi);
            int durum = aktifMi ? 1 : 0;
            const string sql = @"
                SELECT Id AS CariID, CariKod AS CariKodu, Unvan, YetkiliKisi, Durum
                FROM Cariler
                WHERE Durum = @Durum
                  AND (@HaricCariId IS NULL OR Id != @HaricCariId);";

            try
            {
                using (var conn = DbHelper.GetConnection())
                {
                    var kayitlar = conn.Query<Cari>(sql, new { Durum = durum, HaricCariId = haricCariId });
                    return kayitlar.FirstOrDefault(c =>
                        TrIgnoreCaseComparer.Equals(MetinTemizle(c.Unvan), temizUnvan) &&
                        TrIgnoreCaseComparer.Equals(MetinTemizle(c.YetkiliKisi), temizYetkili));
                }
            }
            catch (Exception ex)
            {
                throw new Exception("Cari ünvan ve yetkili kişi kontrolü yapılırken hata oluştu: " + ex.Message, ex);
            }
        }

        public List<CariBakiyeView> Listele(int yil)
        {
            string sql = @"
                SELECT 
                    c.Id AS CariID,
                    c.CariKod AS CariKodu,
                    c.Unvan,
                    c.Telefon,
                    c.AylikUcret,
                    c.BorclanmaAySayisi,
                    COALESCE(c.DevirBakiye, 0) AS DevirBakiye,
                    (
                        COALESCE(c.AylikUcret, 0) +
                        COALESCE(c.DevirBakiye, 0) +
                        COALESCE((
                            SELECT SUM(h.Tutar)
                            FROM CariHareketler h
                            WHERE h.CariId = c.Id
                              AND h.IslemTipi = 'Borc'
                              AND h.Aciklama NOT LIKE 'Otomatik Aylık Muhasebe Ücreti Borçlandırma%'
                              AND CAST(strftime('%Y', h.IslemTarihi) AS INTEGER) = @Yil
                        ), 0)
                    ) AS ToplamBorc,
                    COALESCE((
                        SELECT SUM(h.Tutar)
                        FROM CariHareketler h
                        WHERE h.CariId = c.Id
                          AND h.IslemTipi = 'Tahsilat'
                          AND CAST(strftime('%Y', h.IslemTarihi) AS INTEGER) = @Yil
                    ), 0) AS ToplamAlacak,
                    (
                        COALESCE(c.AylikUcret, 0) +
                        COALESCE(c.DevirBakiye, 0) +
                        COALESCE((
                            SELECT SUM(h.Tutar)
                            FROM CariHareketler h
                            WHERE h.CariId = c.Id
                              AND h.IslemTipi = 'Borc'
                              AND h.Aciklama NOT LIKE 'Otomatik Aylık Muhasebe Ücreti Borçlandırma%'
                              AND CAST(strftime('%Y', h.IslemTarihi) AS INTEGER) = @Yil
                        ), 0) -
                        COALESCE((
                            SELECT SUM(h.Tutar)
                            FROM CariHareketler h
                            WHERE h.CariId = c.Id
                              AND h.IslemTipi = 'Tahsilat'
                              AND CAST(strftime('%Y', h.IslemTarihi) AS INTEGER) = @Yil
                        ), 0)
                    ) AS Bakiye
                FROM Cariler c
                WHERE c.Durum = 1
                  AND c.Donem = @Yil
                ORDER BY c.Id ASC;";

            try
            {
                using (var conn = DbHelper.GetConnection())
                {
                    return conn.Query<CariBakiyeView>(sql, new { Yil = yil }).ToList();
                }
            }
            catch (Exception ex)
            {
                throw new Exception("Cari listesi yüklenirken veritabanı hatası oluştu: " + ex.Message, ex);
            }
        }

        public List<CariBakiyeView> AramaYap(string aramaMetni, int yil)
        {
            if (string.IsNullOrWhiteSpace(aramaMetni))
            {
                return Listele(yil);
            }

            string sql = @"
                SELECT 
                    c.Id AS CariID,
                    c.CariKod AS CariKodu,
                    c.Unvan,
                    c.Telefon,
                    c.AylikUcret,
                    c.BorclanmaAySayisi,
                    COALESCE(c.DevirBakiye, 0) AS DevirBakiye,
                    (
                        COALESCE(c.AylikUcret, 0) +
                        COALESCE(c.DevirBakiye, 0) +
                        COALESCE((
                            SELECT SUM(h.Tutar)
                            FROM CariHareketler h
                            WHERE h.CariId = c.Id
                              AND h.IslemTipi = 'Borc'
                              AND h.Aciklama NOT LIKE 'Otomatik Aylık Muhasebe Ücreti Borçlandırma%'
                              AND CAST(strftime('%Y', h.IslemTarihi) AS INTEGER) = @Yil
                        ), 0)
                    ) AS ToplamBorc,
                    COALESCE((
                        SELECT SUM(h.Tutar)
                        FROM CariHareketler h
                        WHERE h.CariId = c.Id
                          AND h.IslemTipi = 'Tahsilat'
                          AND CAST(strftime('%Y', h.IslemTarihi) AS INTEGER) = @Yil
                    ), 0) AS ToplamAlacak,
                    (
                        COALESCE(c.AylikUcret, 0) +
                        COALESCE(c.DevirBakiye, 0) +
                        COALESCE((
                            SELECT SUM(h.Tutar)
                            FROM CariHareketler h
                            WHERE h.CariId = c.Id
                              AND h.IslemTipi = 'Borc'
                              AND h.Aciklama NOT LIKE 'Otomatik Aylık Muhasebe Ücreti Borçlandırma%'
                              AND CAST(strftime('%Y', h.IslemTarihi) AS INTEGER) = @Yil
                        ), 0) -
                        COALESCE((
                            SELECT SUM(h.Tutar)
                            FROM CariHareketler h
                            WHERE h.CariId = c.Id
                              AND h.IslemTipi = 'Tahsilat'
                              AND CAST(strftime('%Y', h.IslemTarihi) AS INTEGER) = @Yil
                        ), 0)
                    ) AS Bakiye
                FROM Cariler c
                WHERE c.Durum = 1
                  AND (c.Unvan LIKE @Metin OR c.CariKod LIKE @Metin)
                  AND c.Donem = @Yil
                ORDER BY c.Id ASC;";

            try
            {
                using (var conn = DbHelper.GetConnection())
                {
                    return conn.Query<CariBakiyeView>(sql, new { Metin = $"%{aramaMetni.Trim()}%", Yil = yil }).ToList();
                }
            }
            catch (Exception ex)
            {
                throw new Exception("Cari araması yapılırken hatası oluştu: " + ex.Message, ex);
            }
        }

        public Cari? GetById(int cariId)
        {
            const string sql = @"SELECT 
                    Id AS CariID, CariKod AS CariKodu, Unvan, YetkiliKisi, Telefon,
                    Eposta, Adres, AylikUcret, BorclanmaAySayisi, DevirBakiye,
                    ToplamBorc, ToplamAlacak AS ToplamTahsilat,
                    OlusturmaTarihi AS KayitTarihi, Durum, SonDevirTarihi
                FROM Cariler WHERE Id = @CariID;";

            try
            {
                using (var conn = DbHelper.GetConnection())
                {
                    return conn.QueryFirstOrDefault<Cari>(sql, new { CariID = cariId });
                }
            }
            catch (Exception ex)
            {
                throw new Exception("Cari detayları alınırken hata oluştu: " + ex.Message, ex);
            }
        }

        public bool Ekle(Cari cari)
        {
            cari.Unvan = MetinTemizle(cari.Unvan);
            cari.YetkiliKisi = MetinTemizle(cari.YetkiliKisi);
            var mevcutAktif = UnvanVeYetkiliIleBul(cari.Unvan, cari.YetkiliKisi, aktifMi: true);
            if (mevcutAktif != null)
            {
                string yetkiliBilgi = string.IsNullOrEmpty(cari.YetkiliKisi) ? "Belirtilmemiş" : cari.YetkiliKisi;
                throw new InvalidOperationException(
                    $"'{cari.Unvan}' (Yetkili: {yetkiliBilgi}) bilgilerine sahip bir cari kartı sistemde zaten kayıtlı ({mevcutAktif.CariKodu}). Lütfen farklı bir ünvan veya yetkili kişi giriniz.");
            }

            // INSERT sonrası yeni ID'yi last_insert_rowid() ile alıyoruz
            const string sql = @"
                INSERT INTO Cariler 
                (CariKod, Unvan, YetkiliKisi, Telefon, Eposta, Adres, AylikUcret, 
                 BorclanmaAySayisi, DevirBakiye, ToplamBorc, ToplamAlacak, Bakiye, 
                 OlusturmaTarihi, Durum, Donem)
                VALUES 
                (@CariKodu, @Unvan, @YetkiliKisi, @Telefon, @Eposta, @Adres, @AylikUcret, 
                 @BorclanmaAySayisi, @DevirBakiye, @ToplamBorc, @ToplamTahsilat, @Bakiye, 
                 datetime('now', 'localtime'), 1, @Donem);
                SELECT last_insert_rowid();";

            try
            {
                using (var conn = DbHelper.GetConnection())
                {
                    var parametreler = new
                    {
                        cari.CariKodu,
                        cari.Unvan,
                        cari.YetkiliKisi,
                        cari.Telefon,
                        cari.Eposta,
                        cari.Adres,
                        cari.AylikUcret,
                        cari.BorclanmaAySayisi,
                        cari.DevirBakiye,
                        cari.ToplamBorc,
                        cari.ToplamTahsilat,
                        Bakiye = cari.ToplamBorc - cari.ToplamTahsilat,
                        Donem = DateTime.Now.Year
                    };

                    // Yeni ID'yi al ve modele set et
                    object? result = conn.ExecuteScalar(sql, parametreler);
                    if (result != null && result != DBNull.Value)
                    {
                        cari.CariID = Convert.ToInt32(result);
                        return true;
                    }
                    return false;
                }
            }
            catch (Exception ex)
            {
                throw new Exception("Cari kaydedilirken hata oluştu: " + ex.Message, ex);
            }
        }

        public bool Guncelle(Cari cari)
        {
            cari.Unvan = MetinTemizle(cari.Unvan);
            cari.YetkiliKisi = MetinTemizle(cari.YetkiliKisi);
            var mevcutAktif = UnvanVeYetkiliIleBul(cari.Unvan, cari.YetkiliKisi, aktifMi: true, haricCariId: cari.CariID);
            if (mevcutAktif != null)
            {
                string yetkiliBilgi = string.IsNullOrEmpty(cari.YetkiliKisi) ? "Belirtilmemiş" : cari.YetkiliKisi;
                throw new InvalidOperationException(
                    $"'{cari.Unvan}' (Yetkili: {yetkiliBilgi}) bilgilerine sahip başka bir cari kartı sistemde zaten kayıtlı ({mevcutAktif.CariKodu}). Lütfen farklı bir ünvan veya yetkili kişi giriniz.");
            }

            const string sql = @"
                UPDATE Cariler 
                SET 
                    Unvan = @Unvan,
                    YetkiliKisi = @YetkiliKisi,
                    Telefon = @Telefon,
                    Eposta = @Eposta,
                    Adres = @Adres,
                    AylikUcret = @AylikUcret,
                    BorclanmaAySayisi = @BorclanmaAySayisi,
                    DevirBakiye = @DevirBakiye
                WHERE Id = @CariID;";

            try
            {
                using (var conn = DbHelper.GetConnection())
                {
                    var parametreler = new
                    {
                        cari.CariID,
                        cari.Unvan,
                        cari.YetkiliKisi,
                        cari.Telefon,
                        cari.Eposta,
                        cari.Adres,
                        cari.AylikUcret,
                        cari.BorclanmaAySayisi,
                        cari.DevirBakiye
                    };

                    int rows = conn.Execute(sql, parametreler);
                    return rows > 0;
                }
            }
            catch (Exception ex)
            {
                throw new Exception("Cari güncellenirken hata oluştu: " + ex.Message, ex);
            }
        }

        private static bool _kolonKontrolYapildi = false;

        private static void SilinmeTarihiKolonKontrol(IDbConnection conn, IDbTransaction? transaction = null)
        {
            if (_kolonKontrolYapildi) return;
            try
            {
                var columns = conn.Query<string>("SELECT name FROM pragma_table_info('Cariler')", transaction: transaction);
                if (!columns.Any(c => c.Equals("SilinmeTarihi", StringComparison.OrdinalIgnoreCase)))
                {
                    conn.Execute("ALTER TABLE Cariler ADD COLUMN SilinmeTarihi TEXT NULL;", transaction: transaction);
                }
                _kolonKontrolYapildi = true;
            }
            catch { }
        }

        public bool Sil(int cariId)
        {
            if (cariId <= 0) return false;

            using (var conn = DbHelper.GetConnection())
            {
                SilinmeTarihiKolonKontrol(conn);
                const string sql = "UPDATE Cariler SET Durum = 0, SilinmeTarihi = datetime('now', 'localtime') WHERE Id = @CariID";
                int rows = conn.Execute(sql, new { CariID = cariId });
                return rows > 0;
            }
        }

        public bool GeriYukle(int cariId)
        {
            if (cariId <= 0) return false;

            var cari = GetById(cariId);
            if (cari != null)
            {
                string temizUnvan = MetinTemizle(cari.Unvan);
                string temizYetkili = MetinTemizle(cari.YetkiliKisi);
                var mevcutAktif = UnvanVeYetkiliIleBul(temizUnvan, temizYetkili, aktifMi: true, haricCariId: cariId);
                if (mevcutAktif != null)
                {
                    string yetkiliBilgi = string.IsNullOrEmpty(temizYetkili) ? "Belirtilmemiş" : temizYetkili;
                    throw new InvalidOperationException(
                        $"'{temizUnvan}' (Yetkili: {yetkiliBilgi}) bilgilerine sahip aktif bir cari kartı zaten mevcut ({mevcutAktif.CariKodu}). Önce aktif kaydın ünvanını/yetkilisini değiştirin veya silin.");
                }
            }

            using (var conn = DbHelper.GetConnection())
            {
                SilinmeTarihiKolonKontrol(conn);
                const string sql = "UPDATE Cariler SET Durum = 1, SilinmeTarihi = NULL WHERE Id = @CariID";
                int rows = conn.Execute(sql, new { CariID = cariId });
                return rows > 0;
            }
        }

        public bool KaliciSil(int cariId)
        {
            if (cariId <= 0) return false;

            using (var conn = DbHelper.GetConnection())
            {
                conn.Open();

                using (var transaction = conn.BeginTransaction())
                {
                    try
                    {
                        string sqlHareketler = "DELETE FROM CariHareketler WHERE CariId = @CariID";
                        conn.Execute(sqlHareketler, new { CariID = cariId }, transaction: transaction);

                        string sqlArsiv = "DELETE FROM CariDevirArsiv WHERE CariID = @CariID";
                        conn.Execute(sqlArsiv, new { CariID = cariId }, transaction: transaction);

                        string sqlAylikUcret = "DELETE FROM CariAylikUcretler WHERE CariID = @CariID";
                        conn.Execute(sqlAylikUcret, new { CariID = cariId }, transaction: transaction);

                        string sqlCari = "DELETE FROM Cariler WHERE Id = @CariID";
                        int rows = conn.Execute(sqlCari, new { CariID = cariId }, transaction: transaction);

                        transaction.Commit();
                        return rows > 0;
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }

        public int CopKutusunuBosalt()
        {
            using (var conn = DbHelper.GetConnection())
            {
                conn.Open();
                using (var transaction = conn.BeginTransaction())
                {
                    try
                    {
                        string sqlHareketler = "DELETE FROM CariHareketler WHERE CariId IN (SELECT Id FROM Cariler WHERE Durum = 0)";
                        conn.Execute(sqlHareketler, transaction: transaction);

                        string sqlArsiv = "DELETE FROM CariDevirArsiv WHERE CariID IN (SELECT Id FROM Cariler WHERE Durum = 0)";
                        conn.Execute(sqlArsiv, transaction: transaction);

                        string sqlAylikUcret = "DELETE FROM CariAylikUcretler WHERE CariID IN (SELECT Id FROM Cariler WHERE Durum = 0)";
                        conn.Execute(sqlAylikUcret, transaction: transaction);

                        string sqlCari = "DELETE FROM Cariler WHERE Durum = 0";
                        int rows = conn.Execute(sqlCari, transaction: transaction);

                        transaction.Commit();
                        return rows;
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }

        public List<CariCopKutusuView> CopKutusunuListele()
        {
            string sql = @"
                SELECT 
                    Id AS CariID, 
                    CariKod AS CariKodu, 
                    Unvan, 
                    Telefon, 
                    AylikUcret,
                    DevirBakiye, 
                    ToplamBorc, 
                    ToplamAlacak,
                    (ToplamBorc - ToplamAlacak) AS Bakiye,
                    SilinmeTarihi,
                    Donem
                FROM Cariler
                WHERE Durum = 0
                ORDER BY SilinmeTarihi DESC;";

            try
            {
                using (var conn = DbHelper.GetConnection())
                {
                    SilinmeTarihiKolonKontrol(conn);
                    return conn.Query<CariCopKutusuView>(sql).ToList();
                }
            }
            catch
            {
                return new List<CariCopKutusuView>();
            }
        }

        public int CopKutusuAdetGetir()
        {
            try
            {
                using (var conn = DbHelper.GetConnection())
                {
                    SilinmeTarihiKolonKontrol(conn);
                    return conn.ExecuteScalar<int>("SELECT COUNT(*) FROM Cariler WHERE Durum = 0");
                }
            }
            catch
            {
                return 0;
            }
        }

        public int OtomatikCopKutusuTemizle()
        {
            try
            {
                using (var conn = DbHelper.GetConnection())
                {
                    SilinmeTarihiKolonKontrol(conn);
                    conn.Open();
                    using (var transaction = conn.BeginTransaction())
                    {
                        try
                        {
                            string sqlEskiSilinenler = @"
                                SELECT Id FROM Cariler 
                                WHERE Durum = 0 AND SilinmeTarihi IS NOT NULL AND SilinmeTarihi < datetime('now', '-30 days', 'localtime')";

                            var silinecekIdler = conn.Query<int>(sqlEskiSilinenler, transaction: transaction).ToList();

                            if (silinecekIdler.Count == 0)
                            {
                                transaction.Commit();
                                return 0;
                            }

                            string sqlHareketler = "DELETE FROM CariHareketler WHERE CariId IN @Idler";
                            conn.Execute(sqlHareketler, new { Idler = silinecekIdler }, transaction: transaction);

                            string sqlArsiv = "DELETE FROM CariDevirArsiv WHERE CariID IN @Idler";
                            conn.Execute(sqlArsiv, new { Idler = silinecekIdler }, transaction: transaction);

                            string sqlAylikUcret = "DELETE FROM CariAylikUcretler WHERE CariID IN @Idler";
                            conn.Execute(sqlAylikUcret, new { Idler = silinecekIdler }, transaction: transaction);

                            string sqlCari = "DELETE FROM Cariler WHERE Id IN @Idler";
                            int rows = conn.Execute(sqlCari, new { Idler = silinecekIdler }, transaction: transaction);

                            transaction.Commit();
                            return rows;
                        }
                        catch
                        {
                            transaction.Rollback();
                            return 0;
                        }
                    }
                }
            }
            catch
            {
                return 0;
            }
        }

        public bool PasifeAl(int cariId)
        {
            const string sql = @"UPDATE Cariler SET Durum = 0 WHERE Id = @CariID;";

            try
            {
                using (var conn = DbHelper.GetConnection())
                {
                    int rows = conn.Execute(sql, new { CariID = cariId });
                    return rows > 0;
                }
            }
            catch (Exception ex)
            {
                throw new Exception("Cari pasife alınırken hata oluştu: " + ex.Message, ex);
            }
        }

        public string OtomatikCariKoduUret()
        {
            const string sql = @"
                SELECT MAX(CAST(substr(CariKod, 5) AS INTEGER)) 
                FROM Cariler;";

            try
            {
                using (var conn = DbHelper.GetConnection())
                {
                    object? result = conn.ExecuteScalar(sql);
                    int lastNum = (result != null && result != DBNull.Value) ? Convert.ToInt32(result) : 0;

                    if (lastNum == 0)
                        return "CAR-001";

                    return $"CAR-{(lastNum + 1):D3}";
                }
            }
            catch
            {
                return "CAR-001";
            }
        }

        public bool BuYilDevirYapilmisMi(int yil)
        {
            const string sql = @"
                SELECT COUNT(*) 
                FROM CariDevirArsiv 
                WHERE DevirYili = @HedefYil";
            
            try
            {
                using (var conn = DbHelper.GetConnection())
                {
                    int count = conn.ExecuteScalar<int>(sql, new { HedefYil = yil + 1 });
                    return count > 0;
                }
            }
            catch
            {
                return false;
            }
        }

        public int YilSonuDevir(int kaynakYil, int hedefYil)
        {
            int islenenSayi = 0;

            using (var conn = DbHelper.GetConnection())
            {
                conn.Open();

                using (var transaction = conn.BeginTransaction())
                {
                    try
                    {
                        try
                        {
                            var cols = conn.Query<string>("SELECT name FROM pragma_table_info('CariDevirArsiv')", transaction: transaction);
                            if (!cols.Any(c => c.Equals("EskiToplamBorc", StringComparison.OrdinalIgnoreCase)))
                            {
                                conn.Execute("ALTER TABLE CariDevirArsiv ADD COLUMN EskiToplamBorc NUMERIC NULL;", transaction: transaction);
                            }
                            if (!cols.Any(c => c.Equals("EskiToplamAlacak", StringComparison.OrdinalIgnoreCase)))
                            {
                                conn.Execute("ALTER TABLE CariDevirArsiv ADD COLUMN EskiToplamAlacak NUMERIC NULL;", transaction: transaction);
                            }
                        }
                        catch { }

                        string sqlCariler = @"
                            SELECT 
                                c.Id, 
                                COALESCE(c.AylikUcret, 0) AS AylikUcret,
                                COALESCE(c.DevirBakiye, 0) AS DevirBakiye,
                                COALESCE((
                                    SELECT SUM(h.Tutar)
                                    FROM CariHareketler h
                                    WHERE h.CariId = c.Id
                                      AND h.IslemTipi = 'Borc'
                                      AND h.Aciklama NOT LIKE 'Otomatik Aylık Muhasebe Ücreti Borçlandırma%'
                                      AND CAST(strftime('%Y', h.IslemTarihi) AS INTEGER) = @KaynakYil
                                ), 0) AS KaynakEkBorclar,
                                COALESCE((
                                    SELECT SUM(h.Tutar)
                                    FROM CariHareketler h
                                    WHERE h.CariId = c.Id
                                      AND h.IslemTipi = 'Tahsilat'
                                      AND CAST(strftime('%Y', h.IslemTarihi) AS INTEGER) = @KaynakYil
                                ), 0) AS KaynakTahsilatlar
                            FROM Cariler c
                            WHERE c.Durum = 1 
                              AND (c.SonDevirTarihi IS NULL OR CAST(strftime('%Y', c.SonDevirTarihi) AS INTEGER) < @KaynakYil)";

                        var cariler = conn.Query<dynamic>(sqlCariler, new { KaynakYil = kaynakYil }, transaction: transaction).ToList();

                        foreach (var cari in cariler)
                        {
                            int cariId = Convert.ToInt32(cari.Id);
                            decimal aylikUcret = Convert.ToDecimal(cari.AylikUcret);
                            decimal eskiDevirBakiye = Convert.ToDecimal(cari.DevirBakiye);
                            decimal kaynakEkBorclar = Convert.ToDecimal(cari.KaynakEkBorclar);
                            decimal eskiToplamAlacak = Convert.ToDecimal(cari.KaynakTahsilatlar);
                            
                            // Gerçek Eski Toplam Borç: Yıllık Ücret + Devir Bakiye + Kaynak Yılın Manuel Ek Borçları
                            decimal eskiToplamBorc = aylikUcret + eskiDevirBakiye + kaynakEkBorclar;
                            
                            // Yeni Devir Bakiye = Devreden Net Kalan Bakiye
                            decimal kalanBakiye = eskiToplamBorc - eskiToplamAlacak;
                            decimal yeniDevirBakiye = kalanBakiye;

                            string sqlUpdate = @"
                                UPDATE Cariler 
                                SET 
                                    DevirBakiye = @YeniDevirBakiye,
                                    ToplamBorc = @YeniDevirBakiye + @AylikUcret,
                                    ToplamAlacak = 0,
                                    Bakiye = @YeniDevirBakiye + @AylikUcret,
                                    SonDevirTarihi = datetime('now', 'localtime'),
                                    Donem = @HedefYil
                                WHERE Id = @CariID";

                            conn.Execute(sqlUpdate, new
                            {
                                CariID = cariId,
                                YeniDevirBakiye = yeniDevirBakiye,
                                AylikUcret = aylikUcret,
                                HedefYil = hedefYil
                            }, transaction: transaction);

                            string sqlArsiv = @"
                                INSERT INTO CariDevirArsiv (CariID, EskiDevirBakiye, YeniDevirBakiye, KalanBakiye, EskiToplamBorc, EskiToplamAlacak, DevirYili, DevirTarihi)
                                VALUES (@CariID, @EskiDevirBakiye, @YeniDevirBakiye, @KalanBakiye, @EskiToplamBorc, @EskiToplamAlacak, @DevirYili, datetime('now', 'localtime'))";

                            conn.Execute(sqlArsiv, new
                            {
                                CariID = cariId,
                                EskiDevirBakiye = eskiDevirBakiye,
                                YeniDevirBakiye = yeniDevirBakiye,
                                KalanBakiye = kalanBakiye,
                                EskiToplamBorc = eskiToplamBorc,
                                EskiToplamAlacak = eskiToplamAlacak,
                                DevirYili = hedefYil
                            }, transaction: transaction);

                            islenenSayi++;
                        }

                        transaction.Commit();
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }

            return islenenSayi;
        }

        public int DevirGeriAl()
        {
            int geriAlinanSayi = 0;

            using (var conn = DbHelper.GetConnection())
            {
                conn.Open();

                using (var transaction = conn.BeginTransaction())
                {
                    try
                    {
                        string sqlCariler = @"
                            SELECT 
                                Id, 
                                COALESCE(AylikUcret, 0) AS AylikUcret,
                                COALESCE(DevirBakiye, 0) AS DevirBakiye,
                                COALESCE(ToplamBorc, 0) AS ToplamBorc,
                                COALESCE(ToplamAlacak, 0) AS ToplamAlacak,
                                COALESCE(Bakiye, 0) AS Bakiye,
                                SonDevirTarihi 
                            FROM Cariler 
                            WHERE SonDevirTarihi IS NOT NULL AND Durum = 1";

                        var cariler = conn.Query<dynamic>(sqlCariler, transaction: transaction).ToList();

                        foreach (var cari in cariler)
                        {
                            string sqlArsiv = @"
                                SELECT 
                                    EskiDevirBakiye,
                                    YeniDevirBakiye,
                                    KalanBakiye,
                                    EskiToplamBorc,
                                    EskiToplamAlacak,
                                    DevirYili,
                                    Id AS ArsivID
                                FROM CariDevirArsiv 
                                WHERE CariID = @CariID 
                                ORDER BY Id DESC
                                LIMIT 1";

                            var arsiv = conn.QueryFirstOrDefault<dynamic>(sqlArsiv, new { CariID = cari.Id }, transaction: transaction);

                            if (arsiv != null)
                            {
                                decimal eskiDevirBakiye = Convert.ToDecimal(arsiv.EskiDevirBakiye);
                                decimal eskiToplamAlacak = arsiv.EskiToplamAlacak != null ? Convert.ToDecimal(arsiv.EskiToplamAlacak) : 0m;
                                decimal eskiToplamBorc = arsiv.EskiToplamBorc != null && Convert.ToDecimal(arsiv.EskiToplamBorc) > 0
                                    ? Convert.ToDecimal(arsiv.EskiToplamBorc)
                                    : (Convert.ToDecimal(cari.AylikUcret) + eskiDevirBakiye);
                                
                                decimal eskiBakiye = eskiToplamBorc - eskiToplamAlacak;
                                int eskiDonem = Convert.ToInt32(arsiv.DevirYili) - 1;

                                string sqlUpdate = @"
                                    UPDATE Cariler 
                                    SET 
                                        DevirBakiye = @EskiDevirBakiye,
                                        ToplamBorc = @EskiToplamBorc,
                                        ToplamAlacak = @EskiToplamAlacak,
                                        Bakiye = @EskiBakiye,
                                        SonDevirTarihi = NULL,
                                        Donem = @EskiDonem
                                    WHERE Id = @CariID";

                                conn.Execute(sqlUpdate, new
                                {
                                    CariID = cari.Id,
                                    EskiDevirBakiye = eskiDevirBakiye,
                                    EskiToplamBorc = eskiToplamBorc,
                                    EskiToplamAlacak = eskiToplamAlacak,
                                    EskiBakiye = eskiBakiye,
                                    EskiDonem = eskiDonem
                                }, transaction: transaction);

                                string sqlArsivSil = "DELETE FROM CariDevirArsiv WHERE Id = @ArsivID";
                                conn.Execute(sqlArsivSil, new { ArsivID = arsiv.ArsivID }, transaction: transaction);

                                geriAlinanSayi++;
                            }
                        }

                        transaction.Commit();
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }

            return geriAlinanSayi;
        }

        public bool DevirYapilmisMi()
        {
            const string sql = "SELECT COUNT(*) FROM Cariler WHERE SonDevirTarihi IS NOT NULL AND Durum = 1";

            try
            {
                using (var conn = DbHelper.GetConnection())
                {
                    int count = conn.ExecuteScalar<int>(sql);
                    return count > 0;
                }
            }
            catch
            {
                return false;
            }
        }

        public DateTime? SonDevirTarihiKontrol()
        {
            const string sql = "SELECT MAX(SonDevirTarihi) FROM Cariler WHERE Durum = 1";

            try
            {
                using (var conn = DbHelper.GetConnection())
                {
                    return conn.QueryFirstOrDefault<DateTime?>(sql);
                }
            }
            catch
            {
                return null;
            }
        }

        public List<decimal> AylikUcretleriGetir(int cariId)
        {
            var sonuc = new List<decimal>();
            
            try
            {
                using (var conn = DbHelper.GetConnection())
                {
                    string sql = @"
                        SELECT Ucret 
                        FROM CariAylikUcretler 
                        WHERE CariID = @CariID 
                        ORDER BY AyIndex ASC";
                    
                    var list = conn.Query<decimal>(sql, new { CariID = cariId }).ToList();
                    
                    for (int i = 0; i < 12; i++)
                    {
                        if (i < list.Count)
                            sonuc.Add(list[i]);
                        else
                            sonuc.Add(0);
                    }
                }
            }
            catch
            {
                for (int i = 0; i < 12; i++)
                    sonuc.Add(0);
            }
            
            return sonuc;
        }

        public bool AylikUcretleriGuncelle(int cariId, List<AylikUcret> aylikUcretler)
        {
            try
            {
                using (var conn = DbHelper.GetConnection())
                {
                    conn.Open();
                    using (var transaction = conn.BeginTransaction())
                    {
                        string sqlDelete = "DELETE FROM CariAylikUcretler WHERE CariID = @CariID";
                        conn.Execute(sqlDelete, new { CariID = cariId }, transaction);
                        
                        string sqlInsert = @"
                            INSERT INTO CariAylikUcretler (CariID, AyIndex, AyAdi, Ucret)
                            VALUES (@CariID, @AyIndex, @AyAdi, @Ucret)";
                        
                        foreach (var item in aylikUcretler)
                        {
                            conn.Execute(sqlInsert, new
                            {
                                CariID = cariId,
                                item.AyIndex,
                                item.AyAdi,
                                item.Ucret
                            }, transaction);
                        }
                        
                        decimal toplam = aylikUcretler.Sum(x => x.Ucret);
                        
                        string sqlUpdate = @"
                            UPDATE Cariler 
                            SET AylikUcret = @Toplam 
                            WHERE Id = @CariID";
                        
                        conn.Execute(sqlUpdate, new { CariID = cariId, Toplam = toplam }, transaction);
                        
                        transaction.Commit();
                        return true;
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception("Aylık ücretler güncellenirken hata oluştu: " + ex.Message);
            }
        }
    }
}