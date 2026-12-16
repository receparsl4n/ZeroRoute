$ErrorActionPreference = 'Stop'
Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    $json = dotnet list ZeroRoute.slnx package --vulnerable --include-transitive --no-restore --format json
    if ($LASTEXITCODE) { throw 'NuGet audit unavailable' }
    $audit = $json | ConvertFrom-Json
    if ($audit.problems -or ($json -match '"vulnerabilities"')) { throw 'NuGet audit reported issues' }
    $json | Set-Content artifacts/audit.json
    $allowed = 'Microsoft.NETCore.App.Runtime.win-x64','Microsoft.WindowsDesktop.App.Runtime.win-x64','Microsoft.AspNetCore.App.Runtime.win-x64'
    foreach ($source in 'src/desktop','tests') {
        $assets = Get-Content "$source/obj/project.assets.json" -Raw | ConvertFrom-Json
        foreach ($lib in $assets.libraries.PSObject.Properties) {
            if ($lib.Value.type -ne 'project') { throw "Unreviewed package $($lib.Name)" }
        }
        $packages = $assets.packageFolders.PSObject.Properties.Name | Select-Object -First 1
        foreach ($pack in $assets.project.frameworks.PSObject.Properties.Value.downloadDependencies) {
            if ($pack.name -notin $allowed) { throw "Unreviewed pack $($pack.name)" }
            $version = ($pack.version -split '[,\]]')[0].TrimStart('[')
            [xml]$nuspec = Get-Content "$packages/$($pack.name)/$version/$($pack.name).nuspec" -Raw
            if ($nuspec.package.metadata.license.InnerText -ne 'MIT') {throw "License review needed for $($pack.name)"}
        }
    }
    Write-Host 'No external package references. Runtime pack MIT metadata checked.'
} finally { Pop-Location }
