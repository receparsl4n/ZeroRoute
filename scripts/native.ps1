$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$out = New-Item -Type Directory -Force -Path "$root/artifacts/native"
$sysroot = rustc --print sysroot
$linker = Join-Path $sysroot 'lib/rustlib/x86_64-pc-windows-msvc/bin/rust-lld.exe'
rustc --edition 2024 --crate-name zr_core --crate-type lib --emit=obj -Dwarnings -C opt-level=3 -C panic=abort "$root/src/core/lib.rs" -o "$out/zr_core.obj"
if ($LASTEXITCODE) { throw 'Rust compile failed' }
& $linker -flavor link /dll /nodefaultlib /noentry /machine:x64 /dynamicbase /nxcompat /Brepro /export:zr_split "/out:$out/zr_core.dll" "$out/zr_core.obj"
if ($LASTEXITCODE) { throw 'Rust link failed' }
