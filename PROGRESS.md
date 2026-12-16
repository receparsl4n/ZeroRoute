# ZeroRoute · 0.1.0-alpha.3

## 16 Aralık 2026 · Dağıtım

Yayın derlemesindeki hata ayıklama yolu kaldırıldı. Yeniden derlemede uyarı veya hata yok, 50.282 kontrol geçti. Paketleme betiği isteğe bağlı kaynak arşivi, sürüme özel notlar ve SHA-256 listesi üretiyor. Etiket iş akışına temiz Windows ortamı için kurulum ve kaldırma testi eklendi. [Yayın yönergesi](docs/RELEASE.md) imzasız alfa ile imzalı dağıtım arasındaki farkı açıklıyor. GitHub iş akışı henüz çalıştırılmadı.

## 16 Aralık 2026 · Masaüstü Discord

Yerel başlatıcı, Discord’un resmî güncelleme bilgisine erişebiliyor. Hızlı başlatma, motor kapalıyken o oturumda Discord Only, Dengeli ve Cloudflare DNS kullanıyor. 1.0.9273 ile geliştirme testi ve 1.0.9274 ile masaüstü düğmesinden başlatma geçti. Diğer yardımcı kapalıyken Arkadaşlar ekranı açıldı ve 7 istemci bağlantısı doğrulandı. Windows DNS ayarlarına dokunulmadı. 50.282 otomatik kontrol geçti. Kurulum konumunda kaynak proje dosyası bulunmuyor. [Ölçümler, önceki başarısız denemeler ve kalan sınırlar](docs/alpha3/README.md).

## 0.1.0-alpha.2 · Önceki çalışmalar

## 16 Aralık 2026 · Discord istemci denemeleri

[Discord Web ve masaüstü raporu](docs/alpha2/CLIENTS.md) ve [ölçüm özeti](docs/alpha2/client-samples.json) eklendi. Web giriş formu ve yerel bağlantı sahibi doğrulandı. Masaüstü, ZeroRoute tek başınayken güncelleyicinin updates.discord.com DNS hatasında kaldı. Önceden çalışan yerel yardımcı geri açıldı ve Discord Arkadaşlar ekranı doğrulandı. Ek başlatma değişkenleri sonuç vermediği için geri alındı. Uygulama kitaplığının özeti eski alfa.2 paketiyle eşleşiyor. Deneme aracı ve raporlar paketleme sonrası kaynak ağacına eklendi.

## 16 Aralık 2026 · İkinci alfa

Discord alan adları için varsayılanı kapalı Cloudflare DNS seçeneği, hata sayacı ve iki dilde DNS göstergesi eklendi. Sistem DNS’i iki hedefte de başarısız oldu. Tek seferlik izinli karşılaştırmada ağ geçidi API’si HTTP 200 ve geçerli WSS adresi döndürdü. CDN kökü HTTP 403 verdi. Dosya, oturum ve ses testleri bekliyor.

İkili kontrol mesajları ve sınırlı erişimli üst süreç denetimiyle boşta motor çalışma kümesi yaklaşık 33,4 MiB oldu. 30 MB hedefi hâlâ açık. 50.250 kontrol ve işlem istisnası için yerel bağlantı testi geçti. Yirmi yerel çift ölçümde ortanca RTT farkı +0,027 ms, indirme değişimi −%1,36 oldu. [Rapor ve ham veriler](docs/alpha2/README.md). Gerçek oyunlar, ISS doğrulaması, imzalama, bağımsız güvenlik incelemesi ve GitHub yayını bekliyor.

[Paket doğrulaması](docs/alpha2/package-checks.json) tamamlandı. Taşınabilir sürümde 33,17 MiB, geçici kurulumda 33,40 MiB ölçüldü. SHA-256 özetleri, SBOM içindeki Rust DLL özeti, çevrimdışı açılış, kurulum, kaldırma ve DNS ayarlarının aynı kaldığı doğrulandı. Paketler ve kaynak arşivi dist/v0.1.0-alpha.2 dizinindedir. İlk alfa paketleri ve videoları korundu.

## 0.1.0-alpha.1 · Önceki çalışmalar

## 1 · Temel — 15 Aralık 2026

Windows 11 x64 (26200) çalışma alanı boştu. SDK 10.0.405, Rust 1.100.1 MSVC ve Inno Setup 7.1.1 yerel dizine alındı. SDK/Rust arşiv özetleri, NuGet depo imzası ve ISCC Authenticode doğrulandı. Kaynak lisansı MIT. WinDivert yönetici ve sürücü gerektirdiği için bu sürümde seçilmedi. Kullanıcının başlattığı uygulamalarda PAC ve yalnızca geri döngüde CONNECT kullanılıyor. Bu kapsam sistem genelini ve tüm Discord süreçlerini içermez.

