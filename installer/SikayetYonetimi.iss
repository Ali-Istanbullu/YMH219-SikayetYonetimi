; ================================================================================
;  Sikayet Yonetimi masaustu uygulamasi (calisan + admin) kurulum betigi (Inno Setup)
;
;  En kolayi: repo kokunden  powershell -ExecutionPolicy Bypass -File installer\kurulum-olustur.ps1
;  Elle:
;    dotnet publish src/SikayetYonetimi.Desktop -c Release -r win-x64 --self-contained false -o publish/SikayetYonetimi
;    ISCC.exe installer\SikayetYonetimi.iss
;  Cikti: installer\Output\SikayetYonetimi-Kurulum-1.0.0.exe
;
;  Gereksinim: .NET 10 Desktop Runtime (x64): yoksa indirilip sessizce kurulur; olmazsa kurulum hata verip durur.
;  Sunucu (API) bu kurulumda YOK: uygulama giris ekraninda sunucu adresini sorar.
;  Kaldirinca: program klasoru silinir; %LocalAppData%\SikayetYonetimi\oturum.dat ("Beni hatirla" anahtari) silinir;
;  ayarlar.json (son sunucu adresi, e-posta) ve logs KALIR (Ali karari 05.12).
;  DevExpress: dagitilacak kurulum GERCEK lisans anahtariyla derlenmeli (deneme anahtariyla "Redistribution prohibited").
; ================================================================================

#define UygulamaAdi "SikayetYonetimi"
#define GorunenAd "Şikayet Yönetimi"
#define UygulamaSurumu "1.0.0"
#define Yayinci "Ali İstanbullu"
#define ExeAdi "SikayetYonetimi.exe"
#define YayinKlasoru "..\publish\SikayetYonetimi"

#define RuntimeUrl "https://aka.ms/dotnet/10.0/windowsdesktop-runtime-win-x64.exe"
#define RuntimeDosyasi "windowsdesktop-runtime-win-x64.exe"

