# Architecture / Mimari

## Data flow

~~~text
WPF control process  ← current-user named pipe →  worker process
                                                     │
opted-in client  → session PAC → local CONNECT → Rust ClientHello decision
                       │                             │
                       └ other domains DIRECT        └ original destination TCP 443
~~~

The same executable has two entry paths. Worker startup is separated from WPF initialization. A random pipe name, CurrentUserOnly, process IDs checked at both ends and comparison of executable paths bind the pair. Versioned binary frames carry only the mode, profile, network flags, domains and process exceptions to the worker. The 64 KiB limit applies before allocation. The worker rejects malformed lists, undefined flags and trailing data. The parent path check uses [QueryFullProcessImageNameW](https://learn.microsoft.com/en-us/windows/win32/api/winbase/nf-winbase-queryfullprocessimagenamew) with limited query and synchronization permissions. A poll renews a 20-second lease. EOF stops the worker when the UI dies. No persistent service, packet filter, DNS, adapter or route needs cleanup. The user can deliberately leave the UI running in the tray.

## Network scope

The control plane is separate from the IPv4 loopback data endpoint. A random PAC URL supplies exact or dot-boundary suffix matches and direct fallback. The listener accepts CONNECT for matching ASCII domains on port 443 only. By default it resolves through the system, screens address ranges and connects to a resolved address. Upstream IPv4 and IPv6 are supported by the socket layer. Unselected applications continue normally. The local data listener is shared with local processes that discover its ephemeral port. The PAC path is not a credential.

When enabled, the relay queries [Cloudflare’s HTTPS JSON endpoint](https://developers.cloudflare.com/1.1.1.1/encryption/dns-over-https/make-api-requests/dns-json/) for A and AAAA records of built-in Discord hosts only. The client uses platform certificate validation, a five-second timeout, a 64 KiB response limit and no cookies, redirects or proxy. The resolver checks the echoed name and type, follows up to eight aliases within the reply and accepts addresses only from the matching owner after public-address screening. A positive result for either address family is usable. The in-memory cache holds at most 64 names and limits reuse to the returned TTL or 60 seconds, whichever is shorter. A failed lookup ends the relay attempt. No automatic system retry for that name occurs inside the relay. A PAC client may still try DIRECT. The provider hostname uses Windows DNS.

A pure Rust no_std function checks nested lengths and the server name in one complete TLS handshake record. It returns a split offset or zero. C# emits two consecutive records, preserving handshake bytes and record versions. No TLS termination or certificate substitution occurs. See [RFC 8446 section 5.1](https://www.rfc-editor.org/rfc/rfc8446#section-5.1). The separate test fixture is its own loopback TLS endpoint. No TLS client keys are read.

Smart tries two variants on successive failed handshakes. Compatibility and Discord Only try up to three. Gaming and Performance allow one. After these attempts the same host is forwarded unchanged for the session. Custom pins the chosen profile. A first response resembling ServerHello is a heuristic, not proof of application success. No request is replayed. Up to 256 failure entries are held in memory. The default concurrency limit is 128 tunnels with pooled 64 KiB copy buffers. Performance mode uses 64 tunnels with 8 KiB buffers. The first flight has a 12-second limit. The two directions close together on EOF.

## Decisions

* Rust handles bounded binary parsing. C# handles sockets, process ownership, IPC, benchmarking and WPF. They share only a native offset ABI. No third-party runtime package APIs are required.
* [WinDivert](https://www.reqrypt.org/windivert-faq.html) would require elevated driver deployment. The first experiment favors application opt-in with no elevated component. This sacrifices system-wide coverage and clients that ignore PAC.
* [CurrentUserOnly](https://learn.microsoft.com/en-us/dotnet/api/system.io.pipes.pipeoptions) is combined with PID checks. A compromised account is outside the trust boundary.
* [Chromium proxy options](https://chromium.googlesource.com/chromium/src/+/HEAD/net/docs/proxy.md) can vary by client. Browser opt-in uses a separate profile, with policy and URL refresh limitations. No application files are patched.

## Türkçe özet

Arayüz aynı yürütülebilir dosyadan ayrı bir motor süreci başlatır. İki uç kullanıcıyı, işlem kimliğini ve beklenen programı denetler. Arayüz kaybolursa kanal kapanır. Kısıtlı yerel proxy yalnızca PAC ile seçilen HTTPS hedeflerine bağlanır. Rust ilk TLS kaydını doğrular, C# kayıtları aktarır. Başarısız denemede yalnızca yeni bağlantının profili değişir. Sürücü veya sistem genelinde ayar yoktur.

## Discord Desktop startup

With the worker stopped, Open Discord starts a session with Discord Only, Balanced and Cloudflare DNS for Discord. The saved profile stays intact. An active worker keeps its existing configuration.

The worker temporarily sets NEW_UPDATE_ENDPOINT in Discord settings to a loopback address with a random path. Existing overrides take precedence. The local listener accepts only the app and phoenix manifest GET routes from a process named Discord. It fetches the JSON from updates.discord.com over HTTPS via the relay, without redirects or cookies. The worker removes its override after success, after a 60-second timeout or on shutdown. A local journal supports recovery after a crash. See [desktop test evidence](docs/alpha3/README.md).
