$ErrorActionPreference = 'Stop'
$here = Split-Path -Parent $MyInvocation.MyCommand.Definition
$root = Split-Path -Parent $here
. (Join-Path $here 'windivert.ps1')

$AppName = 'Eclipse Connection'
$Version = '1.0.0'
$ServiceName = 'EclipseConnection'
$UninstallKey = 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\EclipseConnection'
$MinimumNetRelease = 461808

function Write-Step([string]$Text) {
    Write-Host ''
    Write-Host ">> $Text" -ForegroundColor Yellow
}

function Test-Admin {
    $identity = [Security.Principal.WindowsIdentity]::GetCurrent()
    $principal = New-Object Security.Principal.WindowsPrincipal $identity
    return $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
}

function Get-Architecture {
    $value = (Get-ItemProperty -Path 'HKLM:\SYSTEM\CurrentControlSet\Control\Session Manager\Environment' -ErrorAction SilentlyContinue).PROCESSOR_ARCHITECTURE
    if (-not $value) { $value = $env:PROCESSOR_ARCHITECTURE }
    return ([string]$value).ToUpperInvariant()
}

function Get-NetRelease {
    $key = Get-ItemProperty -Path 'HKLM:\SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full' -ErrorAction SilentlyContinue
    if ($key -and $key.Release) { return [int]$key.Release }
    return 0
}

function Install-NetFramework([string]$WorkDir) {
    $file = Join-Path $WorkDir 'ndp48-x86-x64-allos-enu.exe'
    Write-Host '.NET Framework 4.8 indiriliyor (yaklaşık 116 MB)...'
    Save-Download 'https://go.microsoft.com/fwlink/?linkid=2088631' $file
    $signature = Get-AuthenticodeSignature -FilePath $file
    if ($signature.Status -ne 'Valid' -or $signature.SignerCertificate.Subject -notmatch 'O=Microsoft Corporation') {
        Remove-Item -LiteralPath $file -Force
        throw '.NET Framework kurulum dosyasının Microsoft imzası doğrulanamadı.'
    }
    Write-Host '.NET Framework 4.8 kuruluyor, birkaç dakika sürebilir...'
    $process = Start-Process -FilePath $file -ArgumentList '/q', '/norestart' -Wait -PassThru
    Remove-Item -LiteralPath $file -Force -ErrorAction SilentlyContinue
    if ($process.ExitCode -eq 3010 -or $process.ExitCode -eq 1641) { return $true }
    if ($process.ExitCode -ne 0) { throw ".NET Framework kurulumu başarısız oldu (çıkış kodu $($process.ExitCode))." }
    return $false
}

function Copy-Payload([string]$From, [string]$To) {
    if (-not (Test-Path -LiteralPath $From)) { throw "Kurulum dosyası eksik: $From" }
    if ((Test-Path -LiteralPath $To) -and ((Get-Sha256 $From) -eq (Get-Sha256 $To))) { return }
    if ($To -like '*.sys' -and (Test-Path -LiteralPath $To)) {
        $image = (Get-ItemProperty -Path 'HKLM:\SYSTEM\CurrentControlSet\Services\WinDivert' -Name 'ImagePath' -ErrorAction SilentlyContinue).ImagePath
        if ($image -and ([string]$image).EndsWith($To, [StringComparison]::OrdinalIgnoreCase)) { & sc.exe stop WinDivert | Out-Null }
    }
    Copy-Item -LiteralPath $From -Destination $To -Force
}

function New-Shortcut([string]$Path, [string]$Target, [string]$Directory) {
    $shell = New-Object -ComObject WScript.Shell
    try {
        $link = $shell.CreateShortcut($Path)
        $link.TargetPath = $Target
        $link.WorkingDirectory = $Directory
        $link.IconLocation = "$Target,0"
        $link.Description = 'Discord ve seçtiğin programlar için DPI tünelleme'
        $link.Save()
    }
    finally {
        [void][Runtime.InteropServices.Marshal]::ReleaseComObject($shell)
    }
}

if (-not (Test-Admin)) {
    $self = $MyInvocation.MyCommand.Definition
    Start-Process -FilePath 'powershell.exe' -ArgumentList @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', "`"$self`"") -Verb RunAs
    exit 0
}

try {
    $Host.UI.RawUI.WindowTitle = "$AppName Kurulumu"
}
catch {
}

