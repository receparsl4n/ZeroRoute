# Privacy / Gizlilik

ZeroRoute has no accounts, telemetry or advertising. No automatic ISP lookup. ZeroRoute writes no traffic payloads, DNS answers, destination logs or account details to disk. During a session, connection buffers and limited destination failure counters are kept in memory. The process-name filter queries the Windows TCP table, uses only a matching loopback pair and discards the process name.

Settings, chosen domains, exclusions and language are local in `%LOCALAPPDATA%\ZeroRoute\settings.json`. The browser manages its separate profile under `%LOCALAPPDATA%\ZeroRoute\Browser` and may retain its own data even in private mode. Browser history and session management are controlled by the browser. Settings and that browser profile survive uninstall. Close associated browser windows before removing those files. Optional sign-in launch uses the current user's Run entry named ZeroRoute.

System DNS is the default. With the optional Discord DNS switch on, only the engine's built-in Discord names and their subdomains go to Cloudflare over HTTPS. Cloudflare can see the queried names and your public IP. Answers stay in the worker's memory for reuse for at most 60 seconds. Stopping the engine clears them. Windows resolves the provider hostname and other domains. The browser, direct PAC fallback and apps outside this session can use separate DNS paths.

The Home test requests public gateway discovery on demand and skips ICMP while the engine uses Cloudflare. The separate Internet ping comparison uses system DNS and sends up to twenty ICMP requests to discord.com. Test reports contain aggregate benchmark timings, resource use, sample counts and UTC time. Update checks are disabled by default and require a configured build. When enabled they contact GitHub, which receives ordinary request metadata including the public IP. No credentials are required.

When the engine is off, **Open Discord** enables Cloudflare DNS for the engine’s Discord requests for that session. Cloudflare sees those names and your public IP. The launcher temporarily writes a local update address to Discord settings and records it for recovery. Discord receives manifest queries via HTTPS. The launcher removes the temporary setting after success or timeout.

## Türkçe

Telemetri, reklam, zorunlu hesap veya otomatik ISS sorgusu yoktur. Paketler ve gezinme geçmişi günlüğe yazılmaz. Oturum sırasında geçici tamponlar ile sınırlı sayıda hedef için hata sayacı bellekte tutulur. İşlem istisnaları yalnızca eşleşen yerel TCP bağlantısının adını kullanır.

Ayarlar, seçilen alan adları ve istisnalar yukarıdaki kullanıcı dizinindedir. Tarayıcı kendi profilini yönetir. Kaldırma işlemi ayarları ve tarayıcı profilini korur. Bu verileri silmeden önce ilgili pencereleri kapatın. İsteğe bağlı başlangıç seçeneği yalnızca geçerli kullanıcının Run kaydını değiştirir.

Varsayılan olarak sistem DNS’i kullanılır. Bağlantı sayfasından açılan HTTPS üzerinden DNS seçeneği, motorun yerleşik Discord listesindeki alan adlarını ve alt alanlarını Cloudflare’a gönderir. Sağlayıcı bu adları ve genel IP adresinizi görür. Yanıtlar yalnızca motor belleğinde en çok 60 saniyelik kullanım için tutulur. Motor kapanınca önbellek silinir. Windows DNS ayarları değişmez. Sağlayıcı adı ve diğer alan adları sistem üzerinden çözülür. Tarayıcı ve PAC’nin doğrudan bağlantı seçeneği farklı DNS yolları kullanabilir.

Ana ekrandaki Discord testi düğmeyle başlatılır. Motor Cloudflare kullanıyorsa bu test ICMP göndermez. Ayrı internet ping karşılaştırması sistem DNS’iyle discord.com adresine en çok 20 ICMP isteği gönderir. JSON raporunda tarih, süre, ölçüm sayısı ve kaynak tüketimi bulunur. Güncelleme denetimi varsayılan olarak kapalıdır. Yapılandırılıp açılırsa GitHub olağan bağlantı bilgilerini görür.

Motor kapalıyken **Discord’u aç** seçeneği o oturumda motorun Discord sorguları için Cloudflare DNS kullanır. Cloudflare bu adları ve genel IP adresinizi görür. Başlatıcı, Discord ayarlarına geçici bir yerel güncelleme adresi ekler ve kurtarma amacıyla bu adresi kaydeder. Discord güncelleme bilgisi isteklerini HTTPS ile alır. Başlatıcı, yanıt geldiğinde veya süre dolduğunda geçici ayarı kaldırır.
