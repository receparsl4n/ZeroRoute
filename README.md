# ZeroRoute

**No VPN. No Detours. Just Connection.**

[ Türkçe ](README.tr.md) · [Test evidence](docs/TESTS.md) · [Architecture](ARCHITECTURE.md) · [Security](SECURITY.md) · [Contributing](CONTRIBUTING.md)

Experimental local TLS relay for Windows 10/11 x64. A small Rust parser finds a safe record boundary for a matching ClientHello. A separate process forwards encrypted bytes to the original host. No remote proxy service, driver, administrator rights, account, private CA or telemetry.

**0.1.0-alpha.3** passed the update check and opened [Discord Desktop 1.0.9273 and 1.0.9274](docs/alpha3/README.md) with an existing account on one Windows 11 PC. The previous helper was off. The [web sign-in page](docs/alpha2/CLIENTS.md) also loaded in an earlier test. A full Discord upgrade, fresh sign-in and voice calls remain untested.

![Eight-second demo of desktop activation, Discord Only selection and game exclusions](docs/images/preview-en.gif)

[Trailer source and rendering](marketing/README.md) · [Dashboard](docs/images/home.png) · [Modes](docs/images/modes-en.png)

## Run on Windows

Use 64-bit Windows 10 build 19041 or later or Windows 11. The two self-contained packages include .NET. No separate runtime or filter driver is needed.

1. Check the SHA-256 of the desired file against a separately trusted copy of SHA256SUMS.txt. This development build has no publisher signature. Do not disable Windows protections to install it.
2. Choose the per-user Setup executable or extract **all** files from the Portable ZIP to a writable folder you control. Start ZeroRoute.exe. Open **Ayarlar → English** to change language.
3. Select a mode under **Connection**. The default is system DNS. Enabling **DNS over HTTPS for Discord** lets Cloudflare see the engine’s Discord queries and your public IP address. Windows DNS settings stay unchanged. Optionally add a bare ASCII domain in **Applications**. Subdomains are included. Discord Only ignores added domains.
4. For Discord Desktop, fully quit Discord and any other launcher. With the engine off, choose **Open Discord** on Home. This starts Discord Only with Balanced and Cloudflare DNS for the session. Keep ZeroRoute running. For Discord Web, activate the engine and open the site from **Applications** in Edge or Chrome. Other compatible clients can use the session PAC URL.
5. Check the counters in Connection. A successful HTTPS status alone cannot prove a split happened. Close launched windows before changing profiles or restarting. Reopen from Applications to use the new URL. Browser processes left running in the background may retain an old PAC setting.
6. Use **Benchmark** for an offline comparison and JSON export. Home’s **Test** sends a separate public Discord request. Home skips ICMP when the engine uses Cloudflare. Otherwise the last ICMP sample appears when available. **Ping test** always uses system DNS for its separate opt-in comparison of two sets of 10 ICMP probes to discord.com with the worker stopped and idle. ICMP never travels through the relay.
7. Closing the window stops the worker. **Hide** keeps it in the tray. Turn off sign-in launch before moving a portable copy. Uninstall from Windows Settings or remove the extracted directory. See [local data](PRIVACY.md).

## Coverage

| Feature | Evidence and limitations |
| --- | --- |
| TLS over TCP 443 | Real SChannel loopback exchange with a split ClientHello passed. HTTP/2 negotiation is left to endpoints. |
| Discord Web, desktop, voice and CDN | [Per-feature status](docs/COMPATIBILITY.md). Desktop opened with an existing session. |
| Games and seven Turkish ISP presets | Experimental. Game-name exclusion logic tested locally. No live game certification. |
| Other traffic | PAC returns DIRECT outside scope. Raw UDP, QUIC and HTTP/3 are outside the relay. DNS, IP blocks and encrypted server names can prevent useful processing. |
| Updates | Off in this build. [Release procedure](docs/RELEASE.md). |

## Performance

Across [20 paired local TLS runs](docs/alpha2/README.md) on Windows 11, the median added round trip was 0.027 ms and the median paired download change was −1.36%. The idle worker used about 33.4 MiB. The 30 MB and under 1% download loss targets remain open. See [previous measurements](docs/TESTS.md). These local results cannot predict WAN performance or FPS.

## Build

Use PowerShell 7, .NET SDK 10.0.405 and Rust 1.100.1 x86_64-pc-windows-msvc with rustfmt. Rustup reads rust-toolchain.toml. The native build uses the bundled rust-lld linker. No Cargo packages, external C compiler or Visual Studio solution extensions are required.

~~~powershell
./scripts/build.ps1 -Check -Render
./scripts/inno.ps1
./scripts/package.ps1
./scripts/verify-package.ps1
~~~

Run from the project root. If the SDKs are missing, run `./scripts/toolchain.ps1` first in the same PowerShell session. This optional helper downloads hash-pinned compiler archives into artifacts/toolchain and sets only process environment variables. Build products go to artifacts/ and versioned subfolders of dist/. The compiler helper downloads a pinned NuGet package and checks its hash and signatures. The optional online test is excluded from CI. See [test guide](docs/TESTS.md) and [release instructions](docs/RELEASE.md).

## Community and license

Report reproducible bugs with the templates. Use the [private process](SECURITY.md) for vulnerabilities. See [open work](ROADMAP.md), [contributing](CONTRIBUTING.md) and [conduct](CODE_OF_CONDUCT.md). ZeroRoute is [MIT licensed](LICENSE). Thanks to the Rust, .NET, WPF and Inno Setup communities. See [third-party notices](THIRD_PARTY_NOTICES.md).
