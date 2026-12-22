# Installs Salah for the current user (no admin needed): copies the exe, adds a Start menu shortcut, starts it.
# The first install also turns on "start with Windows"; later installs keep whatever you chose in the app.
$ErrorActionPreference = 'Stop'
$source = Join-Path $PSScriptRoot 'dist\Salah.exe'
if (-not (Test-Path $source)) { & (Join-Path $PSScriptRoot 'build.ps1') }
$target = Join-Path $env:LOCALAPPDATA 'Programs\Salah'
$exe = Join-Path $target 'Salah.exe'
$first = -not (Test-Path $exe)

Get-Process Salah -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $exe } | Stop-Process -Force
Start-Sleep -Milliseconds 300
New-Item -ItemType Directory -Force $target | Out-Null
Copy-Item $source $exe -Force

$sc = (New-Object -ComObject WScript.Shell).CreateShortcut((Join-Path ([Environment]::GetFolderPath('Programs')) 'Salah.lnk'))
$sc.TargetPath = $exe
$sc.WorkingDirectory = $target
$sc.Save()
if ($first) { Set-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run' -Name 'Salah' -Value "`"$exe`" --hidden" }
Start-Process $exe
Write-Host "Salah is installed and running: $exe"
