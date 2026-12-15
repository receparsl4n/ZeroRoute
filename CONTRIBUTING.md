# Contributing / Katkı

1. Use a fork and a focused branch. Do not upload dist/, artifacts/, user settings or packet captures.
2. Read [architecture](ARCHITECTURE.md) and [security](SECURITY.md). Keep tests isolated and use only networks, accounts and devices you are authorized to test.
3. Reproduce with PowerShell 7 using `./scripts/build.ps1 -Check -Render`. Format with `dotnet format ZeroRoute.slnx` and `rustfmt --edition 2024 src/core/lib.rs`. Inspect both language renders.
4. Include a failing regression test for fixes. Explain network scope, data retention, resource changes and any license or runtime additions. Update user-facing strings in both languages.
5. Add provider presets to configs/providers.json as a unique Name and a Profile index from 1 to 3. Provide anonymized comparison data for any tuning. New entries remain experimental until separately verified.
6. Use the issue forms for non-sensitive questions. Keep vulnerability details private. A maintainer should review the code, verify CI and inspect release artifacts before publication.

## Türkçe

Küçük ve tek amaçlı bir dal açın. Değişikliği çevrimdışı testlerle doğrulayın ve iki dildeki ekranları inceleyin. ISS profili eklerken ad, 1–3 arasında başlangıç profili ve kişisel bilgi içermeyen karşılaştırma sağlayın. Yeni profiller deneyseldir. İmzalama anahtarı, trafik kaydı veya kullanıcı ayarı paylaşmayın.
