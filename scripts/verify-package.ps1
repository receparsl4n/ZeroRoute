$ErrorActionPreference = 'Stop'
Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    $version = ([xml](Get-Content Directory.Build.props -Raw)).SelectSingleNode('/Project/PropertyGroup/Version').InnerText
    if (!$version) { throw 'Missing project version' }
    $stem = "ZeroRoute-v$version-x64"
    $names = "$stem-Setup.exe","$stem-Portable.zip","SBOM.json","RELEASE_NOTES.md"
    $folder = "dist/v$version"
    $source = "ZeroRoute-v$version-Source.zip"
    if (Test-Path -LiteralPath "$folder/$source") { $names += $source }
    if (Test-Path -LiteralPath "$folder/PACKAGE-CHECKS.json") { $names += 'PACKAGE-CHECKS.json' }
    $sums = Get-Content "$folder/SHA256SUMS.txt"
    if ($sums.Count -ne $names.Count) { throw 'Unexpected checksum manifest entry count' }
    foreach ($name in $names) {
        if ($sums -notcontains ((Get-FileHash "$folder/$name").Hash+"  "+$name)) {throw "Mismatch $name"}
    }
    $target = Join-Path (Resolve-Path artifacts).Path "portable-$version"
    if (Test-Path $target) { $target += '-'+[guid]::NewGuid().ToString('N') }
    [IO.Compression.ZipFile]::ExtractToDirectory((Resolve-Path "$folder/$stem-Portable.zip").Path,$target)
    $bom = Get-Content "$folder/SBOM.json" -Raw | ConvertFrom-Json
    if ($bom.metadata.component.version -cne $version -or ((Get-Item "$target/ZeroRoute.exe").VersionInfo.ProductVersion -split '\+')[0] -cne $version) { throw 'Package version mismatch' }
    if (Test-Path "$target/ZeroRoute.pdb") { throw 'Unexpected debug symbols' }
    $dll = $bom.components | Where-Object name -eq 'zr_core.dll'
    if ((Get-FileHash "$target/zr_core.dll").Hash -ne $dll.hashes[0].content) {throw 'Native library mismatch'}
    & "$PSScriptRoot/smoke.ps1" "$target/ZeroRoute.exe"
    Write-Host "Checksums and portable self-test passed. $target"
} finally {Pop-Location}
