# ZeroRoute

**No VPN. No Detours. Just Connection.**

[English](README.md) · [Test raporu](docs/TESTS.md) · [Uyumluluk](docs/COMPATIBILITY.md) · [İlerleme](PROGRESS.md)

Windows 10 ve 11 x64 için deneysel yerel TLS aracı. Seçili alan adlarına giden bağlantılarda ilk TLS mesajının kayıtlarını düzenler. Uzak bir aracı sunucuya ihtiyaç duymaz. Sürücü, yönetici yetkisi, kök sertifika, reklam, üyelik ve telemetri yoktur.

**0.1.0-alpha.2** yalnızca oturuma özel PAC ayarını kullanan uygulamalarda çalışır. Bu bilgisayarda Windows DNS’i iki Discord alan adını çözemedi. İsteğe bağlı Cloudflare seçeneğiyle genel ağ geçidi API’si HTTP 200, CDN kökü HTTP 403 döndürdü. [Web giriş ekranı açıldı, masaüstünde güncelleyici DNS hatası verdi](docs/alpha2/CLIENTS.md). Oturum açma, medya ve ses henüz doğrulanmadı. [16 Aralık test raporu](docs/alpha2/README.md).

![Gerçek uygulamada motorun etkinleştirilmesi, Discord Only seçimi ve oyun istisnaları](docs/images/preview-tr.gif)

[Tanıtım videosunun kaynakları ve üretim kılavuzu](marketing/README.md) · [Ana ekran](docs/images/home.png) · [Çalışma modları](docs/images/modes.png)

## Kurulum ve kullanım

Windows 10 x64 derleme 19041 veya üzeri ya da Windows 11 x64 gerekir. .NET çalışma zamanı iki pakete de dahildir.

1. Dosyanın SHA-256 değerini bağımsız bir kaynaktan edindiğiniz güvenilir SHA256SUMS.txt ile karşılaştırın. Bu alfa imzasızdır. Windows güvenlik önlemlerini kapatmayın.
2. Geçerli kullanıcıya kurulum için Setup dosyasını çalıştırın. Taşınabilir kullanım için ZIP’in **tamamını** size ait bir klasöre çıkarıp ZeroRoute.exe dosyasını başlatın.
3. **Bağlantı** ekranından mod seçin. Sistem DNS’i varsayılandır. İsterseniz **Discord için HTTPS üzerinden DNS** seçeneğini açın. Cloudflare, motor üzerinden gelen Discord alan adlarını ve genel IP adresinizi görür. Windows DNS ayarları değişmez. **Uygulamalar** bölümüne isterseniz ek alan adı girin. Örneğin example.org girdisi alt alan adlarını da kapsar. Discord Only modunda ek alanlar kullanılmaz.
4. **Etkinleştir** düğmesine basın. Ardından **Uygulamalar** ekranından Discord Web’i veya eklediğiniz siteyi açın. Edge ya da Chrome kurulu olmalıdır. Deneysel Discord Desktop seçeneğinden önce Discord’u tepsi dahil tamamen kapatın. PAC destekleyen diğer uygulamalarda oturuma özel adresi kullanabilirsiniz. Sistem proxy ayarını değiştirmeyin.
5. **Bağlantı** ekranındaki bölünen kayıt sayısını kontrol edin. Motorun açık olması tek başına bir uygulamanın bağlandığını göstermez. Mod değişimi veya yeni oturum öncesi ilgili pencereleri kapatın. Yeni PAC adresi için uygulamayı buradan tekrar açın. Arka planda kalan tarayıcı süreçleri eski ayarı koruyabilir.
6. Ana ekrandaki Discord testi isteğe bağlıdır. Cloudflare seçiliyken ve motor çalışırken yalnızca HTTPS kontrolü yapılır, ping alanında çizgi görünür. Diğer durumlarda ping son ICMP örneğidir. Yanıt yoksa çizgi görünür. **Benchmark** içindeki yerel TLS testi çevrimdışı çalışır ve kişisel adres içermeyen JSON raporu verir. Ayrı **Ping testi** seçeneği sistem DNS’i ile discord.com adresine motor kapalı ve boşta açık durumdayken onar ICMP isteği gönderir. ICMP motor üzerinden geçmez.
7. **Gizle** tepsiye küçültür. Kapat düğmesi motoru da durdurur. Taşınabilir dizini taşımadan önce otomatik başlangıcı kapatın. Kurulu sürümü Windows Ayarları’ndan kaldırın. [Yerel veriler](PRIVACY.md) korunur.

## Özellikler ve sınırlar

| Alan | Durum |
| --- | --- |
| TLS ve TCP 443 | Windows üzerinde gerçek yerel TLS oturumu ve kayıt bölme testi geçti. HTTP/2 uzlaşmasını uçlar yapar. |
| Discord | Web, masaüstü, giriş, ses, yayın ve diğer özellikler için [ayrı test tablosu](docs/COMPATIBILITY.md) bulunur. |
| Gaming Shield | İşlem adı istisnaları ve UDP’yi kapsam dışında tutma. Oyun ve anti-cheat testleri bekliyor. |
| Servis sağlayıcıları | Yedi deneysel ön ayar aynı değerle başlar. Otomatik ISS sorgusu yapılmaz. |
| Kapsam dışı | UDP, QUIC, HTTP/3, sistem genelinde filtreleme ve IP engelleri. ECH nedeniyle alan adı eşleşmeyebilir. |
| Güncelleme | Yayın anahtarı ve depo ayarlanana kadar kapalıdır. |

## Performans

Windows 11’de [20 yerel TLS karşılaştırmasında](docs/alpha2/README.md) ortanca RTT farkı +0,027 ms, eşleşmiş indirme değişiminin ortancası −%1,36 oldu. Boşta motor yaklaşık 33,4 MiB kullandı. 30 MB ve %1’den az indirme kaybı hedefleri açık. [Önceki ölçümler](docs/TESTS.md) korunuyor. Bu sonuçlar internet hızını veya oyun performansını göstermez.

## Derleme ve katkı

PowerShell 7, .NET SDK 10.0.405 ve rustfmt içeren Rust 1.100.1 x86_64-pc-windows-msvc gerekir. rust-lld derleyiciyle gelir. Proje kökünde çalıştırın.

~~~powershell
./scripts/build.ps1 -Check -Render
./scripts/inno.ps1
./scripts/package.ps1
~~~

SDK araçları eksikse önce aynı PowerShell oturumunda `./scripts/toolchain.ps1` çalıştırın. İsteğe bağlı yardımcı, özetleri sabitlenmiş derleyici arşivlerini artifacts/toolchain içine indirir ve yalnızca o oturumun ortam değişkenlerini değiştirir.

Derlemeler artifacts/ dizinine, paketler dist/v0.1.0-alpha.2/ dizinine yazılır. Inno Setup yardımcısı sabitlenmiş NuGet paketinin özetini ve imzalarını denetler. [Katkı rehberi](CONTRIBUTING.md), [güvenlik bildirimleri](SECURITY.md), [yol haritası](ROADMAP.md) ve [yayın süreci](docs/RELEASE.md) proje içindedir.

Özgün kod ve simge [MIT](LICENSE) lisanslıdır. Rust, .NET, WPF ve Inno Setup topluluklarına teşekkürler. [Üçüncü taraf bildirimleri](THIRD_PARTY_NOTICES.md).
