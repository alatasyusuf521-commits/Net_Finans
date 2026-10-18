# NetFinans - Cari ve Muhasebe Yönetim Sistemi

NetFinans, muhasebe büroları ve işletmeler için geliştirilmiş; müşteri cari takibi, hizmet/satış borçlandırmaları, hızlı tahsilat işlemleri ve dönemlik (yıl sonu) devir süreçlerini yöneten masaüstü yazılımıdır.

---

## 🚀 Öne Çıkan Özellikler

- **Cari Kart Yönetimi:** Müşteri/Cari kayıtları oluşturma, arama ve yıllık hizmet ücreti tanımlama.
- **Hızlı Tahsilat ve Borç Ekleme:** Müşterilere özel hizmet/satış borç kaydı ve tahsilat girişleri.
- **Dinamik Yıl Sonu Devir Süreci:**
  - Önceki yıldan kalan net borç/alacak bakiyesinin yeni yıla otomatik devri (`Devir Bakiye`).
  - `Devir Geri Al` mekanizması ile güvenli arşivleme ve geriye dönük işlem iptali.
  - SQLite tabanlı dinamik dönem filtrelemesi (`strftime('%Y', IslemTarihi)`) ile mükerrer borç/tahsilat düşümlerinin önlenmesi.
- **Cari Ekstre ve Detaylı Raporlama:** Müşterilerin geçmişe dönük borç/alacak hareketlerinin dökümü ve yürüyen bakiye takibi.
- **Dinamik Dashboard ve Özet Kartları:** Dönem bazlı Toplam Borç, Toplam Alacak ve Net Kalan Bakiye göstergeleri.

---

## 🛠️ Teknoloji Yığını

- **Dil / Framework:** C# / .NET (Windows Forms)
- **Veritabanı:** SQLite3 (Herhangi bir SQL Server kurulumu gerektirmeden bağımsız/standalone çalışır)
- **Mimari / Pattern:** Katmanlı Mimari (Form, Service, Data/DbHelper)

---

## 📦 Kurulum ve Çalıştırma

1. **Geliştirici Kurulumu (.NET SDK ile):**
   ```bash
   git clone [https://github.com/alatasyusuf521-commits/NetFinans.git](https://github.com/alatasyusuf521-commits/NetFinans.git)
   cd NetFinans
   dotnet build
   dotnet run
