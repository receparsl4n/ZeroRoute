param([Parameter(Mandatory)][string]$Exe,[switch]$DohIdle)
$ErrorActionPreference = 'Stop'
$psi = [Diagnostics.ProcessStartInfo]::new((Resolve-Path $Exe).Path,'--self-test')
if ($DohIdle) { $psi.Arguments = '--self-test-doh-idle' }
$psi.UseShellExecute = $false
$psi.CreateNoWindow = $true
$psi.RedirectStandardOutput = $true
$p = [Diagnostics.Process]::Start($psi)
try {
    if (!$p.WaitForExit(30000)) { $p.Kill(); throw 'Package check timed out' }
    if ($p.ExitCode) {throw "Package check failed $($p.ExitCode)"}
    $data = $p.StandardOutput.ReadToEnd()
    if (($data | ConvertFrom-Json).IdleWindowMs -lt 5000) {throw 'Missing measurement'}
    $data.Trim()
} finally { $p.Dispose() }
