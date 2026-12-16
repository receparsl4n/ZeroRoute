# ZeroRoute 0.1.0-alpha.2 · 16 Aralık 2026

Windows 11 x64 26200 · .NET SDK 10.0.405 · Rust 1.100.1 · Yerel saat UTC+3. JSON dosyalarında UTC kullanıldı.

## Discord

**İstemci testleri** · [Discord Web giriş ekranı açıldı, masaüstü güncelleyicisi DNS aşamasında kaldı](CLIENTS.md). Aşağıdaki ilk API ölçümünden sonra iki gerçek istemci ayrıca denendi.

| Yol | Genel ağ geçidi API’si | CDN kök adresi |
| --- | --- | --- |
| [Sistem DNS’i](network-initial.txt) | Doğrudan HostNotFound, motorla bağlantı kurulamadı | Doğrudan HostNotFound, motorla bağlantı kurulamadı |
| [Motor ve Cloudflare](discord-doh.txt) | HTTP 200, JSON içindeki WSS sunucusu gateway.discord.gg | HTTP 403, dosya istenmedi |

Aynı bilgisayarda yapılan ilk kontrol önceki sürümün sistem DNS’i yolunu kullandı. Sonraki **tek** dış karşılaştırmada, geliştirme derlemesinde Discord Only moduyla iki herkese açık HTTPS adresi denendi. Yalnızca discord.com ve cdn.discordapp.com için A ve AAAA sorguları gönderildi. Profil kaydedilmedi, hesap ve çerez kullanılmadı. Motor iki bağlantıda da birer TLS kaydı böldü. DNS hata sayısı sıfırdı. CDN kökündeki ret yalnızca HTTPS sunucusundan yanıt alındığını gösterir. WSS oturumu açılmadı. DNS değişikliğinin ve kayıt bölmenin etkileri birbirinden ayrıştırılmadı. Deneyden sonra arayüz ve süreç yönetimi değişiklikleri çevrimdışı sınandı. [Ayrıntılı uyumluluk tablosu](../COMPATIBILITY.md).

## Otomatik doğrulama

[Derleme ve test çıktısı](build.txt) içindeki yerel dizin adları çıkarıldı. Derleme hatasız ve uyarısız tamamlandı. 50.250 kontrolün 50.000’i sabit tohumlu ayrıştırıcı girdileridir. Denetimler arasında bozuk IPC çerçeveleri, beklenmeyen DNS yanıtları, özel IP’ler, alan adı sınırları, süre aşımı için iptal, TTL, yönlendirme kapsamı, 32 paralel ret, 50 yarım bağlantı ve ebeveyn süreci kapanınca motorun durması bulunur.

Gaming Shield testi, Windows’un gerçek TCP sahiplik tablosu ve iki yerel soket kullanır. Aynı örnek ClientHello mesajı, işlem istisnası yokken bölündü. Test süreci istisna listesine alındığında baytları değişmeden iletildi. Oyun, anti-cheat veya FPS sonucu çıkarılamaz. Sekiz WPF ekranı iki dil ve tema birleşiminde üretildi. [Türkçe](../images/modes.png) · [English](../images/modes-en.png).

## Yerel performans

[20 çift ölçüm](local-series.json) için her turda iki yol da ısıtıldı. Ölçüm sırası dönüşümlü değişti. Her yolda 100 tek baytlık TLS yankısı ile her yönde 8 MiB aktarım yapıldı. Her iki yolda da 2.000 yankı yanıtı alındı. Bu yöntem ağ paket kaybını ölçmez.

| Ölçüt | Doğrudan ortanca | Motor açık ortanca | Çift farklarının ortancası |
| --- | ---: | ---: | ---: |
| Ortalama RTT, ms | 0,03136 | 0,05856 | +0,02719 |
| P95 RTT, ms | 0,05215 | 0,08610 | +0,03510 |
| Jitter, ms | 0,00635 | 0,01057 | +0,00431 |
| İndirme, Mbit/sn | 11.345 | 11.307 | −%1,36 |
| Yükleme, Mbit/sn | 10.700 | 11.560 | +%4,02 |

Aktarım değişimi her çift için ayrı hesaplandı. Formül (motor / doğrudan − 1) × 100. İndirme değişimi −%15,80 ile +%5,95, yükleme ise −%1,58 ile +%241,11 arasında değişti. Kısa süreli ve aynı cihazdaki bu testler oynaktır. İndirme kaybı ortancası %1 hedefini aştı. Yüklemedeki artış kalıcı kazanç göstermez. Gerçek internet hızı, ağ gecikmesi ve oyun performansı henüz ölçülmedi.

| Yaklaşık 6 saniye, boşta motor | Çalışma kümesi | Özel bellek | CPU |
| --- | ---: | ---: | ---: |
| [alpha.1 taşınabilir](alpha1-portable.json) | 36,97 MiB | 9,54 MiB | %0,065 |
| [alpha.2 geliştirme, sistem DNS’i](parent-idle.json) | 33,42 MiB | 9,05 MiB | %0,065 |
| [alpha.2 geliştirme, Cloudflare seçili](parent-doh-idle.json) | 33,42 MiB | 9,04 MiB | %0,000 |

Bu ölçümler ana pencereyi içermez. Sorgu öncesinde HTTPS istemcisi oluşturulmaz. %0,000 örneği işlemci sayacının ölçüm çözünürlüğüyle sınırlıdır. **Çalışma kümesi 30 MB hedefinin üzerinde.** Kısa örnekler uzun süreli kaynak kullanımını veya yük altındaki belleği göstermez.

## Dağıtım kontrolü

[Son paket ölçümü](package-checks.json) sırasında taşınabilir arşiv açıldı ve uygulama iki DNS tercihinde çevrimdışı başlatıldı. Çalışma kümeleri sırasıyla 33,17 ve 33,16 MiB idi. Varsayılan ayarla 6,05 saniyelik taşınabilir örnekte CPU %0,065, motor başlangıcı 111 ms oldu. Geçici kullanıcı dizinine kurulum, öz sınama ve kaldırma geçti. Kurulu motorun çalışma kümesi 33,40 MiB idi. Windows bağdaştırıcı DNS değerleri bellekte karşılaştırıldı. Başlangıçtan iki taşınabilir testin ve kaldırmanın sonuna kadar kontrol noktalarında fark bulunmadı. Adresler kaydedilmedi. Dağıtım dosyaları imzasızdır.

## Reproduction

Start with the [build instructions](../../README.md). The first four commands below are offline after dependencies are installed. The idle tests use temporary settings and do not contact either provider.

~~~powershell
$tests = './tests/bin/Release/net10.0-windows/win-x64/Tests.exe'
& $tests --series artifacts/local-series.json
./scripts/smoke.ps1 src/desktop/bin/Release/net10.0-windows/win-x64/ZeroRoute.exe
./scripts/smoke.ps1 src/desktop/bin/Release/net10.0-windows/win-x64/ZeroRoute.exe -DohIdle
~~~

The separate, opt-in commands `& $tests --online` and `& $tests --discord-doh` contact public Discord endpoints. The latter shares both domain names and your public IP with Cloudflare and uses the relay. A successful exit means gateway metadata matched and the CDN returned an HTTP response. Inspect its status before interpreting the result. No file download, account, WebSocket, voice or game is tested. Neither command runs in CI.
