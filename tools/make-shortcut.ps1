# Puts a "Kid Notepad" shortcut (with the bear icon) on your desktop.
# Run:  powershell -ExecutionPolicy Bypass -File tools\make-shortcut.ps1
$root = Split-Path -Parent $PSScriptRoot
$exe = Join-Path $root 'KidNotepad.exe'
$desktop = [Environment]::GetFolderPath('Desktop')
$link = (New-Object -ComObject WScript.Shell).CreateShortcut((Join-Path $desktop 'Kid Notepad.lnk'))
$link.TargetPath = $exe
$link.WorkingDirectory = $root
$link.IconLocation = "$exe,0"
$link.Description = 'Kid Notepad - exit with Esc pressed 3 times'
$link.Save()
"Shortcut created: " + (Join-Path $desktop 'Kid Notepad.lnk')
