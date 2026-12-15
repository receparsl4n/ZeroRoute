# ZeroRoute v0.1.0-alpha.2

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
