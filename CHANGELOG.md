# ZeroRoute v0.1.0-alpha.3

16 December 2026 · Windows 10/11 x64 · Unsigned pre-release

Choose **Setup.exe** for a per-user installation or extract the entire **Portable.zip** to a writable folder and run **ZeroRoute.exe**. Both include the .NET runtime. Check the file against SHA256SUMS.txt before opening it.

- Added a session-only Discord launcher and a local transport for the official update manifest check. Existing Discord endpoint overrides are preserved.
- Tested desktop startup on Discord 1.0.9273 and 1.0.9274 with an existing session. A full package upgrade remains untested.
- The quick-launch button selects Balanced for its session and preserves the saved profile.

Quit Discord completely. With the ZeroRoute engine off, click **Open Discord** and leave ZeroRoute running. For this session, Cloudflare receives Discord DNS queries from the engine and your public IP. Windows DNS settings stay unchanged. Voice, streaming and live game compatibility remain unverified. ZeroRoute self-updates are disabled.

### Türkçe

Bu imzasız ön sürüm Windows 10/11 x64 içindir. Kullanıcı hesabınıza kurmak için **Setup.exe** dosyasını kullanın. Taşınabilir kullanım için **Portable.zip** arşivinin tamamını yazılabilir bir klasöre çıkarıp **ZeroRoute.exe** dosyasını açın. İki paket de .NET çalışma zamanını içerir. Açmadan önce dosyanın SHA-256 özetini SHA256SUMS.txt ile karşılaştırın.

Discord’u tamamen kapatın. Motor kapalıyken **Discord’u aç** düğmesine basın ve ZeroRoute’u açık bırakın. Hızlı başlatma o oturum için Dengeli profilini ve Cloudflare DNS’i kullanır. Cloudflare, motorun Discord sorgularını ve genel IP adresinizi görür. Kayıtlı profiliniz ve Windows DNS ayarları korunur.

Discord 1.0.9273 ve 1.0.9274 güncelleme kontrolünü geçti ve mevcut hesapla açıldı. Yeni Discord sürümü kurma, ses, yayın ve gerçek oyun uyumluluğu henüz sınanmadı. ZeroRoute’un kendi güncelleme özelliği kapalıdır.

## ZeroRoute v0.1.0-alpha.2

Experimental Windows x64 build · 16 December 2026

- Added opt-in HTTPS DNS for the built-in Discord scope. System DNS stays the default. Cloudflare receives the queried names and public IP only when this feature is used by the relay.
- Added DNS failure counts, a DNS path label and a Home check that skips ICMP and system pre-resolution during that mode.
- Reduced idle worker memory through binary control messages and a limited-access parent check. Added an offline process exception test and repeated TLS benchmark.
- Verified public gateway metadata once. The CDN root returned HTTP 403. Voice, login, real games and ISP compatibility remain open. Local packages remain unsigned.

**Türkçe** — Discord için isteğe bağlı HTTPS üzerinden DNS, oturumdaki DNS hata sayacı ve daha düşük boşta bellek tüketimi eklendi. Sistem ayarları değişmez. Genel ağ geçidi API’si bir kez doğrulandı. CDN kökü HTTP 403 döndürdü. Giriş, ses ve oyun testleri bekliyor. Paketler imzasızdır.

## ZeroRoute v0.1.0-alpha.1

Experimental Windows x64 build · 15 December 2026

- Added a loopback PAC/CONNECT relay with Rust TLS record inspection, six modes, scoped domains and game exclusions.
- Added Turkish and English WPF desktop, tray controls, opt-in startup, Discord HTTPS/ICMP check and offline A/B benchmark.
- Added a per-user installer, self-contained portable archive and offline verification.

**Field limitation** — The test machine could not resolve discord.com. Discord functionality, ISP behavior, anti-cheat and game performance remain unverified. No system-wide filter or DNS changes. The packages have no publisher signature. Release checks are inactive until a maintainer configures a repository and public key.

**Türkçe** — İlk alfa sürümü yalnızca uyumlu uygulamalarda çalışır. Bu ortamda discord.com çözümlenemedi. Discord, ISS ve oyun uyumluluğu doğrulanmadı. Paketler yayıncı imzası taşımıyor. Güncelleme kanalı yapılandırılmadı.
