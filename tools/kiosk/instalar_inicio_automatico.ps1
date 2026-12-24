# Hace que el kiosco se abra solo al iniciar sesión en el mini PC.
# Uso (PowerShell, en la carpeta donde está CentroInnovacion.exe):
#   powershell -ExecutionPolicy Bypass -File .\instalar_inicio_automatico.ps1
param([string]$Exe = (Join-Path (Get-Location) "CentroInnovacion.exe"))
if (-not (Test-Path $Exe)) { Write-Error "No se encontró $Exe"; exit 1 }
$startup = [Environment]::GetFolderPath("Startup")
$lnk = Join-Path $startup "Centro de Innovación Coquimbo.lnk"
$shell = New-Object -ComObject WScript.Shell
$s = $shell.CreateShortcut($lnk)
$s.TargetPath = (Resolve-Path $Exe).Path
$s.WorkingDirectory = Split-Path (Resolve-Path $Exe).Path
$s.Save()
Write-Host "Listo: el kiosco se abrirá al iniciar sesión. Acceso directo: $lnk"
