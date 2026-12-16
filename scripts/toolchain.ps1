# Optional, isolated Windows x64 tools for contributors without an SDK.
# Run in PowerShell 7 from the repository root. No permanent PATH or registry edits.
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_GENERATE_ASPNET_CERTIFICATE = 'false'
$env:DOTNET_NOLOGO = '1'
$dir = (New-Item -Type Directory -Force (Join-Path $PSScriptRoot '../artifacts/toolchain')).FullName
function Get-VerifiedCompilerArchive([string]$Url, [string]$File, [string]$Hash) {
    $algo = if ($Hash.Length -eq 128) { 'SHA512' } else { 'SHA256' }
    if (!(Test-Path -LiteralPath $File)) {Invoke-WebRequest $Url -OutFile $File}
    if ((Get-FileHash -LiteralPath $File -Algorithm $algo).Hash -ne $Hash) { throw "Untrusted archive $File" }
}
if (!(Test-Path "$dir/dotnet/dotnet.exe")) {
    Get-VerifiedCompilerArchive 'https://builds.dotnet.microsoft.com/dotnet/Sdk/10.0.405/dotnet-sdk-10.0.405-win-x64.zip' "$dir/sdk.zip" '0F6F74B00A3A610520F722AE54EF00FDD5039DF797EAE23F42ED705A0D7D156759CA4AEDBF888F5039D60D75E9A547E330E03E3F73A567A06C519FB09237C282'
    [IO.Compression.ZipFile]::ExtractToDirectory("$dir/sdk.zip","$dir/dotnet",$true)
}
$hashes = @{
    'rustc' = 'a7b9a26622f73a766420dfda1537b9db46e8bb824f61cad5723e2084353bfc20'
    'rust-std' = '9c84d2c6d08edc061bb86653995dc371d15a2a698b6f7c2b2f05f8e4bc591dbb'
    'rustfmt' = '289b04844a70ca878ba4a9708ca0dc3f0f6b1d77b9093c0ecdfbe14f5443a3b1'
}
$rust = New-Item -Type Directory -Force "$dir/rust"
foreach ($part in $hashes.Keys) {
    $file = "$part-1.100.1-x86_64-pc-windows-msvc"
    if (Test-Path "$dir/$part.ready") {continue}
    Get-VerifiedCompilerArchive "https://static.rust-lang.org/dist/2026-11-27/$file.tar.gz" "$dir/$part.tar.gz" $hashes[$part]
    tar.exe -xzf "$dir/$part.tar.gz" -C $dir
    if ($LASTEXITCODE) {throw "Unable to extract $part"}
    foreach ($component in Get-Content "$dir/$file/components") {
        Copy-Item "$dir/$file/$component/*" -Destination $rust -Recurse -Force
    }
    Set-Content "$dir/$part.ready" $file
}
$env:DOTNET_ROOT = "$dir/dotnet"
$env:PATH = "$dir/dotnet;$dir/rust/bin;$env:PATH"
$env:NUGET_PACKAGES = "$dir/packages"
dotnet --version
rustc --version
rustfmt --version
