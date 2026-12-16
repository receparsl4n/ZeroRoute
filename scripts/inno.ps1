$ErrorActionPreference = 'Stop'
$dir = New-Item -Type Directory -Force (Join-Path $PSScriptRoot '../artifacts/compiler')
$file = "$dir/Tools.InnoSetup.7.1.1.nupkg"
Invoke-WebRequest 'https://api.nuget.org/v3-flatcontainer/tools.innosetup/7.1.1/tools.innosetup.7.1.1.nupkg' -OutFile $file
if ((Get-FileHash $file).Hash -ne '116CC1548C861F2F9BB9AEF9B3017ED834E49804B6435853A8B6BA2E8F76BA67') { throw 'Compiler package hash mismatch' }
dotnet nuget verify $file --all
if ($LASTEXITCODE) { throw 'Compiler package signature' }
[IO.Compression.ZipFile]::ExtractToDirectory($file,$dir.FullName,$true)
if ((Get-AuthenticodeSignature "$dir/tools/ISCC.exe").Status -ne 'Valid') { throw 'Untrusted compiler' }
$env:PATH = "$dir/tools;$env:PATH"
