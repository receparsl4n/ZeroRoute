# Test report / Gerçek test raporu

**0.1.0-alpha.3** · [Masaüstü Discord, güncelleme kontrolü ve oturum profili doğrulaması](alpha3/README.md).

**16 Aralık 2026 · 0.1.0-alpha.2** — [Yeni test raporu, ham veriler ve yeniden çalıştırma komutları](alpha2/README.md). Aşağıdaki kayıtlar ilk alfaya aittir.

## 0.1.0-alpha.1

**15 December 2026 · Windows 11 x64 build 26200 · .NET 10.0.16 · Rust 1.100.1**

## Yerel doğrulama

`./scripts/build.ps1 -Check -Render` sıfır derleme uyarısı ve hatayla tamamlandı. [Kaydedilen çıktı](verification.txt) 50.211 doğrulamayı içerir. Bunlar 50.211 bağımsız entegrasyon senaryosu değildir. 50.000 tanesi sabit tohumlu rastgele ayrıştırıcı girdisidir.

| Kontrol | Gözlem |
| --- | --- |
| Rust ve kayıtlar | Üç profil, uzunluklar, bütünlük, uyuşmayan adlar, kırpılmış ve değişmiş veriler geçti. |
| Yetki ve kapsam | Yerel/özel adres retleri, işlem sahibi ve oyun adı eşleşmesi, PAC, alan adı son eki sınırları geçti. |
| Gerçek süreçler | Named pipe oturumu, 32 eşzamanlı reddedilen istek ve ani ebeveyn kaybından sonra motor çıkışı geçti. |
| Kaynak kararlılığı | 50 yarım istek ve yeniden başlatmada son tanıtıcı sayısı farkı +2. Uzun süreli sızıntı garantisi vermez. |
| Sürüm güveni | Yerel RSA-PSS örneği ve değiştirilmiş özetin reddi geçti. Üretim anahtarı kullanılmadı. |
| Arayüz | Sekiz ekran iki dil ve tema birleşiminde WPF ile oluşturuldu. İki örnek README’de. Canlı kullanıcı testi yapılmadı. |
| Kurulum | Geçici kullanıcı dizinine kurulum, çevrimdışı öz sınama ve kaldırma geçti. Dizin, kısayol ve kaldırma kayıtları kontrol edildi. Etkileşimli kurulum sihirbazı ayrıca denenmedi. |
| İnternet | [Discord ve CDN kaydı](network.txt). İki alan adı için doğrudan HostNotFound. Motorla HTTP hatası, bölünen kayıt sayısı 0. [Uyumluluk](COMPATIBILITY.md). |

## Ölçüm yöntemi ve sonuçlar

İstemci ve geçici TLS sunucusu aynı makinede çalışır. Kök güven deposuna yazılmaz. Birer ısınma turundan sonra doğrudan ve motorlu iki seri çalışır. Her seride tek baytlık 100 TLS yankısı ve iki yönde 8 MiB aktarım vardır. Gecikmeler el sıkışmasından sonradır. Yüzdelikler en yakın üst sıraya, jitter ardışık sürelerin mutlak farklarının ortalamasına göre hesaplanır. DNS alanı yerel localhost çözümleme süresidir. Önbellek temizlenmez. Test süreci istemciyi, sunucuyu ve etkin seride aktarıcıyı birlikte içerir.

| Son yerel çalıştırma | Doğrudan | Motor açık |
| --- | ---: | ---: |
| Ortalama RTT, ms | 0,0854 | 0,1534 |
| Min / maks, ms | 0,039 / 0,329 | 0,072 / 0,910 |
| P95 / P99, ms | 0,183 / 0,328 | 0,282 / 0,509 |
| Jitter, ms | 0,035 | 0,063 |
| İndirme, Mbit/s | 6655 | 3422 |
| Yükleme, Mbit/s | 2152 | 6490 |
| localhost, ms | 0,91 | 1,47 |
| Tüm test süreci CPU | %7,04 | %14,64 |
| Tüm test süreci RAM, MiB | 71,09 | 71,12 |
| Tek TLS kaydı hazırlığı, µs | uygulanmaz | 9,5 |

[İlk koşu](benchmark-before.json) · [Ara koşu](benchmark-interim.json) · [Son koşu](benchmark.json)

Motor ikinci bir soket kopyası ve zamanlayıcı geçişleri ekler. Normal aktarım tamponu 16 KiB’den 64 KiB’ye çıkarıldı. IPC için JSON kaynak üretimi kullanıldı. Son çalıştırmada indirme yaklaşık %49 düştü. Kısa yükleme ölçümünde görünen artış tekrarlanabilir bir kazanç sayılmaz. İki yönde de %1 kayıp hedefi kanıtlanamadı. Genel internet verimi, ek paket kaybı ve FPS sonucu çıkarılamaz.

İlk kurulu paket öz sınamasında motor başlangıcı 252 ms, 6,05 saniyelik boşta örnekte CPU %0,043, çalışma kümesi 37,14 MiB ve özel ayrılmış bellek 9,97 MiB ölçüldü. Paylaşılan .NET sayfaları çalışma kümesine dahildir. **30 MB çalışma kümesi hedefi aşıldı.** Daha uzun örnekler, düşük bellekli cihazlar ve ağ yükü altında inceleme gerekir.

## Son paket kontrolleri

Son SHA-256 listesi, SBOM içindeki Rust kitaplığı özeti ve ZIP arşivinden çıkarılmış uygulama doğrulandı. İkinci geçici kurulum ve kaldırma da geçti. Bir test kopyasında Rust kitaplığı geçici olarak kaldırıldığında öz sınama beklenen 9 koduyla sonlandı. Motor kalmadı. Uygulama çekirdek sürücüsü kullanmadığından sürücü hata testi uygulanamaz.

| 6 saniyelik boşta örnek | Motor başlangıcı | CPU | Çalışma kümesi | Özel bellek |
| --- | ---: | ---: | ---: | ---: |
| [Taşınabilir](portable-measurement.json) | 341 ms | %0,022 | 36,94 MiB | 9,53 MiB |
| [Kurulu](installed-measurement.json) | 248 ms | %0,043 | 37,35 MiB | 10,08 MiB |

## How to reproduce

Run the commands in [README](../README.md). Run `./scripts/test-install.ps1` only in a clean Windows account with no existing ZeroRoute install. It runs a real temporary per-user install and uninstall. `./scripts/smoke.ps1 path/to/ZeroRoute.exe` loads the WPF view and measures the child process over six polls. With permission for two public endpoints, `./tests/bin/Release/net10.0-windows/win-x64/Tests.exe --online` requests the Discord gateway discovery and CDN root directly and via a worker, without credentials. Optional Internet ping samples stay outside the relay and are separate from TLS results. The comparison is sequential and sensitive to caching and scheduling.

Offline checks passed on Windows 11 only. Average local RTT increased by about 0.068 ms. Short loopback transfer results vary widely and do not establish WAN performance. The initial installed worker exceeded the 30 MB working-set goal. See the actual JSON and [open scenarios](MANUAL-QA.md).