try {
    Write-Host "$AppName $Version kurulumu" -ForegroundColor Cyan
    $work = Join-Path $env:TEMP 'EclipseConnection-setup'
    New-Item -ItemType Directory -Force -Path $work | Out-Null

    Write-Step 'Sistem denetleniyor'
    $arch = Get-Architecture
    if ($arch -eq 'ARM64') { throw 'ARM64 işlemcili Windows desteklenmiyor: WinDivert sürücüsünün ARM64 sürümü yok.' }
    if ($arch -ne 'AMD64' -and $arch -ne 'X86') { throw "Desteklenmeyen işlemci mimarisi: $arch" }
    $archDir = 'x86'
    $sysName = 'WinDivert32.sys'
    if ($arch -eq 'AMD64') {
        $archDir = 'x64'
        $sysName = 'WinDivert64.sys'
    }
    Write-Host "Mimari: $arch"

    Write-Step '.NET Framework denetleniyor'
    $restartNeeded = $false
    if ((Get-NetRelease) -lt $MinimumNetRelease) {
        $restartNeeded = Install-NetFramework $work
        if ((Get-NetRelease) -lt $MinimumNetRelease) { throw '.NET Framework 4.8 kurulamadı. Windows Update üzerinden kurup tekrar deneyin.' }
    }
    Write-Host '.NET Framework hazır.'

    Write-Step 'Uygulama dosyaları hazırlanıyor'
    $payload = Join-Path $root 'bin'
    if (-not (Test-Path -LiteralPath (Join-Path $payload 'EclipseConnection.exe'))) {
        Write-Host 'Hazır derleme bulunamadı, kaynak koddan derleniyor...'
        & (Join-Path $here 'build.ps1')
        $payload = Join-Path $root 'build'
    }
    Save-WinDivertFiles -Directory $payload -Cache $work

    Write-Step 'Çalışan kopyalar durduruluyor'
    $service = Get-Service -Name $ServiceName -ErrorAction SilentlyContinue
    $hadService = $null -ne $service
    if ($hadService -and $service.Status -ne 'Stopped') { Stop-Service -Name $ServiceName -Force }
    Get-Process -Name 'EclipseConnection' -ErrorAction SilentlyContinue | Stop-Process -Force
    Start-Sleep -Milliseconds 800

    Write-Step 'Dosyalar kopyalanıyor'
    $programFiles = $env:ProgramW6432
    if (-not $programFiles) { $programFiles = $env:ProgramFiles }
    $target = Join-Path $programFiles $AppName
    New-Item -ItemType Directory -Force -Path $target | Out-Null
    $exe = Join-Path $target 'EclipseConnection.exe'
    Copy-Payload (Join-Path $payload 'EclipseConnection.exe') $exe
    Copy-Payload (Join-Path $payload "$archDir\WinDivert.dll") (Join-Path $target 'WinDivert.dll')
    Copy-Payload (Join-Path $payload "$archDir\$sysName") (Join-Path $target $sysName)
    Copy-Payload (Join-Path $payload 'WinDivert-LICENSE.txt') (Join-Path $target 'WinDivert-LICENSE.txt')
    Copy-Payload (Join-Path $root 'LICENSE') (Join-Path $target 'LICENSE.txt')
    Write-Host "Konum: $target"

    Write-Step 'Kısayollar ve kaldırma kaydı oluşturuluyor'
    New-Shortcut (Join-Path ([Environment]::GetFolderPath('CommonPrograms')) "$AppName.lnk") $exe $target
    New-Shortcut (Join-Path ([Environment]::GetFolderPath('CommonDesktopDirectory')) "$AppName.lnk") $exe $target
    $size = [int][Math]::Ceiling(((Get-ChildItem -LiteralPath $target -File | Measure-Object -Property Length -Sum).Sum) / 1KB)
    New-Item -Path $UninstallKey -Force | Out-Null
    New-ItemProperty -Path $UninstallKey -Name 'DisplayName' -Value $AppName -PropertyType String -Force | Out-Null
    New-ItemProperty -Path $UninstallKey -Name 'DisplayVersion' -Value $Version -PropertyType String -Force | Out-Null
    New-ItemProperty -Path $UninstallKey -Name 'Publisher' -Value $AppName -PropertyType String -Force | Out-Null
    New-ItemProperty -Path $UninstallKey -Name 'DisplayIcon' -Value "$exe,0" -PropertyType String -Force | Out-Null
    New-ItemProperty -Path $UninstallKey -Name 'InstallLocation' -Value $target -PropertyType String -Force | Out-Null
    New-ItemProperty -Path $UninstallKey -Name 'UninstallString' -Value "`"$exe`" --uninstall" -PropertyType String -Force | Out-Null
    New-ItemProperty -Path $UninstallKey -Name 'QuietUninstallString' -Value "`"$exe`" --uninstall --quiet" -PropertyType String -Force | Out-Null
    New-ItemProperty -Path $UninstallKey -Name 'NoModify' -Value 1 -PropertyType DWord -Force | Out-Null
    New-ItemProperty -Path $UninstallKey -Name 'NoRepair' -Value 1 -PropertyType DWord -Force | Out-Null
    New-ItemProperty -Path $UninstallKey -Name 'EstimatedSize' -Value $size -PropertyType DWord -Force | Out-Null

    if ($hadService) {
        Write-Step 'Windows servisi yeniden başlatılıyor'
        Start-Service -Name $ServiceName
    }

    Write-Host ''
    Write-Host 'Kurulum tamamlandı.' -ForegroundColor Green
    if ($restartNeeded) {
        Write-Host '.NET Framework güncellemesinin tamamlanması için bilgisayarı yeniden başlatın, ardından Eclipse Connection kısayolunu kullanın.' -ForegroundColor Yellow
        exit 2
    }
    Start-Process -FilePath $exe -WorkingDirectory $target
    exit 0
}
catch {
    Write-Host ''
    Write-Host ('Kurulum tamamlanamadı: ' + $_.Exception.Message) -ForegroundColor Red
    exit 1
}
