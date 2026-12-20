# Kullanım: powershell -ExecutionPolicy Bypass -File Docs\SunumKayitlari\KayitYukle.ps1 kat1
# Seçenekler: kat4, kat3, kat2, kat1, kat1_hap
param([Parameter(Mandatory = $true)][string]$Kayit)
$kaynak = Join-Path $PSScriptRoot "$Kayit.json"
if (-not (Test-Path $kaynak)) { Write-Host "Böyle bir kayıt yok: $Kayit. Seçenekler: kat4, kat3, kat2, kat1, kat1_hap"; exit 1 }
$klasor = Join-Path $env:USERPROFILE "AppData\LocalLow\TheDescent\The Descent"
New-Item -ItemType Directory -Force $klasor | Out-Null
$hedef = Join-Path $klasor "save_slot1.json"
if (Test-Path $hedef) { Copy-Item $hedef "$hedef.yedek" -Force; Write-Host "Eski kayıt yedeklendi: save_slot1.json.yedek" }
Copy-Item $kaynak $hedef -Force
Write-Host "Yüklendi: $Kayit. Oyunu açıp 'Devam et'e basın."
