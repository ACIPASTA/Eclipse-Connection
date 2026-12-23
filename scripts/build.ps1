param(
    [switch]$Package
)

$ErrorActionPreference = 'Stop'
$here = Split-Path -Parent $MyInvocation.MyCommand.Definition
$root = Split-Path -Parent $here
. (Join-Path $here 'lang.ps1')
. (Join-Path $here 'windivert.ps1')

$version = '1.2.1'
$out = Join-Path $root 'build'
New-Item -ItemType Directory -Force -Path $out | Out-Null

$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $csc)) { $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
if (-not (Test-Path -LiteralPath $csc)) { throw (Get-Text 'build.nocsc') }

$sources = @(Get-ChildItem -Path (Join-Path $root 'src') -Filter '*.cs' -Recurse | Sort-Object FullName | ForEach-Object { $_.FullName })
$exe = Join-Path $out 'EclipseConnection.exe'
$icon = Join-Path $root 'assets\eclipse.ico'
$manifest = Join-Path $root 'src\app.manifest'

$arguments = @(
    '/nologo',
    '/target:winexe',
    '/platform:anycpu',
    '/optimize+',
    '/langversion:5',
    '/codepage:65001',
    '/warn:4',
    "/out:$exe",
    "/win32icon:$icon",
    "/win32manifest:$manifest",
    "/resource:$icon,EclipseConnection.eclipse.ico",
    '/r:System.dll',
    '/r:System.Core.dll',
    '/r:System.Drawing.dll',
    '/r:System.Windows.Forms.dll',
    '/r:System.ServiceProcess.dll'
) + $sources

Write-Host (Get-Text 'build.start' @($version))
& $csc @arguments
if ($LASTEXITCODE -ne 0) { throw (Get-Text 'build.failed' @($LASTEXITCODE)) }

Save-WinDivertFiles -Directory $out -Cache (Join-Path $out 'cache')
Copy-Item -LiteralPath (Join-Path $root 'LICENSE') -Destination (Join-Path $out 'LICENSE.txt') -Force
Write-Host (Get-Text 'build.ready' @($exe))

if ($Package) {
    $dist = Join-Path $root 'dist'
    $name = "EclipseConnection-$version"
    $stage = Join-Path $dist $name
    $zip = Join-Path $dist "$name.zip"
    if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }
    if (Test-Path -LiteralPath $zip) { Remove-Item -LiteralPath $zip -Force }
    $bin = Join-Path $stage 'bin'
    $scripts = Join-Path $stage 'scripts'
    New-Item -ItemType Directory -Force -Path $bin, $scripts | Out-Null
    Copy-Item -LiteralPath $exe -Destination $bin
    foreach ($file in $WinDivertFiles.Keys) {
        $target = Join-Path $bin $file
        New-Item -ItemType Directory -Force -Path (Split-Path -Parent $target) | Out-Null
        Copy-Item -LiteralPath (Join-Path $out $file) -Destination $target
    }
    foreach ($file in @('Kur.bat', 'Kaldir.bat', 'README.md', 'README.tr.md', 'README.es.md', 'LICENSE')) {
        Copy-Item -LiteralPath (Join-Path $root $file) -Destination $stage
    }
    foreach ($file in @('install.ps1', 'lang.ps1', 'windivert.ps1')) {
        Copy-Item -LiteralPath (Join-Path $here $file) -Destination $scripts
    }
    Add-Type -AssemblyName System.IO.Compression
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $archive = [IO.Compression.ZipFile]::Open($zip, [IO.Compression.ZipArchiveMode]::Create)
    try {
        foreach ($item in Get-ChildItem -LiteralPath $stage -Recurse -File) {
            $entry = $name + '/' + $item.FullName.Substring($stage.Length + 1).Replace('\', '/')
            [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $item.FullName, $entry, [IO.Compression.CompressionLevel]::Optimal)
        }
    }
    finally {
        $archive.Dispose()
    }
    Write-Host (Get-Text 'build.package' @($zip))
    Write-Host ('SHA-256: ' + (Get-Sha256 $zip))
}
