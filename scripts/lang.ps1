$SetupLanguage = 'en'
try {
    $two = [Globalization.CultureInfo]::CurrentUICulture.TwoLetterISOLanguageName
    if ($two -eq 'tr' -or $two -eq 'es') { $SetupLanguage = $two }
}
catch {
}

$SetupText = @{
    'wd.download'     = @{ en = 'Downloading WinDivert 2.2.2...'; tr = 'WinDivert 2.2.2 indiriliyor...'; es = 'Descargando WinDivert 2.2.2...' }
    'wd.badzip'       = @{ en = 'The SHA-256 hash of the WinDivert archive does not match. The file was deleted and setup stopped.'; tr = 'WinDivert arşivinin SHA-256 özeti beklenen değerle eşleşmiyor. Dosya silindi, kurulum durduruldu.'; es = 'El hash SHA-256 del archivo de WinDivert no coincide. Se eliminó el archivo y se detuvo la instalación.' }
    'wd.noentry'      = @{ en = '{0} was not found in the WinDivert archive.'; tr = 'WinDivert arşivinde {0} bulunamadı.'; es = 'No se encontró {0} en el archivo de WinDivert.' }
    'wd.badhash'      = @{ en = 'The SHA-256 hash of {0} does not match the expected value.'; tr = '{0} dosyasının SHA-256 özeti beklenen değerle eşleşmiyor.'; es = 'El hash SHA-256 de {0} no coincide con el valor esperado.' }
    'wd.ok'           = @{ en = 'WinDivert files verified.'; tr = 'WinDivert dosyaları doğrulandı.'; es = 'Archivos de WinDivert verificados.' }
    'build.noversion' = @{ en = 'The version number could not be read from src\Version.cs.'; tr = 'Sürüm numarası src\Version.cs dosyasından okunamadı.'; es = 'No se pudo leer el número de versión en src\Version.cs.' }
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
