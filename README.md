# Otobüs Bileti Rezervasyon Sistemi

Fırat Üniversitesi Teknoloji Fakültesi Yazılım Mühendisliği Bölümü **YMH219 – Nesne Tabanlı Programlama** dersi kapsamında geliştirilmiş, katmanlı mimariye sahip masaüstü otobüs bileti rezervasyon uygulamasıdır.

## Projenin Amacı

Şehirlerarası yolcu taşımacılığı süreçlerinde firma yöneticilerinin (**Admin**) ve müşterilerin (**Customer**) otobüs, sefer, koltuk ve bilet işlemlerini tek bir masaüstü uygulaması üzerinden hızlı, düzenli ve güvenli biçimde yönetmesini sağlamaktır.

## Temel Özellikler

- **Kimlik Doğrulama ve Rol Yönetimi:** Kayıt, giriş ve çıkış işlemleri; `Admin` ve `Customer` rollerine göre otomatik arayüz yönlendirmesi; PBKDF2 (SHA-256) ve rastgele salt ile parola güvenliği.
- **Yönetici (Admin) Modülü:** Otobüs tanımlama (2+1 ve 2+2 düzenleri), sefer planlama/silme, çakışma ve tarih doğrulamaları, bilet listeleme, PNR iptali ve PDF rapor dışa aktarma.
- **Müşteri (Customer) Modülü:** Sefer arama, dinamik koridor boşluklu koltuk haritasından koltuk seçimi, bilet satın alma, PNR kodu ile bilet görüntüleme ve iptal etme.
- **Akıllı Sefer Asistanı:** Google Gemini API (`gemini-3.5-flash-lite`) ile veritabanındaki güncel sefer verilerine dayalı Türkçe soru-cevap desteği.

## Kullanılan Teknolojiler

| Katman | Teknoloji / Araç |
| :--- | :--- |
| **Platform ve Dil** | C# / .NET 10.0 |
| **Masaüstü Arayüzü** | Windows Forms & DevExpress (WXI Skin) |
| **ORM / Veri Erişimi** | Entity Framework Core (Code First) |
| **Veritabanı** | SQL Server LocalDB |
| **Yapay Zeka** | Google Gemini API (`HttpClient`, `System.Text.Json`) |
| **Güvenlik** | PBKDF2 (SHA-256) & Salt |
| **Sürüm Kontrolü** | Git & GitHub (Feature-Branch) |

## Kurulum ve Çalıştırma

### Gereksinimler
- **.NET 10.0 SDK**
- **SQL Server LocalDB**
- **DevExpress WinForms** bileşenleri (projeyi derleyebilmek için)
- **Visual Studio** (önerilir) veya komut satırı (`dotnet` CLI)

### 1. Depoyu Klonlayın
1. Terminalde veya PowerShell'de aşağıdaki komutu çalıştırarak projeyi bilgisayarınıza indirin:
```bash
git clone https://github.com/GurkanBugdaycioglu/Otobus-Bileti-Rezervasyon-Sistemi.git
cd Otobus-Bileti-Rezervasyon-Sistemi
```
2. Güvenlik gerekçesiyle bu dosya GitHub deposuna dahil edilmemiştir. OtobusBileti.UI proje klasörünün içine appsettings.Development.json adında yeni bir dosya oluşturun ve aşağıdaki içeriği ekleyin:
```bash
{
    "Gemini": {
        "ApiKey": "BURAYA_GEMINI_API_ANAHTARINIZI_GIRIN",
        "Model": "gemini-3.5-flash-lite"
    }
}
```
3. Visual Studio ile: Çözüm dosyasını açın, OtobusBileti.UI projesini başlangıç projesi (Startup Project) olarak ayarlayın ve F5 ile çalıştırın.
Terminal ile:
```bash
dotnet restore
dotnet run --project OtobusBileti.UI/OtobusBileti.UI.csproj
```
## Varsayılan Test Hesapları

| Rol | E-posta | Şifre |
| :--- | :--- | :--- |
| **Admin** | `admin@admin.com` | `admin123` |
| **Müşteri** | `123@123.com` | `123456` |

## Geliştirici
- **Gürkan Mustafa Buğdaycıoğlu** — Aralık 2026