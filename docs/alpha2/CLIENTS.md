# Discord Web ve Desktop · 16 Aralık 2026

Windows 11 x64 üzerinde ZeroRoute 0.1.0-alpha.2, Discord Only modu ve motorun isteğe bağlı Cloudflare DNS çözümlemesiyle sınandı. Edge 159.0.4402.55 ve Discord Desktop 1.0.9273 kullanıldı. Test çalıştırıcısı dağıtımdaki ZeroRoute.dll ile aynı SHA-256 değerine sahip uygulama kitaplığını kullandı. Son deneyde yalnızca başlatılan sürece ek proxy değişkenleri verilen geçici bir derleme denendi ve bu değişiklik geri alındı. Windows DNS ve sistem proxy ayarlarına yazılmadı.

## Sonuç

**Discord Web giriş ekranı açıldı.** Edge InPrivate penceresi discord.com/login adresine geldi. Türkçe giriş formu ve QR kod alanı yüklendi. Windows TCP tablosunda Edge’e ait en çok iki bağlantının motorun yerel portuna ulaştığı görüldü. Bir aktarım hatası sayıldı. Hatanın nedeni belirlenmedi. Test sekmesi kapatıldı.

**Discord Desktop yalnızca ZeroRoute ile ana ekrana ulaşmadı.** İlk başlatmada önceden çalışan başka bir yerel yardımcı yeniden devreye girerek kendi proxy’siyle Discord’u açtı. Bu oturum ZeroRoute başarısı sayılmadı. Kullanıcı izniyle diğer yardımcı geçici olarak durduruldu. Önce bu yardımcının kapalı güncelleme adresi bağlantıyı engelledi. Yardımcının kaydıyla eşleşen tek geçici güncelleme yönlendirmesi kaldırılarak istemcinin kendi güncelleme yolu tekrar denendi. Discord Updater bu kez updates.discord.com için DNS hatası verdi. Motorun DNS sayacı yalnızca kendisine ulaşan istekleri kapsıyor. Bu yüzden sayaç sıfırken güncelleyici DNS hatası gösterebiliyor.

Önceki yardımcı aynı çalıştırılabilir dosya ve betikle yeniden açıldı. Yardımcının güncelleme adresi ve aktif dinleyicisi eşleşti. Discord masaüstünde Arkadaşlar görünümü ve önceki yardımcıya ait bağlantılar doğrulandı. Yeni hesap girişi, mesaj gönderimi, medya, arama ve ses test edilmedi.

| Deneme | Motorla en çok eşzamanlı istemci bağlantısı | Bölünen TLS kaydı | Motor hatası | Gözlenen ekran |
| --- | ---: | ---: | ---: | --- |
| web | 2 | 5 | 1 | Giriş formu |
| desktop | 0 | 0 | 2 | Başka yardımcıyla Arkadaşlar |
| desktop-alone | 2 | 2 | 0 | Güncelleme hatası, eski yerel adres |
| desktop-default-updater | 2 | 2 | 0 | Güncelleme hatası, DNS |
| desktop-env | 2 | 2 | 0 | Güncelleme hatası, DNS |

[Sayaç özeti](client-samples.json) yaklaşık saniyelik örneklerden oluşturuldu. Kısa bağlantılar iki örnek arasına düşebilir. Başarılı TCP bağlantısı, başarılı güncelleme veya giriş kanıtı değildir. Kullanıcı bilgileri, mesajlar, QR görseli, kişisel dosya yolları ve ham Discord günlükleri rapora alınmadı.

## Testi yeniden çalıştırma

Güncel kaynak ağacında ana README’deki derleme adımlarını tamamlayın. Çalışan bir Discord’u veya başka bir yardımcıyı komutlar kendiliğinden kapatmaz. Kullanıcının izniyle yalnızca seçilen komutu çalıştırın. Masaüstü için Discord’u önce normal şekilde kapatın. Her çalıştırmada yeni bir dosya ismi kullanın. Bu çevrimiçi testler CI kapsamı dışındadır. Cloudflare, Discord alan adları ile genel IP adresini görür.

~~~powershell
$tests = './tests/bin/Release/net10.0-windows/win-x64/Tests.exe'
& $tests --client-check web artifacts/web-check.jsonl
& $tests --client-check desktop artifacts/desktop-check.jsonl *> $null
~~~

Ekranı ayrıca kontrol edin. İstemciyi kapattıktan sonra ikinci bir PowerShell penceresinde ilgili raporun yanına boş bir `.stop` dosyası koyun. Örneğin `New-Item -ItemType File artifacts/web-check.jsonl.stop`. Motor en geç 15 dakika sonra kapanır. Çıkış kodu 0 yalnızca istemci bağlantısı ve bölünen kayıt görüldüğünü gösterir. İstemci arayüzü ayrıca doğrulanmalıdır.

## English summary

The Edge InPrivate session reached Discord’s Turkish login form. Discord Desktop did not reach the main screen using ZeroRoute alone. Its updater reported DNS errors for updates.discord.com. The original local helper was restarted and the Friends view returned through that helper. No credentials were entered and no message was sent. ZeroRoute needs no rented server. Optional Cloudflare DNS is an external resolver.