[Setup]
AppId={{223D2D4F-A10D-4AA6-AFAD-282DA27A9549}
AppName={#GorunenAd}
AppVersion={#UygulamaSurumu}
AppPublisher={#Yayinci}
DefaultDirName={autopf}\{#UygulamaAdi}
DefaultGroupName={#GorunenAd}
PrivilegesRequired=admin
; x64 Windows 10/11. Arm64 Windows reddedilir: orada x64 .NET "dotnet\x64" klasorune kurulur, test edilmedi.
ArchitecturesAllowed=x64compatible and not arm64
; .NET 10, Windows 7/8.1 desteklemez: kurulum orada hic baslamaz.
MinVersion=10.0
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=Output
OutputBaseFilename={#UygulamaAdi}-Kurulum-{#UygulamaSurumu}
SetupIconFile=..\assets\sikayetyonetimi.ico
UninstallDisplayIcon={app}\{#ExeAdi}
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
CloseApplications=yes
; Kaldirirken {localappdata}\...\oturum.dat silinir (kullaniciya ait alan). Yonetici olarak calisan kaldirma, kaldirmayi
; baslatan kullanicinin klasorunu gorur (normal durum: kendi hesabinda "Evet" ile yetki veren kullanici). Baska bir
; yonetici hesabinin sifresiyle kaldirilirsa o hesabin klasorune bakar; dosya kalir (zarari yok: sifreli, sunucuda
; 14 gunde gecersizlesir). Bu bilinerek kabul edildi; derleyicinin bu konudaki uyarisi kapatildi.
UsedUserAreasWarning=no

[Languages]
Name: "turkish"; MessagesFile: "compiler:Languages\Turkish.isl"

[Tasks]
Name: "masaustu"; Description: "Masaüstüne kısayol oluştur"; GroupDescription: "Kısayollar:"
Name: "baslatmenusu"; Description: "Başlat menüsüne kısayol oluştur"; GroupDescription: "Kısayollar:"

[Files]
; publish -r win-x64: sadece x64 Windows dosyalari gelir.
Source: "{#YayinKlasoru}\*"; DestDir: "{app}"; Excludes: "*.pdb"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autodesktop}\{#GorunenAd}"; Filename: "{app}\{#ExeAdi}"; Tasks: masaustu
Name: "{group}\{#GorunenAd}"; Filename: "{app}\{#ExeAdi}"; Tasks: baslatmenusu
Name: "{group}\{#GorunenAd} Kaldır"; Filename: "{uninstallexe}"; Tasks: baslatmenusu

[UninstallDelete]
; Program klasoru TAMAMEN silinir.
Type: filesandordirs; Name: "{app}"
; Kayitli oturum (sir) silinir; ayarlar ve loglar bilerek KALIR. {localappdata}: kaldirmayi baslatan Windows kullanicisi.
Type: files; Name: "{localappdata}\{#UygulamaAdi}\oturum.dat"

[Run]
Filename: "{app}\{#ExeAdi}"; Description: "{#GorunenAd} uygulamasını başlat"; Flags: nowait postinstall skipifsilent

[Code]
var
  IndirmeSayfasi: TDownloadWizardPage;   // indirilen dosyalar {tmp}'ye gelir, kurulum bitince silinir

procedure InitializeWizard;
begin
  IndirmeSayfasi := CreateDownloadPage('Gerekli dosyalar indiriliyor',
    'Şikayet Yönetimi için .NET 10 Desktop Runtime indiriliyor, lütfen bekleyin.', nil);
end;

// .NET 10 Desktop Runtime (x64) kurulu mu? Microsoft'un kurdugu klasorde 10.x surumu aranir.
function RuntimeKuruluMu: Boolean;
var
  Bulunan: TFindRec;
begin
  Result := FindFirst(ExpandConstant('{commonpf64}\dotnet\shared\Microsoft.WindowsDesktop.App\10.*'), Bulunan);
  if Result then
    FindClose(Bulunan);
end;

// Indirilen kurulum programini sessizce calistirir. Basarisizsa False ve hata mesaji.
// 0 = basarili, 3010/1641 = basarili ama yeniden baslatma gerekli, 1638 = daha yeni surumu zaten kurulu.
function SessizKur(Dosya, Ad: String; var Hata: String): Boolean;
var
  Sayfa: TOutputMarqueeProgressWizardPage;
  CikisKodu: Integer;
begin
  Result := False;
  Sayfa := CreateOutputMarqueeProgressPage(Ad + ' kuruluyor', 'Bu birkaç dakika sürebilir, lütfen bekleyin.');
  Sayfa.Show;
  try
    Sayfa.Animate;
    if not Exec(ExpandConstant('{tmp}\') + Dosya, '/install /quiet /norestart', '', SW_HIDE, ewWaitUntilTerminated, CikisKodu) then
    begin
      Hata := Ad + ' kurulum programı çalıştırılamadı: ' + SysErrorMessage(CikisKodu);
      Exit;
    end;
    if (CikisKodu <> 0) and (CikisKodu <> 3010) and (CikisKodu <> 1641) and (CikisKodu <> 1638) then
    begin
      Hata := Ad + ' kurulumu başarısız oldu (çıkış kodu ' + IntToStr(CikisKodu) + ').';
      Exit;
    end;
    Result := True;
  finally
    Sayfa.Hide;
  end;
end;

// "Kur" dugmesine basilinca: .NET yoksa indirilir ve kurulur. Hata olursa kurulum ilerlemez.
function NextButtonClick(CurPageID: Integer): Boolean;
var
  Hata: String;
begin
  Result := True;
  if (CurPageID <> wpReady) or RuntimeKuruluMu then
    Exit;

  IndirmeSayfasi.Clear;
  IndirmeSayfasi.Add('{#RuntimeUrl}', '{#RuntimeDosyasi}', '');
  IndirmeSayfasi.Show;
  try
    try
      IndirmeSayfasi.Download;
    except
      if not IndirmeSayfasi.AbortedByUser then
        SuppressibleMsgBox('.NET 10 Desktop Runtime indirilemedi. İnternet bağlantınızı kontrol edip tekrar deneyin.' + #13#10#13#10 +
          AddPeriod(GetExceptionMessage), mbCriticalError, MB_OK, IDOK);
      Result := False;
      Exit;
    end;
  finally
    IndirmeSayfasi.Hide;
  end;

  if not SessizKur('{#RuntimeDosyasi}', '.NET 10 Desktop Runtime', Hata) or not RuntimeKuruluMu then
  begin
    if Hata = '' then Hata := '.NET 10 Desktop Runtime kuruldu görünüyor ama bulunamadı.';
    SuppressibleMsgBox(Hata + #13#10#13#10 + 'Şikayet Yönetimi kurulamadı.', mbCriticalError, MB_OK, IDOK);
    Result := False;
  end;
end;
