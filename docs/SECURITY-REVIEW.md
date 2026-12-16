# Security assessment / Güvenlik değerlendirmesi

Internal review updated on 2026-12-16. No independent audit has been performed. Treat the build as experimental.

| Boundary | Implemented control | Residual risk |
| --- | --- | --- |
| Process control | Current-user pipes, unpredictable names, peer PID and executable checks, bounded frames, expiry and exit on EOF | A compromised account can alter local files or deny service. Keep builds in a user-controlled folder. |
| Network | Loopback listener, domain suffix boundary, public-address screening, resolved addresses passed directly to sockets, port 443, handshake timeout and bounded concurrency | Local processes that learn the port may connect to allowed public targets. The port has no client authentication. Shared or untrusted multi-user hosts need additional isolation. A stale PAC can fall back to direct. |
| Discord startup | Loopback, random path, process name check, two manifest paths, HTTPS to updates.discord.com, response size limit, no redirects or cookies, cleanup journal | A process name does not authenticate a publisher. Same-user processes may read the temporary setting. A full package upgrade remains untested. |
| Optional DNS | Connection switch or one-session desktop launcher, built-in Discord names only, HTTPS certificate checks, bounded JSON, question and alias binding, public IP restrictions and session cache | Cloudflare receives names and public IP. Its hostname depends on Windows DNS. The browser can attempt DIRECT. There is no DNSSEC validation by the app itself. |
| TLS | No MITM, no root install, length checks, no handshake byte edits, no request replay | ECH, already fragmented records and nonmatching names are passed through. Split records can be rejected by endpoints. |
| Native code | Bounded Rust slicing, no heap or syscalls in parser, validated array lengths at P/Invoke boundary | Unsafe FFI depends on the managed caller. Seeded fuzzing is limited. |
| Local data | No packet log. Only configuration on disk. Current session counters live in memory | Browser-managed data and chosen domain names can be sensitive. Shared machine permissions and cloud sync matter. |
| Release | Pinned compiler package and signature checks, signed manifest verification code, explicit download consent, no execution | No maintainer key, repository binding or Authenticode signing certificate supplied. Unsigned local packages are not public release candidates. Automatic recovery after manual installation remains open. |
| Dependencies | Locked restore, no third-party PackageReference, MIT runtime-pack metadata review, compiler validation and NuGet audit | Package audit does not cover every bundled native DLL, OS component, compiler or SDK advisory. Update pinned tools before release. |

Normal operation does not change Defender, firewall, Windows DNS settings, driver policy, browser installation or game files. The benchmark certificate belongs only to its own server. The client pins that certificate for the local test. Normal HTTPS uses the application's trust settings. For security reporting see [SECURITY.md](../SECURITY.md).
