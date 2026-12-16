param([Parameter(Mandatory)][string]$Destination, [switch]$IncludeUntracked)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$target = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Destination)
$temp = "$target.$([guid]::NewGuid().ToString('N')).tmp"
Push-Location $root
try {
    if (!(Test-Path -LiteralPath .git)) { throw 'Source export requires a Git checkout.' }
    $options = @('--cached')
    if ($IncludeUntracked) { $options += '--others','--exclude-standard' }
    $paths = @(git -c core.quotepath=false ls-files @options)
    if ($LASTEXITCODE) { throw 'Could not enumerate source files' }
    foreach ($required in '.github/workflows/windows.yml','Directory.Build.props','LICENSE','src/desktop/ZeroRoute.csproj','scripts/package.ps1','tests/Tests.csproj','README.md','README.tr.md','marketing/README.md') {
        if ($paths -cnotcontains $required) { throw "Missing release input: $required" }
    }
    $archive = [IO.Compression.ZipFile]::Open($temp, [IO.Compression.ZipArchiveMode]::Create)
    try {
        foreach ($path in $paths) {
            if ($path -match '(^|/)(\.\.?|\.git|\.vs|bin|obj|artifacts|dist|node_modules|\.env(\..*)?)(/|$)|^marketing/(out|work)/|\.(key|pem|pfx|p12|user|log|etl|pcap\w*|dmp|exe|dll|pdb|zip|mp4|wav)$' -or
                $path -match '[:\\"]|^/' -or (Get-Item -Force -LiteralPath $path).LinkType) {
                throw "Review unexpected source entry: $path"
            }
            [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, "$root/$path", "ZeroRoute/$path", [IO.Compression.CompressionLevel]::Optimal)
        }
    } finally { $archive.Dispose() }
    [IO.File]::Move($temp,$target,$true)
    Write-Host "Source archive contains $($paths.Count) files."
} finally {
    if (Test-Path -LiteralPath $temp) { Remove-Item -LiteralPath $temp }
    Pop-Location
}
