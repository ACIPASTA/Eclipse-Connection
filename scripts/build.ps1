param(
    [switch]$Package
)

$ErrorActionPreference = 'Stop'
$here = Split-Path -Parent $MyInvocation.MyCommand.Definition
$root = Split-Path -Parent $here
. (Join-Path $here 'lang.ps1')
. (Join-Path $here 'windivert.ps1')

$source = [IO.File]::ReadAllText((Join-Path $root 'src\Version.cs'))
$version = [regex]::Match($source, 'Version = "(\d+\.\d+\.\d+)"').Groups[1].Value
if (-not $version) { throw (Get-Text 'build.noversion') }
$out = Join-Path $root 'build'
$payload = Join-Path $out 'payload'
New-Item -ItemType Directory -Force -Path $out | Out-Null

$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $csc)) { $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
if (-not (Test-Path -LiteralPath $csc)) { throw (Get-Text 'build.nocsc') }

$icon = Join-Path $root 'assets\eclipse.ico'
$manifest = Join-Path $root 'src\app.manifest'

function Get-Sources([string[]]$Names) {
    return @($Names | ForEach-Object { Join-Path $root $_ })
}

function Invoke-Compiler([string]$Target, [string[]]$Sources, [string[]]$Extra) {
    $arguments = @(
        '/nologo',
        '/target:winexe',
        '/platform:anycpu',
        '/optimize+',
        '/langversion:5',
        '/codepage:65001',
        '/warn:4',
        "/out:$Target",
        "/win32icon:$icon",
        "/win32manifest:$manifest",
        "/resource:$icon,EclipseConnection.eclipse.ico",
        '/r:System.dll',
        '/r:System.Core.dll',
        '/r:System.Drawing.dll',
        '/r:System.Windows.Forms.dll',
        '/r:System.ServiceProcess.dll'
    ) + $Extra + $Sources
    & $csc @arguments
    if ($LASTEXITCODE -ne 0) { throw (Get-Text 'build.failed' @($LASTEXITCODE)) }
}

function Compress-File([string]$From, [string]$To) {
    $data = [IO.File]::ReadAllBytes($From)
    $stream = [IO.File]::Create($To)
    try {
        $zip = New-Object IO.Compression.GZipStream($stream, [IO.Compression.CompressionLevel]::Optimal)
        $zip.Write($data, 0, $data.Length)
        $zip.Dispose()
    }
    finally {
        $stream.Dispose()
    }
}

Write-Host (Get-Text 'build.start' @($version))
$app = Join-Path $out 'EclipseConnection.exe'
$remover = Join-Path $out 'Uninstaller.exe'
$setup = Join-Path $out 'EclipseConnection-Setup.exe'
$all = @(Get-ChildItem -Path (Join-Path $root 'src') -Filter '*.cs' -Recurse | Sort-Object FullName | ForEach-Object { $_.FullName })
Invoke-Compiler $app $all @()

$shared = Get-Sources @('src\Version.cs', 'src\LangCore.cs', 'src\Native.cs', 'src\Paths.cs', 'src\Log.cs', 'src\SystemTools.cs', 'src\IconArt.cs', 'src\Ui\Theme.cs', 'src\Ui\Controls.cs',
    'setup\Texts.cs', 'setup\Place.cs', 'setup\FileSwap.cs', 'setup\SystemCalls.cs', 'setup\Machine.cs', 'setup\StageForm.cs', 'setup\Payload.cs')
Invoke-Compiler $remover ($shared + (Get-Sources @('setup\AssemblyRemove.cs', 'setup\Cleaner.cs', 'setup\RemoveProgram.cs'))) @()

Save-WinDivertFiles -Directory $out -Cache (Join-Path $out 'cache')
$license = Join-Path $out 'LICENSE.txt'
Copy-Item -LiteralPath (Join-Path $root 'LICENSE') -Destination $license -Force

$items = @(
    @('any', 'EclipseConnection.exe', $app),
    @('any', 'Uninstaller.exe', $remover),
    @('any', 'LICENSE.txt', $license),
    @('any', 'WinDivert-LICENSE.txt', (Join-Path $out 'WinDivert-LICENSE.txt')),
    @('x64', 'WinDivert.dll', (Join-Path $out 'x64\WinDivert.dll')),
    @('x64', 'WinDivert64.sys', (Join-Path $out 'x64\WinDivert64.sys')),
    @('x86', 'WinDivert.dll', (Join-Path $out 'x86\WinDivert.dll')),
    @('x86', 'WinDivert32.sys', (Join-Path $out 'x86\WinDivert32.sys'))
)
if (Test-Path -LiteralPath $payload) { Remove-Item -LiteralPath $payload -Recurse -Force }
New-Item -ItemType Directory -Force -Path $payload | Out-Null
$list = @()
$resources = @()
foreach ($item in $items) {
    $name = "$($item[0])-$($item[1]).gz"
    $file = Join-Path $payload $name
    Compress-File $item[2] $file
    $list += "$($item[0])|$($item[1])|$name|$(Get-Sha256 $item[2])"
    $resources += "/resource:$file,$name"
}
$index = Join-Path $payload 'payload.list'
[IO.File]::WriteAllText($index, ($list -join "`n"), (New-Object Text.UTF8Encoding($false)))
$resources += "/resource:$index,payload.list"
Invoke-Compiler $setup ($shared + (Get-Sources @('setup\AssemblySetup.cs', 'setup\Platform.cs', 'setup\Installer.cs', 'setup\SetupProgram.cs'))) $resources
Write-Host (Get-Text 'build.ready' @($setup))

if ($Package) {
    $dist = Join-Path $root 'dist'
    New-Item -ItemType Directory -Force -Path $dist | Out-Null
    $final = Join-Path $dist "EclipseConnection-Setup-$version.exe"
    Copy-Item -LiteralPath $setup -Destination $final -Force
    Write-Host (Get-Text 'build.package' @($final))
    Write-Host ('SHA-256: ' + (Get-Sha256 $final))
}