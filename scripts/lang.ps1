$SetupLanguage = 'en'
try {
    $two = [Globalization.CultureInfo]::CurrentUICulture.TwoLetterISOLanguageName
    if ($two -eq 'tr' -or $two -eq 'es') { $SetupLanguage = $two }
}
catch {
}

$SetupText = @{
    'title'           = @{ en = '{0} Setup'; tr = '{0} Kurulumu'; es = 'Instalación de {0}' }
    'header'          = @{ en = '{0} {1} setup'; tr = '{0} {1} kurulumu'; es = 'Instalación de {0} {1}' }
    'step.system'     = @{ en = 'Checking the system'; tr = 'Sistem denetleniyor'; es = 'Comprobando el sistema' }
    'arch.arm64'      = @{ en = 'Windows on ARM64 is not supported: WinDivert has no ARM64 driver.'; tr = 'ARM64 işlemcili Windows desteklenmiyor: WinDivert sürücüsünün ARM64 sürümü yok.'; es = 'Windows en ARM64 no es compatible: WinDivert no tiene controlador para ARM64.' }
    'arch.bad'        = @{ en = 'Unsupported processor architecture: {0}'; tr = 'Desteklenmeyen işlemci mimarisi: {0}'; es = 'Arquitectura de procesador no compatible: {0}' }
    'arch'            = @{ en = 'Architecture: {0}'; tr = 'Mimari: {0}'; es = 'Arquitectura: {0}' }
    'step.net'        = @{ en = 'Checking .NET Framework'; tr = '.NET Framework denetleniyor'; es = 'Comprobando .NET Framework' }
    'net.download'    = @{ en = 'Downloading .NET Framework 4.8 (about 116 MB)...'; tr = '.NET Framework 4.8 indiriliyor (yaklaşık 116 MB)...'; es = 'Descargando .NET Framework 4.8 (unos 116 MB)...' }
    'net.badsig'      = @{ en = 'The Microsoft signature of the .NET Framework installer could not be verified.'; tr = '.NET Framework kurulum dosyasının Microsoft imzası doğrulanamadı.'; es = 'No se pudo verificar la firma de Microsoft del instalador de .NET Framework.' }
    'net.installing'  = @{ en = 'Installing .NET Framework 4.8, this may take a few minutes...'; tr = '.NET Framework 4.8 kuruluyor, birkaç dakika sürebilir...'; es = 'Instalando .NET Framework 4.8; puede tardar unos minutos...' }
    'net.failed'      = @{ en = '.NET Framework setup failed (exit code {0}).'; tr = '.NET Framework kurulumu başarısız oldu (çıkış kodu {0}).'; es = 'La instalación de .NET Framework falló (código de salida {0}).' }
    'net.missing'     = @{ en = '.NET Framework 4.8 could not be installed. Install it through Windows Update and try again.'; tr = '.NET Framework 4.8 kurulamadı. Windows Update üzerinden kurup tekrar deneyin.'; es = 'No se pudo instalar .NET Framework 4.8. Instálelo desde Windows Update e inténtelo de nuevo.' }
    'net.ready'       = @{ en = '.NET Framework is ready.'; tr = '.NET Framework hazır.'; es = '.NET Framework está listo.' }
    'step.files'      = @{ en = 'Preparing application files'; tr = 'Uygulama dosyaları hazırlanıyor'; es = 'Preparando los archivos de la aplicación' }
    'build.source'    = @{ en = 'No prebuilt binary found, building from source...'; tr = 'Hazır derleme bulunamadı, kaynak koddan derleniyor...'; es = 'No se encontró un binario compilado; compilando desde el código fuente...' }
    'payload.missing' = @{ en = 'Setup file missing: {0}'; tr = 'Kurulum dosyası eksik: {0}'; es = 'Falta un archivo de instalación: {0}' }
    'step.stop'       = @{ en = 'Stopping running copies'; tr = 'Çalışan kopyalar durduruluyor'; es = 'Deteniendo las copias en ejecución' }
    'step.copy'       = @{ en = 'Copying files'; tr = 'Dosyalar kopyalanıyor'; es = 'Copiando archivos' }
    'location'        = @{ en = 'Location: {0}'; tr = 'Konum: {0}'; es = 'Ubicación: {0}' }
    'step.shortcuts'  = @{ en = 'Creating shortcuts and the uninstall entry'; tr = 'Kısayollar ve kaldırma kaydı oluşturuluyor'; es = 'Creando accesos directos y la entrada de desinstalación' }
    'shortcut.desc'   = @{ en = 'DPI tunneling for Discord and the programs you choose'; tr = 'Discord ve seçtiğin programlar için DPI tünelleme'; es = 'Túnel DPI para Discord y los programas que elija' }
    'step.service'    = @{ en = 'Restarting the Windows service'; tr = 'Windows servisi yeniden başlatılıyor'; es = 'Reiniciando el servicio de Windows' }
    'done'            = @{ en = 'Setup complete.'; tr = 'Kurulum tamamlandı.'; es = 'Instalación completada.' }
    'restart'         = @{ en = 'Restart the computer to finish the .NET Framework update, then use the Eclipse Connection shortcut.'; tr = '.NET Framework güncellemesinin tamamlanması için bilgisayarı yeniden başlatın, ardından Eclipse Connection kısayolunu kullanın.'; es = 'Reinicie el equipo para terminar la actualización de .NET Framework y luego use el acceso directo de Eclipse Connection.' }
    'failed'          = @{ en = 'Setup could not be completed: {0}'; tr = 'Kurulum tamamlanamadı: {0}'; es = 'No se pudo completar la instalación: {0}' }
    'wd.download'     = @{ en = 'Downloading WinDivert 2.2.2...'; tr = 'WinDivert 2.2.2 indiriliyor...'; es = 'Descargando WinDivert 2.2.2...' }
    'wd.badzip'       = @{ en = 'The SHA-256 hash of the WinDivert archive does not match. The file was deleted and setup stopped.'; tr = 'WinDivert arşivinin SHA-256 özeti beklenen değerle eşleşmiyor. Dosya silindi, kurulum durduruldu.'; es = 'El hash SHA-256 del archivo de WinDivert no coincide. Se eliminó el archivo y se detuvo la instalación.' }
    'wd.noentry'      = @{ en = '{0} was not found in the WinDivert archive.'; tr = 'WinDivert arşivinde {0} bulunamadı.'; es = 'No se encontró {0} en el archivo de WinDivert.' }
    'wd.badhash'      = @{ en = 'The SHA-256 hash of {0} does not match the expected value.'; tr = '{0} dosyasının SHA-256 özeti beklenen değerle eşleşmiyor.'; es = 'El hash SHA-256 de {0} no coincide con el valor esperado.' }
    'wd.ok'           = @{ en = 'WinDivert files verified.'; tr = 'WinDivert dosyaları doğrulandı.'; es = 'Archivos de WinDivert verificados.' }
    'build.nocsc'     = @{ en = 'The .NET Framework 4 compiler (csc.exe) was not found. Install .NET Framework 4.8 first.'; tr = '.NET Framework 4 derleyicisi (csc.exe) bulunamadı. Önce .NET Framework 4.8 kurun.'; es = 'No se encontró el compilador de .NET Framework 4 (csc.exe). Instale primero .NET Framework 4.8.' }
    'build.start'     = @{ en = 'Building Eclipse Connection {0}...'; tr = 'Eclipse Connection {0} derleniyor...'; es = 'Compilando Eclipse Connection {0}...' }
    'build.failed'    = @{ en = 'Build failed (exit code {0}).'; tr = 'Derleme başarısız oldu (çıkış kodu {0}).'; es = 'La compilación falló (código de salida {0}).' }
    'build.ready'     = @{ en = 'Ready: {0}'; tr = 'Hazır: {0}'; es = 'Listo: {0}' }
    'build.package'   = @{ en = 'Package: {0}'; tr = 'Paket: {0}'; es = 'Paquete: {0}' }
}

function Get-Text([string]$Key, [object[]]$Values) {
    $entry = $SetupText[$Key]
    if ($null -eq $entry) { return $Key }
    $text = $entry[$SetupLanguage]
    if (-not $text) { $text = $entry['en'] }
    if ($Values -and $Values.Count -gt 0) { return [string]::Format([Globalization.CultureInfo]::InvariantCulture, $text, $Values) }
    return $text
}
