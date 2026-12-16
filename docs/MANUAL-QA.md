# Manual QA / Bekleyen senaryolar

Run on a disposable authorized Windows 10 and 11 test machine. Record build, mode, hardware class, sample count, error category and before/after results only. Do not record accounts, destination histories or private network details. All rows below remain open unless separately evidenced in TESTS.md.

| Scenario | Steps | Expected |
| --- | --- | --- |
| Link down | Start an authorized transfer, disconnect adapter in lab, restore link | Error is visible, new connections can use active PAC or a fresh session |
| Sleep and resume | Suspend for 30 seconds with a tunnel and resume | Lease expires or contact resumes. UI shows actual state and can restart |
| Wi-Fi / Ethernet | Move between test adapters twice | Default queries use Windows DNS. Retest optional Discord DNS after cache expiry. No stale system proxy |
| DNS invariance | Compare adapter DNS configuration in memory before launch, after stop and after uninstall | Identical values. Restoration is unnecessary because ZeroRoute never sets them |
| Discord DNS | Start with the switch off, enable it, then restart the engine and finally turn it off | Only Discord hosts use Cloudflare in the enabled session. Check the new PAC after each restart and confirm no browser fallback for successful requests |
| Missing dependency (passed on this build) | Omit zr_core.dll in a disposable extracted copy, run offline self-test | Nonzero exit, no active worker. A kernel-driver fault is inapplicable |
| Reboot | Enable current-user startup and quiet mode, restart the lab VM then disable startup | Exactly one tray UI, no automatically enabled relay or service |
| Installation | Test default location, shortcuts and uninstall in a new account | Only selected shortcuts appear. Unrelated user data survives |
| Network throughput | Repeat identical authorized transfers in randomized order 20 times | Report median and percentiles with direct reference. Report changes above 1% |
| Long duration | Run idle and with alternating loads for 8 hours | Record handle trend, worker private bytes and working set. Investigate sustained growth |
| Games | Compare a repeatable match or replay on both paths with consent | Record frame times, latency, Discord quality and errors. Leave anti-cheat unchanged |
| Accessibility | Narrator, tab order, high contrast, 100/150/200% display scaling and mixed monitors | Readable controls, visible focus, no clipping |
| Releases | Use protected test signing keys and staged repository | Reject wrong signature, tampering, wrong version and interrupted download. Test manual recovery |

Use [the Discord matrix](COMPATIBILITY.md) for separate feature checks. A login screen or successful compilation does not pass any other row.
