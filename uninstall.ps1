# Removes Salah for the current user. Settings stay in %APPDATA%\Salah.
$target = Join-Path $env:LOCALAPPDATA 'Programs\Salah'
Get-Process Salah -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq (Join-Path $target 'Salah.exe') } | Stop-Process -Force
Start-Sleep -Milliseconds 300
Remove-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run' -Name 'Salah' -ErrorAction SilentlyContinue
Remove-Item (Join-Path ([Environment]::GetFolderPath('Programs')) 'Salah.lnk') -ErrorAction SilentlyContinue
if (Test-Path $target) { Remove-Item $target -Recurse -Force }
Write-Host 'Salah removed.'
