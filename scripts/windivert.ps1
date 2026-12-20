$WinDivertUrl = 'https://github.com/basil00/WinDivert/releases/download/v2.2.2/WinDivert-2.2.2-A.zip'
$WinDivertZipHash = '63CB41763BB4B20F600B6DE04E991A9C2BE73279E317D4D82F237B150C5F3F15'

$WinDivertFiles = [ordered]@{
    'x64\WinDivert.dll'     = 'C1E060EE19444A259B2162F8AF0F3FE8C4428A1C6F694DCE20DE194AC8D7D9A2'
    'x64\WinDivert64.sys'   = '8DA085332782708D8767BCACE5327A6EC7283C17CFB85E40B03CD2323A90DDC2'
    'x86\WinDivert.dll'     = 'A321649090C21AAA7529CE5D019D242B1D5F2A2AFF04BC3224DB409641604A83'
    'x86\WinDivert32.sys'   = '2F43F4251BE4D72DD56C91BF6CCE475D379EB9BA6C4DDA2BE3022EA633D5E807'
    'WinDivert-LICENSE.txt' = '14A0CB5214D536E4FDAE6AA3F5696F981EEDA106CD026E9794BBA489EE79D628'
}

$WinDivertEntries = @{
    'x64\WinDivert.dll'     = 'WinDivert-2.2.2-A/x64/WinDivert.dll'
    'x64\WinDivert64.sys'   = 'WinDivert-2.2.2-A/x64/WinDivert64.sys'
    'x86\WinDivert.dll'     = 'WinDivert-2.2.2-A/x86/WinDivert.dll'
    'x86\WinDivert32.sys'   = 'WinDivert-2.2.2-A/x86/WinDivert32.sys'
    'WinDivert-LICENSE.txt' = 'WinDivert-2.2.2-A/LICENSE'
}

function Get-Sha256([string]$Path) {
    $sha = [Security.Cryptography.SHA256]::Create()
    $stream = [IO.File]::OpenRead($Path)
    try {
        return ([BitConverter]::ToString($sha.ComputeHash($stream))).Replace('-', '')
    }
    finally {
        $stream.Dispose()
        $sha.Dispose()
    }
}

function Enable-ModernTls {
    $current = [Net.ServicePointManager]::SecurityProtocol
    [Net.ServicePointManager]::SecurityProtocol = $current -bor [Net.SecurityProtocolType]::Tls12
}

function Save-Download([string]$Url, [string]$Path) {
    Enable-ModernTls
    $client = New-Object Net.WebClient
    $client.Headers.Add('User-Agent', 'EclipseConnection-Setup')
    try {
        $client.DownloadFile($Url, $Path)
    }
    finally {
        $client.Dispose()
    }
}

function Test-WinDivertFiles([string]$Directory) {
    foreach ($name in $WinDivertFiles.Keys) {
        $path = Join-Path $Directory $name
        if (-not (Test-Path -LiteralPath $path)) { return $false }
        if ((Get-Sha256 $path) -ne $WinDivertFiles[$name]) { return $false }
    }
    return $true
}

function Save-WinDivertFiles([string]$Directory, [string]$Cache) {
    if (Test-WinDivertFiles $Directory) { return }
    New-Item -ItemType Directory -Force -Path $Cache | Out-Null
    $zip = Join-Path $Cache 'WinDivert-2.2.2-A.zip'
    $valid = (Test-Path -LiteralPath $zip) -and ((Get-Sha256 $zip) -eq $WinDivertZipHash)
    if (-not $valid) {
        Write-Host 'WinDivert 2.2.2 indiriliyor...'
        Save-Download $WinDivertUrl $zip
        if ((Get-Sha256 $zip) -ne $WinDivertZipHash) {
            Remove-Item -LiteralPath $zip -Force
            throw 'WinDivert arşivinin SHA-256 özeti beklenen değerle eşleşmiyor. Dosya silindi, kurulum durduruldu.'
        }
    }
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $archive = [IO.Compression.ZipFile]::OpenRead($zip)
    try {
        foreach ($name in $WinDivertFiles.Keys) {
            $entry = $archive.GetEntry($WinDivertEntries[$name])
            if ($null -eq $entry) { throw "WinDivert arşivinde $name bulunamadı." }
            $target = Join-Path $Directory $name
            New-Item -ItemType Directory -Force -Path (Split-Path -Parent $target) | Out-Null
            [IO.Compression.ZipFileExtensions]::ExtractToFile($entry, $target, $true)
            if ((Get-Sha256 $target) -ne $WinDivertFiles[$name]) {
                Remove-Item -LiteralPath $target -Force
                throw "$name dosyasının SHA-256 özeti beklenen değerle eşleşmiyor."
            }
        }
    }
    finally {
        $archive.Dispose()
    }
    Write-Host 'WinDivert dosyaları doğrulandı.'
}
