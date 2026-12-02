# Installs the Hearthwick launcher on Windows, from PowerShell:
#   irm https://github.com/slimmii/hearthwick-releases/releases/latest/download/install.ps1 | iex
# A file PowerShell downloads has no "mark of the web", so SmartScreen does not stop the unsigned launcher.
# Run it again to update the launcher itself; the launcher keeps the game up to date.
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$base = 'https://github.com/slimmii/hearthwick-releases/releases/latest/download'
$dest = Join-Path $env:LOCALAPPDATA 'Hearthwick Launcher\app'
$zip = Join-Path $env:TEMP 'HearthwickLauncher.zip'

Write-Host 'Downloading the Hearthwick launcher...'
Invoke-WebRequest -UseBasicParsing -Uri "$base/HearthwickLauncher-windows-x86_64.zip" -OutFile $zip
New-Item -ItemType Directory -Force -Path $dest | Out-Null
Expand-Archive -Path $zip -DestinationPath $dest -Force
Remove-Item $zip
$exe = Join-Path $dest 'HearthwickLauncher.exe'

$shell = New-Object -ComObject WScript.Shell
foreach ($dir in @([Environment]::GetFolderPath('Programs'), [Environment]::GetFolderPath('Desktop'))) {
    $link = $shell.CreateShortcut((Join-Path $dir 'Hearthwick.lnk'))
    $link.TargetPath = $exe
    $link.WorkingDirectory = $dest
    $link.Save()
}
Write-Host "Installed in $dest, with a Start menu and desktop shortcut called Hearthwick."
Start-Process $exe
