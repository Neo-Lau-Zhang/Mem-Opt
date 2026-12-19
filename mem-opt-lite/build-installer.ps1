param([string]$ExportDir = '')
$ErrorActionPreference = 'Stop'
$root = if ($PSScriptRoot) { $PSScriptRoot } elseif ($MyInvocation.MyCommand.Path) { Split-Path -Parent $MyInvocation.MyCommand.Path } else { (Get-Location).Path }
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $csc)) { $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
if (-not (Test-Path -LiteralPath $csc)) { throw 'csc.exe (.NET Framework 4.x) was not found.' }

$appExe = Join-Path $root 'MemOptLite.exe'
if (-not (Test-Path -LiteralPath $appExe)) { throw 'MemOptLite.exe not found; run build.ps1 first.' }
$icon = Join-Path $root 'assets\icon\memopt.ico'
if (-not (Test-Path -LiteralPath $icon)) { throw 'assets\icon\memopt.ico not found.' }
$readme = Join-Path $root 'README.md'
$source = Join-Path $root 'installer\MemOptLiteSetup.cs'
$manifest = Join-Path $root 'installer\installer.manifest'
foreach ($f in @($readme, $source, $manifest)) { if (-not (Test-Path -LiteralPath $f)) { throw ('Missing file: ' + $f) } }

$dist = Join-Path $root 'dist'
$payload = Join-Path $dist 'payload'
if (Test-Path -LiteralPath $dist) { Remove-Item -LiteralPath $dist -Recurse -Force }
New-Item -ItemType Directory -Force -Path $payload, (Join-Path $payload 'assets\icon') | Out-Null
Copy-Item -LiteralPath $appExe -Destination (Join-Path $payload 'MemOptLite.exe') -Force
Copy-Item -LiteralPath $readme -Destination (Join-Path $payload 'README.md') -Force
Copy-Item -LiteralPath $icon -Destination (Join-Path $payload 'assets\icon\memopt.ico') -Force
$thanks = Join-Path $root '鸣谢名单.txt'
if (Test-Path -LiteralPath $thanks) {
    Copy-Item -LiteralPath $thanks -Destination (Join-Path $payload '鸣谢名单.txt') -Force
}
Get-ChildItem -LiteralPath $root -Filter 'preview*.png' | ForEach-Object {
    Copy-Item -LiteralPath $_.FullName -Destination (Join-Path $payload $_.Name) -Force
}

$zip = Join-Path $dist 'MemOptLiteSetup.zip'
Add-Type -AssemblyName System.IO.Compression.FileSystem
[System.IO.Compression.ZipFile]::CreateFromDirectory($payload, $zip, [System.IO.Compression.CompressionLevel]::Optimal, $false)

$outExe = Join-Path $root 'MemOptLiteSetup.exe'
foreach ($p in @(Get-Process -Name 'MemOptLiteSetup' -ErrorAction SilentlyContinue)) {
    $path = $null
    try { $path = $p.MainModule.FileName } catch { }
    if ($path -and [string]::Equals($path, $outExe, [StringComparison]::OrdinalIgnoreCase)) {
        try { $p.Kill(); $p.WaitForExit(3000) | Out-Null } catch { }
    }
}

$cscArgs = @(
    '/nologo', '/codepage:65001', '/target:winexe', '/optimize+',
    ('/out:' + $outExe),
    ('/win32manifest:' + $manifest),
    ('/win32icon:' + $icon),
    ('/resource:' + $zip + ',MemOptLiteSetup.payload.zip'),
    '/r:System.dll', '/r:System.Core.dll', '/r:System.Windows.Forms.dll', '/r:System.Drawing.dll',
    '/r:System.IO.Compression.dll', '/r:System.IO.Compression.FileSystem.dll',
    $source
)
& $csc $cscArgs
if ($LASTEXITCODE -ne 0) { throw ('Installer compile failed with exit code ' + $LASTEXITCODE) }
if (-not (Test-Path -LiteralPath $outExe)) { throw 'MemOptLiteSetup.exe was not produced.' }
Write-Host ('Built: ' + $outExe + ' (' + (Get-Item -LiteralPath $outExe).Length + ' bytes)')
if ($ExportDir) {
    if (-not (Test-Path -LiteralPath $ExportDir)) { New-Item -ItemType Directory -Force -Path $ExportDir | Out-Null }
    $target = Join-Path $ExportDir 'MemOptLiteSetup.exe'
    Copy-Item -LiteralPath $outExe -Destination $target -Force
    Write-Host ('Copied: ' + $target)
}
