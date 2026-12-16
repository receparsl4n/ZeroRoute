param([string]$Tag, [switch]$Source, [switch]$IncludeUntracked)
$ErrorActionPreference = 'Stop'
Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    $version = ([xml](Get-Content Directory.Build.props -Raw)).SelectSingleNode('/Project/PropertyGroup/Version').InnerText
    if (!$version) { throw 'Missing project version' }
    if ($Tag -and $Tag -cne "v$version") { throw 'Tag must match Directory.Build.props' }
    if ($IncludeUntracked -and !$Source) { throw 'Use -IncludeUntracked with -Source only.' }
    $stem = "ZeroRoute-v$version-x64"
    $stage = New-Item -Type Directory "artifacts/publish-$([Guid]::NewGuid().ToString('N'))"
    $out = New-Item -Type Directory -Force "dist/v$version"
    $compiler = (Get-Command ISCC.exe).Source
    if ((Get-FileHash $compiler).Hash -ne 'E0F9F1DC32032650C6629F6DEE41EB6D20BA140E4E3C07C25D8A24F9BA781644') { throw 'Use scripts/inno.ps1 for the reviewed Inno compiler' }
    if ((Get-AuthenticodeSignature $compiler).Status -ne 'Valid') { throw 'Untrusted ISCC' }
    dotnet publish src/desktop/ZeroRoute.csproj -c Release -r win-x64 --self-contained true --no-restore -o "$stage" -p:DebugType=None -p:DebugSymbols=false
    if ($LASTEXITCODE) { throw 'Publish failed' }
    $product = (Get-Item -LiteralPath "$stage/ZeroRoute.exe").VersionInfo.ProductVersion
    if (($product -split '\+')[0] -cne $version) { throw "Unexpected product version: $product" }
    $pe = [System.Reflection.PortableExecutable.PEReader]::new([IO.File]::OpenRead("$stage/ZeroRoute.dll"))
    try {
        if ($pe.ReadDebugDirectory().Type -contains 'CodeView') { throw 'Unexpected PDB reference in the release DLL. Rebuild Release first.' }
    } finally { $pe.Dispose() }
    $components = @()
    $assets = Get-Content src/desktop/obj/project.assets.json -Raw | ConvertFrom-Json
    $packages = $assets.packageFolders.PSObject.Properties.Name | Select-Object -First 1
    $legal = New-Item -Type Directory "$stage/licenses"
    $runtime = Get-Content "$stage/ZeroRoute.runtimeconfig.json" -Raw | ConvertFrom-Json
    foreach ($item in $runtime.runtimeOptions.includedFrameworks) {
        $pack = "$($item.name).Runtime.win-x64"
        $v = $item.version
        $runtimeDir = "$packages/$pack/$v"
        $destination = New-Item -ItemType Directory "$legal/$pack"
        Get-ChildItem "$runtimeDir/*" -Include 'LICENSE*','*NOTICES*' | Copy-Item -Destination $destination
        if (!(Get-ChildItem "$destination/LICENSE*")) {throw 'Runtime license missing'}
        $components += @{type='framework';name=$pack;version=$v;purl="pkg:nuget/$pack@$v";licenses=@(@{license=@{id='MIT'}})}
    }
    if($components.Count -lt 2){throw 'Missing runtime components'}
    $sdk = Split-Path (Get-Command dotnet.exe).Source -Parent
    Copy-Item "$sdk/ThirdPartyNotices.txt" $legal
    Copy-Item (Join-Path (Split-Path $compiler -Parent) 'license.txt') "$legal/Inno-Setup.txt"
    Copy-Item LICENSE,Rust-LICENSE.txt -Destination $stage
    Get-ChildItem -File -Filter '*.md' | Copy-Item -Destination $stage
    Copy-Item docs -Destination $stage -Recurse
    $mediaDocs = New-Item -Type Directory -Force "$stage/marketing/assets/fonts"
    Copy-Item marketing/assets/fonts/LICENSE.txt -Destination $mediaDocs
    Copy-Item marketing/README.md -Destination "$stage/marketing"
    Copy-Item marketing/evidence -Destination "$stage/marketing" -Recurse
    $components += @{type='library';name='zr_core.dll';version=$version;hashes=@(@{alg='SHA-256';content=(Get-FileHash "$stage/zr_core.dll").Hash});licenses=@(@{license=@{id='MIT'}})}
    $components += @{type='library';name='Rust core';version=((rustc --version) -split ' ')[1];licenses=@(@{license=@{id='MIT'}})}
    $components += @{type='application';name='Inno Setup';version="7.1.1";licenses=@(@{license=@{name='Inno Setup License'}})}
    $bom = [ordered]@{bomFormat='CycloneDX';specVersion='1.6';serialNumber="urn:uuid:$([Guid]::NewGuid())";version=1;metadata=@{timestamp=[DateTime]::UtcNow.ToString('yyyy-MM-ddTHH:mm:ssZ');component=@{type='application';name='ZeroRoute';version=$version}};components=$components}
    $bom | ConvertTo-Json -Depth 12 | Set-Content "$out/SBOM.json" -Encoding utf8NoBOM
    $zip = "$out/$stem-Portable.zip"
    $temp = "$stage.zip"
    [IO.Compression.ZipFile]::CreateFromDirectory($stage.FullName,$temp,[IO.Compression.CompressionLevel]::Fastest,$false)
    Move-Item -LiteralPath $temp -Destination $zip -Force
    & $compiler /Qp "/DVersion=$version" "/DStage=$stage" "/DOutput=$out" installer/ZeroRoute.iss
    if ($LASTEXITCODE) { throw 'Installer failed' }
    $notes = ((Get-Content CHANGELOG.md -Raw -Encoding utf8) -split '(?m)^## ZeroRoute v',2)[0].TrimEnd()
    if (!$notes.StartsWith("# ZeroRoute v$version" + [char]10) -and !$notes.StartsWith("# ZeroRoute v$version" + [char]13)) { throw 'Changelog version mismatch' }
    $notes | Set-Content "$out/RELEASE_NOTES.md" -Encoding utf8NoBOM
    $names = "$stem-Setup.exe","$stem-Portable.zip","SBOM.json","RELEASE_NOTES.md"
    if ($Source) {
        $sourceName = "ZeroRoute-v$version-Source.zip"
        & "$PSScriptRoot/export-source.ps1" -Destination "$out/$sourceName" -IncludeUntracked:$IncludeUntracked
        $names += $sourceName
    }
    $names | ForEach-Object {
        (Get-FileHash "$out/$_").Hash.ToLowerInvariant()+"  "+$_
    } | Set-Content "$out/SHA256SUMS.txt" -Encoding utf8NoBOM
    Get-Content "$out/SHA256SUMS.txt"
} finally { Pop-Location }
