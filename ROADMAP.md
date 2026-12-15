# Roadmap / Yol haritası

## Release gates

- Reproduce full Discord Web and desktop use on authorized networks with both system DNS and optional Discord DNS. Public API discovery has passed once with Cloudflare. Verify actual media downloads separately. Track each feature independently. Determine which Chromium and Electron versions accept a session PAC.
- Test IP family selection, ECH, long-lived sockets, HTTP/2, HTTP/3 fallback, partial TLS records, battery use, roaming, sleep, reboot and a clean Windows 10 VM.
- Compare repeated WAN transfers, idle working set and private bytes, long-duration memory growth, high concurrency and in-game frame times. Keep raw comparisons, including regressions.
- Review local proxy abuse, browser-profile reuse and stale cached PAC behavior. Review whether a signed optional system backend is justified by actual user feedback.
- Establish verified release ownership, private security reporting, a protected signing process, publisher certificates and tested rollback after installation. Rehearse stable and beta delivery.
- Audit accessibility with Narrator and scaled displays. Collect opt-in ISP reports before differentiating presets.

## Türkçe

Kararlı sürüm için öncelikler gerçek Discord ve oyun kabul testleri, Windows 10 ve ağ geçişi testleri, uzun süreli bellek ölçümü, güvenlik incelemesi, imzalı dağıtım ve geri alma doğrulamasıdır. Henüz bir kararlı sürüm tarihi yoktur.
