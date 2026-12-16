# Run on a machine without an existing ZeroRoute installation.
$ErrorActionPreference = 'Stop'
Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    $id = '{66A01078-C88C-48F5-9EF3-B440213E82DA}_is1'
    $keys = @("HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\$id",
              "HKLM:\Software\Microsoft\Windows\CurrentVersion\Uninstall\$id",
              "HKLM:\Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\$id")
    $menu = Join-Path ([Environment]::GetFolderPath('Programs')) 'ZeroRoute.lnk'
    $shortcut = Join-Path ([Environment]::GetFolderPath('DesktopDirectory')) 'ZeroRoute.lnk'
    foreach ($existing in ($keys + @($menu,$shortcut))) {
        if (Test-Path -LiteralPath $existing) { throw 'Existing installation or shortcut. Use a clean VM.' }
    }
    if (Get-Process -Name ZeroRoute -ErrorAction SilentlyContinue) {throw 'ZeroRoute is already running'}
    $version = ([xml](Get-Content Directory.Build.props -Raw)).SelectSingleNode('/Project/PropertyGroup/Version').InnerText
    if (!$version) { throw 'Missing project version' }
    $filename = "ZeroRoute-v$version-x64-Setup.exe"
    $setup = (Resolve-Path "dist/v$version/$filename").Path
    if ((Get-Content "dist/v$version/SHA256SUMS.txt") -notcontains ((Get-FileHash $setup).Hash+"  "+$filename)) { throw 'Checksum mismatch' }
    $dest = Join-Path (Resolve-Path artifacts).Path ("install-test-"+[Guid]::NewGuid().ToString('N'))
    if (Test-Path $dest) { throw 'Unexpected existing destination' }
    $uninstall = Join-Path $dest 'unins000.exe'
    $params = '/VERYSILENT /SUPPRESSMSGBOXES /NORESTART'
    try {
        $arguments = $params+' /CURRENTUSER /NOICONS /TASKS="" /DIR="'+$dest+'"'
        $installer = Start-Process -FilePath $setup -ArgumentList $arguments -PassThru -Wait -WindowStyle Hidden
        if ($installer.ExitCode -or !(Test-Path $uninstall)) {throw "Install failed $($installer.ExitCode)"}
        & "$PSScriptRoot/smoke.ps1" "$dest/ZeroRoute.exe"
    } finally {
        if (Test-Path -LiteralPath $uninstall) {
            $remove = Start-Process -FilePath $uninstall -ArgumentList $params -PassThru -Wait -WindowStyle Hidden
            if ($remove.ExitCode) { throw 'Uninstall failed' }
        }
    }
    foreach ($path in ($keys + @($menu,$shortcut,$dest))) {
        if (Test-Path -LiteralPath $path) {throw "Uninstall left a file or registry key at $path"}
    }
    Write-Host 'Install, package self-test and uninstall passed.'
} finally { Pop-Location }
