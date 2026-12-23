# Builds dist\CatPet.exe with the C# compiler that ships inside Windows. Nothing to install.
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$dist = Join-Path $root 'dist'
New-Item -ItemType Directory -Force $dist | Out-Null
$exe = Join-Path $dist 'CatPet.exe'; $ico = Join-Path $dist 'cat.ico'
$common = @('/nologo', '/target:winexe', '/optimize+', '/platform:anycpu', "/win32manifest:$root\src\app.manifest", "/out:$exe",
    '/r:System.dll', '/r:System.Core.dll', '/r:System.Drawing.dll', '/r:System.Windows.Forms.dll', '/r:System.Security.dll', '/r:System.Web.Extensions.dll', '/codepage:65001', "$root\src\*.cs")
if (-not (Test-Path $ico)) {
    # the cat draws its own icon, so the first build is done twice
    & $csc $common; if ($LASTEXITCODE) { throw 'Build gagal' }
    Start-Process $exe -ArgumentList '--icon', "`"$ico`"" -Wait
}
& $csc "/win32icon:$ico" $common; if ($LASTEXITCODE) { throw 'Build gagal' }
Write-Host "OK: $exe ($([math]::Round((Get-Item $exe).Length / 1KB)) KB)"
