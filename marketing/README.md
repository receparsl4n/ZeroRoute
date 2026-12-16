# ZeroRoute • Windows Alpha

[English instructions](#english) · [Ölçüm ve dosya doğrulaması](evidence/Verification.json) · [Uygulama testleri](../docs/TESTS.md)

## Türkçe

40 saniyelik tanıtım filminin iki dili ve iki ayrı kadrajı var. Yatay ana kopya 3840×2160, yatay yayın kopyası 1920×1080 ve dikey kurgu 1080×1920. Tüm MP4’ler sabit 60 FPS H.264 High, 8 bit 4:2:0 BT.709 ve stereo 48 kHz AAC kullanır. 40 saniyelik her film 2.400 karedir. Ayrı logo filmi 6 saniye ve 360 karedir.

**Gösterilen ürün** 0.1.0-alpha.1. Arayüzün kayıtlı durumları WPF denetimlerinden alınmıştır. Oturum açma, oyun oturumu, sunucuya bağlanma, ping veya FPS başarısı gösterilmez. Discord Only, seçili uygulama modudur. Gaming Shield, yerel işlem istisnalarını gösterir. Mavi ve yeşil düğmeler yerel motor durumunu bildirir. Sahnede Smart Connect için uygulamadaki gerçek ad olan Smart Mode kullanılır. GitHub yayını bulunmadığından kapanışta Windows x64, Alpha ve MIT bilgileri yer alır.

### Yeniden üretim

PowerShell 7, Windows x64, .NET 10 SDK, yerel TypeScript çalıştırabilen Node.js (26.13.0 ile denendi), OpenGL 3.3 uyumluluk profilli ekran sürücüsü, FFmpeg ve FFprobe gerekir. Kayıtları yenilemek için ayrıca ana projenin Rust araçları gerekir. Grafik birimi kapalı sunucu oturumlarında WGL bağlamı oluşturulamayabilir. Yerel işlem için 5 GB veya daha fazla boş alan ayırın.

Proje kökünde çalıştırın. Gerekli SDK’lar ve FFmpeg zaten kuruluysa ilk iki yardımcıyı atlayabilirsiniz.

~~~powershell
./scripts/toolchain.ps1
./marketing/get-ffmpeg.ps1
./marketing/render.ps1
~~~

| Komut seçeneği | Etkisi |
| --- | --- |
| Seçeneksiz | Sürümle saklanan gerçek ekranları kullanır, ana kopyaları, müziği ve çıktı dosyalarını oluşturup doğrular. |
| `-Refresh` | Önce uygulamayı derler, yerel testleri çalıştırır ve WPF kayıtlarını yeniler. Kaynak PNG’ler, zamanlar ve README önizlemeleri değişir. |
| `-Cpu` | NVENC yerine libx264 ile kodlar. Görsel kompozisyon hâlâ OpenGL kullanır. Bu teslimatta NVENC kullanıldı. |
| `-KeepMasters` | Önceki ara görüntüleri ve kapak dosyasını koruyup müziği ve dağıtım dosyalarını yeniden oluşturur. |
| `-CheckOnly` | FFprobe ile biçimleri ve süreleri denetler. FFmpeg ile her dosyayı tamamen çözer, özetleri günceller. |

Kayıtları yenilemeden kullanılabilen görseller `assets/app` içindedir. Motorun gerçek düğmeye yanıtını kaydeden araç başlangıç, onay ve durdurma durumlarını zaman damgalı bir dizi olarak saklar. Fare işaretçisi ve kamera hareketleri kurguya aittir. Canlı masaüstü, kullanıcı hesapları veya Discord mesajları kaydedilmez.

### Dosyalar

Çıktılar `marketing/out/` içinde oluşturulur. Ara dosyalar `marketing/work/` içindedir. Büyük videoları ve ara dosyaları Git dışında tutun. Kısa GIF’ler iki dilin README sayfasına ayrı ayrı bağlanmıştır.

| Çıktı | Kullanım |
| --- | --- |
| `ZeroRoute-Trailer-{TR,EN}-4K.mp4` | Gerçek 4K yatay ana kopyalar |
| `ZeroRoute-Trailer-{TR,EN}-1080p.mp4` | 1080p yatay kopyalar |
| `ZeroRoute-Reels-{TR,EN}.mp4` | 9:16 için bağımsız animasyon ve yakın planlar |
| `ZeroRoute-Logo-Animation.mp4` | 6 saniyelik sesli marka animasyonu |
| `ZeroRoute-Thumbnail.png` | 3840×2160, dil bağımsız kapak için İngilizce arayüz ve slogan |
| `ZeroRoute-Preview.gif`, `ZeroRoute-Preview-EN.gif` | 1120×630, 20 FPS, 8 saniyelik döngü |
| `docs/images/preview-{tr,en}.gif` | 800×450, 10 FPS, 8 saniye ve yaklaşık 1 MB |
| `Verification.json`, `SHA256SUMS.txt` | Medya özellikleri, tam çözme sonucu ve dosya bütünlüğü |

### Kurgu ve kaynaklar

| Süre | İçerik |
| --- | --- |
| 00:00–00:05 | Açılış sorusu ve hareketli çizgiler |
| 00:05–00:10 | İki parçalı ZeroRoute simgesi ve alfa tanıtımı |
| 00:10–00:18 | Gerçek motor etkinleştirme, yerel durum ve Discord Only seçimi |
| 00:18–00:25 | Mesaj ve oyun simgeleriyle kavramsal anlatım, gerçek Gaming Shield ayarları |
| 00:25–00:32 | Altı özellik için dikey kayan tipografi ve simgeler |
| 00:32–00:40 | Ücretsiz ve açık kaynak vurgusu, logo, slogan ve sürüm kapsamı |

Remotion ve React ile tarayıcı tabanlı bir kurgu değerlendirildi. Yerel WPF görüntülerini ve OpenGL yüzeyini aynı .NET araç zincirinde kullanabilmek için C# ve GLSL seçildi. TypeScript müziği örnek dosyası kullanmadan üretir. FFmpeg kodlama, ses birleştirme, yeniden boyutlandırma ve GIF için kullanılır. Tarayıcı kurulumu, npm bağımlılığı veya çevrimiçi müzik hizmeti gerekmez.

- `Capture.cs` yalnızca test projesine bağlanır. Gerçek WPF düğmesini tetikler, motorun IPC onayını bekler ve süreci kapatır.
- `src/Gpu.cs`, `src/*.glsl` gizli pencere, ekran dışı kompozisyon, perspektif, yüzeyler ve BT.709 NV12 dönüşümünü içerir.
- `src/Art.cs`, `src/Scenes.cs`, `src/Showcase.cs` yazı şekillendirme, kamera, marka ve iki kadrajın zaman çizelgesini tanımlar.
- `score.ts` özgün 120 BPM müzik ve ses tasarımıdır. Sabit rastgelelik tohumu kullanır. Ana miksin AAC kopyasında yaklaşık −15,3 LUFS ve −1,5 dBTP ölçüldü.
- Özgün eserler ana projenin MIT lisansı altındadır. [Inter Display 4.1](https://github.com/rsms/inter/releases/tag/v4.1) üç değiştirilmemiş ağırlıkla [SIL OFL 1.1](assets/fonts/LICENSE.txt) kapsamında eklenmiştir. [FFmpeg](https://ffmpeg.org/download.html) harici bir araçtır. Yardımcı, [Gyan 9.1 Windows Essentials](https://github.com/GyanD/codexffmpeg/releases/tag/9.1) paketini SHA-256 ile doğrular. Kodlayıcı veya yazı tipi masaüstü uygulamasına bağlanmaz.

### Üretim öncesi ölçüm

15 Aralık 2026 tarihinde aynı Windows 11 x64 bilgisayarda beş kez test yapıldı. Her koşuda 50.211 doğrulama geçti. Her seri 100 TLS yankısı ve iki yönde 8 MiB aktarım içerdi. Beş koşunun ortalama RTT farklarının ortancası +0,080 ms oldu. Aralık +0,072 ile +0,203 ms arasındaydı. Boşta çalışan paketli motorun çalışma kümesi 36,98 MiB idi. 30 MB hedefi aşıldı. Bu ölçümler internet veya oyun performansını kanıtlamaz. Her iki Discord alan adı sistem DNS’i ile çözümlenemedi.

[Koşu 1](evidence/run-1.json) · [2](evidence/run-2.json) · [3](evidence/run-3.json) · [4](evidence/run-4.json) · [5](evidence/run-5.json) · [Motor](evidence/worker.json) · [Discord](evidence/online.txt)

## English

The two 40-second language editions use actual Windows application states and an original instrumental soundtrack. The landscape composition is rendered at native UHD and also delivered in Full HD. The vertical edition has separate camera paths, text wrapping and framing. Every MP4 uses H.264 High at 60 FPS and 48 kHz stereo AAC. There is a separate six-second logo sting, a 4K PNG and eight-second localized GIFs.

Run the three commands above from the repository root in PowerShell 7. Use Windows x64, .NET SDK 10, Node.js supporting native TypeScript, a desktop OpenGL 3.3 compatibility driver and FFmpeg with FFprobe. The optional compiler and FFmpeg download steps can be skipped if installed. No npm packages are needed. The normal build uses committed WPF captures in `assets/app`. Use `-Refresh` to rebuild the app, run tests and recapture the local worker through the test harness. Use `-Cpu` for libx264 if NVENC is unavailable. OpenGL is still required. The scripts write media to `out`, intermediates to `work` and the optimized README loops to `../docs/images`. Re-rendering replaces these generated outputs. Hardware and encoder changes can alter checksums.

Run `./marketing/render.ps1 -CheckOnly` for a full decode and stream validation. The archived verification report covers this delivery. The local-only measurements linked above preceded capture. No game, login or voice session was verified. The product is identified as an alpha throughout the launch materials. No publishing or account access is part of this workflow.
