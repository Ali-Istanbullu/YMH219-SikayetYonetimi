# ================================================================================
#  Masaustu kurulum dosyasini olusturur (repo kokunden calistirilir):
#    installer\Output\SikayetYonetimi-Kurulum-<surum>.exe
#  Kullanim:
#    powershell -ExecutionPolicy Bypass -File installer\kurulum-olustur.ps1
#  DevExpress deneme anahtariyla derlenirse (DX1000 uyarisi) durur: deneme surumu dagitilamaz.
#  Sadece kendi bilgisayarinda denemek icin: -DenemeLisansiylaDevam
# ================================================================================
param(
    [string]$Iscc = "",
    [switch]$DenemeLisansiylaDevam
)
$ErrorActionPreference = "Stop"

if (-not $Iscc) {
    $aday = @("$env:USERPROFILE\Desktop\Inno Setup 7\ISCC.exe") +
        (Get-ChildItem "C:\Program Files*\Inno Setup*\ISCC.exe" -ErrorAction SilentlyContinue | ForEach-Object FullName)
    $Iscc = $aday | Where-Object { $_ -and (Test-Path $_) } | Select-Object -First 1
    if (-not $Iscc) { throw "ISCC.exe bulunamadi. -Iscc ile yolunu verin." }
}

Write-Host "== Sikayet Yonetimi yayinlaniyor" -ForegroundColor Cyan
if (Test-Path publish\SikayetYonetimi) { Remove-Item publish\SikayetYonetimi -Recurse -Force }
# Windows PowerShell 5.1: "Stop" iken dotnet'in stderr satiri hata sayilir; yayin sirasinda "Continue", sonuc cikis kodundan.
$ErrorActionPreference = "Continue"
$cikti = dotnet publish src/SikayetYonetimi.Desktop -c Release -r win-x64 --self-contained false -o publish/SikayetYonetimi 2>&1 | ForEach-Object { "$_" }
$ErrorActionPreference = "Stop"
$cikti | Write-Host
if ($LASTEXITCODE -ne 0) { throw "dotnet publish basarisiz" }
if (($cikti -match "DX1000") -and -not $DenemeLisansiylaDevam) {
    throw "DevExpress DENEME anahtariyla derlendi (DX1000): bu kurulum dagitilamaz. Gercek lisans anahtarini %AppData%\DevExpress\DevExpress_License.txt'e koyun (devexpress.com/DX1001) ya da sadece deneme icin -DenemeLisansiylaDevam."
}

Write-Host "== Kurulum derleniyor" -ForegroundColor Cyan
& $Iscc "installer\SikayetYonetimi.iss"
if ($LASTEXITCODE -ne 0) { throw "Inno Setup derlemesi basarisiz" }

Get-ChildItem installer\Output\*.exe | ForEach-Object { "{0}  {1:N1} MB" -f $_.Name, ($_.Length / 1MB) }
