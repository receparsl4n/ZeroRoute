# Discord Desktop · 0.1.0-alpha.3

16 Aralık 2026 · Windows 11 x64 · Discord Stable 1.0.9273 ve 1.0.9274

## Uygulama nasıl açılır?

1. Discord’u sistem tepsisinden tamamen kapatın. Başka bir Discord yardımcısı çalışıyorsa önce kapatın.
2. ZeroRoute’u açın. Motor kapalıyken ana sayfadaki **Discord’u aç** düğmesine basın. Bu oturum için Discord Only, Dengeli profili ve Cloudflare DNS seçilir. Cloudflare, motorun Discord sorgularını ve genel IP adresinizi görür.
3. Discord’u kullanırken ZeroRoute açık kalsın. **Ayarlar → Gizle** uygulamayı tepsiye küçültür. Motoru durdurmadan önce Discord’u kapatın.

Motor zaten açıksa mevcut ayarlar kullanılır. Bu ağda sistem DNS’i güncelleyiciyi çözemedi. Gerekirse motoru durdurun ve doğrudan **Discord’u aç** düğmesini kullanın. Sistem DNS’i normal başlatmanın varsayılanıdır. ZeroRoute Windows DNS, hosts, güvenlik duvarı veya kök sertifika ayarlarını değiştirmez.

## Kısayoldaki uygulama · 1.0.9274

İlk iki masaüstü denemesinde güncelleme bilgisi geldi ancak istemci “Starting…” aşamasında bekledi. Ayrı bir tanı derlemesinde, önceki kullanıcı profilinde ana Discord bağlantısının sıfırlandığı görüldü. Hızlı başlatma için Dengeli profili seçildi. Kullanıcının kayıtlı tercihleri korunuyor. Discord Only modu, başarısız el sıkışmalarından sonraki yeni bağlantılarda en fazla üç profili dener.

Son denemede masaüstü kısayolunun hedefi olan uygulama açıldı. Ana sayfadaki **Discord’u aç** düğmesine basıldı. Güncelleme bilgisi alındı ve mevcut oturumda Arkadaşlar, Direkt Mesajlar ve Sunucular göründü. [Windows işlem ve bağlantı doğrulamasında](installed.json) Discord’un üst süreci ZeroRoute idi. Yedi bağlantı oturumun yerel portuna gidiyordu. Bu portun sahibi kurulu motor işlemiydi. Diğer yardımcı ve test süreçleri kapalıydı. Geçici ayar ve kurtarma kaydı temizlendi.

## İlk saha denemesi · 1.0.9273

Önceki yardımcı ve Discord kapatıldı. Yardımcının yeniden çalışmadığı, resmî istemcinin yeni motor oturumuna ait PAC adresiyle açıldığı ve eski sabit proxy seçeneğinin bulunmadığı kontrol edildi. Windows TCP sahiplik tablosunda Discord işlemi ile motorun yerel portu eşleşti. Önceden açık hesapta Arkadaşlar görünümü geldi. Kimlik bilgisi girilmedi, mesaj gönderilmedi ve hesap içeriği rapora alınmadı.

| İlk 300 saniye | Gözlem |
| --- | --- |
| Başlangıç bilgisi | 3 geçerli yanıt, son HTTP kodu 200 |
| Geçici ayar | İlk yanıttan sonra kaldırıldı. Hem Discord ayarı hem de kurtarma kaydı kontrol edildi. |
| Eşzamanlı Discord bağlantısı | En çok 7 |
| Bölünen TLS kaydı | 8 |
| Aktarım, DNS ve güncelleme isteği hataları | 0, 0, 0 |
| Sonuç | Güncelleme kontrolü geçildi ve masaüstü açıldı. |

[Beş dakikalık sayaç özeti](desktop.json) · [Çevrimdışı kontroller](checks.txt) · [Paketlenmiş uygulamanın boşta ölçümü](idle.json)

Geliştirme denemesi test çalıştırıcısındaki gerçek aktarıcıyı ve başlatıcıyı kullandı. Son derlemedeki 50.282 çevrimdışı kontrolün 50.000’i sabit tohumlu ayrıştırıcı girdileridir. Başlangıç denetimleri hedef ve istek sınırlamasını, başka ayara dokunmamayı, sahiplik denetimini, hatalı JSON’u, oturum profili seçimini ve ayar kurtarmayı kapsar.

## Sınırlar

Yalnızca güncelleme bilgisinin alınması ve uygulamanın mevcut hesapla açılışı doğrulandı. Yeni bir Discord paketi indirme, kurma veya sürüm yükseltme, yeni oturum açma, mesaj, görüntü ve ses ayrıca sınanmalıdır. İstemci sürümü değiştiğinde yeniden test gerekir. Ürün imzasız alfadır.

## English

Start with the engine off and choose **Open Discord**. Close any existing Discord instance and competing launcher first. Keep ZeroRoute running for the session. The shortcut uses Discord Only mode and Cloudflare DNS for the current session. The provider receives Discord DNS names and the public IP. The startup check returned three valid responses and the Friends view loaded without the previous helper. Installing a new Discord package was not tested.
