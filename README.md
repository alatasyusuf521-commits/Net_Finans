# NetFinans - Cari ve Muhasebe Yönetim Sistemi

NetFinans, muhasebe büroları ve işletmeler için geliştirilmiş; müşteri cari takibi, hizmet/satış borçlandırmaları, hızlı tahsilat işlemleri ve dönemlik (yıl sonu) devir süreçlerini yöneten masaüstü yazılımıdır.

---

## 📌 Proje Hakkında

Bu proje, karmaşık veritabanı sunucu kurulumlarına (MSSQL vb.) ihtiyaç duymadan, tek bir klasör üzerinden bağımsız (standalone) olarak çalışabilen hafif ve güvenilir bir cari yönetim çözümüdür. SQLite altyapısı sayesinde veriler yerel dosyada tutulur ve taşınması oldukça kolaydır.

---

## 🚀 Temel İşlevler

- **Cari Kart Yönetimi:** Müşteri/Cari kayıtları oluşturma, arama ve yıllık hizmet ücreti tanımlama.
- **Borçlandırma ve Tahsilat:** Müşterilere özel hizmet/satış borç kaydı girme ve anlık tahsilat takibi.
- **Otomatik Yıl Sonu Devri:** 
  - Önceki yıldan kalan net bakiyeyi yeni yıla otomatik devir bakiyesi olarak aktarma.
  - İhtiyaç halinde devri geriye alma (`Devir Geri Al`) ve verileri arşivden yükleme.
  - Dönem tabanlı filtreleme sayesinde mükerrer hesaplamaların önüne geçme.
- **Cari Ekstre:** Müşterilerin geçmişe dönük tüm borç/alacak hareketlerinin dökümü ve yürüyen bakiye takibi.
- **Finansal Göstergeler:** Dönem bazlı Toplam Borç, Toplam Alacak ve Net Kalan Bakiye özet kartları.

---

## 🛠️ Teknik Mimari

- **Platform:** C# / .NET (Windows Forms)
- **Veritabanı:** SQLite3 (Sunucusuz, bağımsız veritabanı dosyası)
- **Mimari:** Katmanlı Yapı (UI, Service, Data Access)