## 2 · Çekirdek — deneysel

Rust TLS ayrıştırıcısı ve kayıt bölme kararı, C# asenkron CONNECT aktarımı, IPv4/IPv6 hedef çözümleme, PAC kapsamı, sınırlı oturum ve kapalı kullanıcı kanalı uygulandı. Sunucu ilk yanıtı bir uyumluluk sinyali olarak kullanılıyor. Aynı bağlantı yeniden oynatılmıyor. UDP, QUIC, ECH ve sürücü düzeyinde işleme yok.

## 3 · Uyumluluk — kısmi

Yedi sağlayıcı deneysel ortak başlangıç değerini kullanıyor. Oyun koruması işletim sisteminin TCP sahiplik tablosundan işlem adını okuyor. Tarayıcı ve kurulu Discord için PAC başlatıcı eklendi. Yerel TLS/CONNECT ve 32 eşzamanlı ret isteği geçti. Gerçek uygulama ve oyun kabul testleri ayrı tutuluyor.

## 4 · Masaüstü — ilk sürüm

Sekiz WPF ekranı, Türkçe/İngilizce metinler, iki tema, özgün ikon, tepsi, kullanıcıya özel başlangıç, oturum ölçümleri ve dışa aktarılabilir rapor hazır. 16 WPF görünümü gerçek kontrollerden üretildi. Yeniden çizimdeki ebeveyn hatası düzeltildi. Klavye odağı, erişilebilir adlar ve PerMonitorV2 tanımlandı. Narrator ve çoklu ekran doğrulaması bekliyor.

## 5 · Optimizasyon — hedefler kısmen karşılandı

Rust ayrıştırıcısı tahsis yapmaz. Aktarımda havuzlu tamponlar ve IPC’de kaynak üretimi kullanılıyor. 100 yerel TLS gidiş dönüşü tamamlandı. Son ölçümde ortalama fark +0,068 ms oldu. Kısa koşulardaki aktarım hızları oynak ve kayıplı. Ön paket kurulumu boşta çalışma kümesi 37,14 MiB ile 30 MB hedefini aştı. Kısa CPU ölçümü %0,043. WAN ve FPS sonuçları yok. Ayrıntılar docs/TESTS.md içinde.

## 6 · Güvenlik — bağımsız inceleme bekliyor

Kimlik denetimli kanal, oturum süresi sınırı, yerel adres engeli, sahte yayın imzası reddi, UI çökmesi, yarım bağlantı ve kurulum/kaldırma kontrolleri geçti. Bağımlılık taraması ve lisans kontrolü yapıldı. Güncelleme için depo ve yayın anahtarı verilmediğinden kontrol kapalı. Kendi kendine kurulum veya otomatik geri alma yok. İmzalı yayın ve bağımsız güvenlik incelemesi bekleniyor.

## 7 · Dağıtım — yerel alfa

0.1.0-alpha.1 olarak paketlendi. WPF, Rust DLL, .NET çalışma zamanı, kurulum ve taşınabilir paket, SBOM, özet dosyası, iki dilde belgeler, katkı şablonları ve salt okunur GitHub Actions iş akışı hazırlandı. 50.211 kontrol geçti. GitHub hesabına bağlanılmadı, depo veya sürüm yayınlanmadı. Discord ve CDN, sistem DNS’inde çözümlenemedi. Kararlı sürüm kabulü verilmedi.

## 8 · Alfa tanıtımı — 15 Aralık 2026

Tanıtım öncesi beş ayrı yerel TLS ölçümü, paketli motor sınaması ve Discord bağlantı kontrolü tamamlandı. DNS aşamasında kalan Discord bağlantıları ve henüz test edilmeyen oyunlar için başarı iddiası kullanılmadı. WPF etkinleştirme akışı iki dilde, 3 kat çözünürlükte kaydedildi. Kırk saniyelik Türkçe ve İngilizce 4K, 1080p ve dikey sürümler, altı saniyelik logo animasyonu, kapak ve uygulama GIF’leri üretildi. Yedi MP4, dört GIF ve bir PNG tamamen çözüldü. Kaynaklar ve doğrulama raporları [marketing](marketing/README.md) altında. GitHub yayını yapılmadı.
