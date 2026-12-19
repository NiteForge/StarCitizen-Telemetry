param([string]$Configuration = 'Release')
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot

Write-Host "==> Building StarCitizenCompanion ($Configuration)..." -ForegroundColor Cyan
dotnet build (Join-Path $root 'StarCitizenCompanion.csproj') -c $Configuration -m:4
if ($LASTEXITCODE -ne 0) { throw "Build failed." }

$outDir = Join-Path $root "bin\$Configuration\net462"

# Strip non-Windows native gRPC binaries so the Playnite package stays lean
Remove-Item -Force -ErrorAction SilentlyContinue (Join-Path $outDir 'libgrpc_csharp_ext.x64.dylib')
Remove-Item -Force -ErrorAction SilentlyContinue (Join-Path $outDir 'libgrpc_csharp_ext.x64.so')

$toolbox = "$env:LOCALAPPDATA\Playnite\Toolbox.exe"
if (Test-Path $toolbox) {
    Write-Host "==> Packaging extension (.pext)..." -ForegroundColor Cyan
    Get-ChildItem -Path $root -Filter "*.pext" | Remove-Item -Force
    & $toolbox pack $outDir $root
    if ($LASTEXITCODE -ne 0) { throw "Packaging failed." }

    $version = if ((Get-Content (Join-Path $outDir 'extension.yaml') -Raw) -match '(?m)^Version:\s*([^\r\n]+)') { $Matches[1].Trim() } else { "1.0.0" }
    $rawPext = Get-ChildItem -Path $root -Filter "*.pext" | Where-Object { $_.Name -like "*StarCitizenCompanion*" } | Select-Object -First 1
    if ($rawPext) {
        $cleanName = "StarCitizenCompanion_v${version}.pext"
        Rename-Item $rawPext.FullName -NewName $cleanName -Force
        Write-Host "==> Successfully packaged $cleanName in $root" -ForegroundColor Green
    }
} else {
    Write-Host "Toolbox.exe not found at $toolbox; skipping packaging." -ForegroundColor Yellow
}
