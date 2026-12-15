# Third-party components

ZeroRoute source, logo and test fixtures are original and use the MIT license. No GoodbyeDPI, zapret, WinDivert, Discord, game or anti-cheat code is included. Names identify compatibility targets only.

* [Rust](https://rust-lang.org/policies/licenses/) core is used under the MIT option. See Rust-LICENSE.txt. No Cargo crates or C runtime are linked to the no_std object.
* [Microsoft.NETCore.App.Runtime.win-x64](https://www.nuget.org/packages/Microsoft.NETCore.App.Runtime.win-x64) and [Microsoft.WindowsDesktop.App.Runtime.win-x64](https://www.nuget.org/packages/Microsoft.WindowsDesktop.App.Runtime.win-x64) are NuGet runtime packs with MIT metadata. Self-contained distributions retain the exact pack licenses, runtime notices and SDK third-party notices under licenses/. Individual included works may have other terms. The SDK is not bundled.
* Setup is built with [Inno Setup](https://jrsoftware.org/), copyright © 1997–2026 Jordan Russell and portions © 2000–2026 Martijn Laan. The unmodified setup engine retains its own license and branding. See licenses/Inno-Setup.txt in distributions.
* Windows system APIs and fonts are supplied by Windows. The optional browser and Discord are installed separately by the user.
* The marketing sources include three unmodified Inter Display 4.1 weights under the [SIL Open Font License 1.1](marketing/assets/fonts/LICENSE.txt). The optional video build invokes FFmpeg and FFprobe as external tools. Video tools and Inter are excluded from the desktop application.

Build-time policy rejects undeclared PackageReferences and new runtime packs until reviewed. A matching SPDX identifier alone does not settle redistribution obligations. Review runtime notices and signing inputs before each release.
