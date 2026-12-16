# Compatibility matrix / Uyumluluk

2026-12-16 · Windows 11 x64 · [system DNS](alpha2/network-initial.txt) · [optional Cloudflare DNS](alpha2/discord-doh.txt) · [earlier test](network.txt)

The system resolver returned HostNotFound for discord.com and cdn.discordapp.com. With system DNS, neither target reached ClientHello processing. A single opt-in Cloudflare comparison succeeded for public gateway discovery, including a matching WSS URL. The CDN root returned HTTP 403. One TLS record was split per host. The run cannot isolate the effect of splitting from the DNS change. No DNS settings, browser profiles, accounts or running games were changed for these checks.

| Discord özelliği | Durum | Kabul deneyi |
| --- | --- | --- |
| Genel ağ geçidi API | Sistem DNS’i başarısız. Cloudflare ile HTTP 200 ve beklenen WSS adresi | Doğrudan ve motorla HTTP durumunu ve sayaç farkını kaydet |
| Masaüstü | [1.0.9273 ve 1.0.9274 açıldı](alpha3/README.md) | Mevcut oturumda Arkadaşlar ekranı doğrulandı. Paket yükseltmesi henüz sınanmadı. |
| Web | [Edge InPrivate giriş ekranı açıldı](alpha2/CLIENTS.md) | Bağlantı sahibi ve form doğrulandı. Gerçek giriş ayrı test gerektirir |
| Kullanıcı girişi | Test edilmedi | Kullanıcı kendi test hesabıyla oturum açar |
| Mesajlaşma | Test edilmedi | İzinli özel kanalda gönderme, teslim ve geri alma |
| Sunucu bağlantıları | Test edilmedi | Test sunucusu, yeniden bağlanma ve olay akışı |
| Sesli kanallar | Test edilmedi | Onaylı iki uçta konuşma, jitter ve kesinti |
| Görüntülü görüşme | Test edilmedi | Aynı çözünürlükte iki yönlü çağrı |
| Ekran paylaşımı | Test edilmedi | Özel veri içermeyen test penceresi |
| Canlı yayın | Test edilmedi | İzinli izleyiciyle başlangıç, kararlılık, bitiş |
| Dosya yükleme | Test edilmedi | Küçük sentetik dosyanın özetini karşılaştır |
| Görsel ve video | Test edilmedi | Sentetik medya önizleme ve oynatma |
| CDN | Cloudflare ile HTTPS yanıtı var. Kök adres HTTP 403 | Yetkili örnek medya ile ayrıca sınanmalı |
| Otomatik güncelleme | Test edilmedi | Resmî istemci güncellemesinde dış süreç kapsamını doğrula |

## ISS

Türk Telekom, Turkcell Superonline, Vodafone, TurkNet, Millenicom, Netspeed ve Kablonet için bütün ön ayarlar deneysel ve şu an özdeştir. Sağlayıcı tespiti yoktur. Bu ortamın hangi servis sağlayıcısında olduğu belirlenmedi.

## Gaming Shield

Yerel TCP testi, gerçek bir Windows işleminin istisna listesine alınmasıyla aynı TLS mesajının bölünmeden aktarıldığını doğruladı. Aşağıdaki oyunlar veya anti-cheat istemcileri çalıştırılmadı.

| Oyun | İşlem adı örneği | Saha testi |
| --- | --- | --- |
| Valorant | VALORANT-Win64-Shipping | Yapılmadı |
| Counter-Strike 2 | cs2 | Yapılmadı |
| League of Legends | League of Legends | Yapılmadı |
| Fortnite | FortniteClient-Win64-Shipping | Yapılmadı |
| Minecraft | javaw, Minecraft.Windows | Yapılmadı |
| PUBG | TslGame | Yapılmadı |
| Apex Legends | r5apex | Yapılmadı |
| Rainbow Six Siege | RainbowSix, RainbowSix_Vulkan | Yapılmadı |
| GTA Online | GTA5, GTA5_Enhanced | Yapılmadı |

Executable names are hints and can change. javaw also matches other Java applications. Processes that never opt in remain outside the relay. An exclusion skips TLS framing for matching local connections. It cannot transparently reroute a client that has already chosen a proxy. Anti-cheat compatibility and game performance are unverified.
