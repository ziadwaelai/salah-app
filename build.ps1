# Builds dist\Salah.exe with the C# compiler that ships with Windows (.NET Framework 4). Nothing to install.
# -Test also builds dist\Tests.exe.
param([switch]$Test)
$ErrorActionPreference = 'Stop'
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$out = Join-Path $PSScriptRoot 'dist'
New-Item -ItemType Directory -Force $out | Out-Null
$src = Get-ChildItem (Join-Path $PSScriptRoot 'src') -Filter *.cs | ForEach-Object { $_.FullName }
$flags = '/nologo', '/codepage:65001', '/optimize+', '/platform:anycpu', '/r:System.dll', '/r:System.Core.dll', '/r:System.Drawing.dll', '/r:System.Windows.Forms.dll'

& $csc $flags /target:winexe "/out:$out\Salah.exe" "/win32icon:$PSScriptRoot\assets\salah.ico" $src
if ($LASTEXITCODE) { throw 'Build failed' }
if ($Test) {
    & $csc $flags /target:exe /main:Salah.Tests "/out:$out\Tests.exe" $src (Join-Path $PSScriptRoot 'test\Tests.cs')
    if ($LASTEXITCODE) { throw 'Test build failed' }
}
Write-Host "Built $out\Salah.exe"
