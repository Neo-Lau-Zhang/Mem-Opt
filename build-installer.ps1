param(
    [string]$ExportDir = ''
)
$ErrorActionPreference = 'Stop'
$root = if ($PSScriptRoot) { $PSScriptRoot } elseif ($MyInvocation.MyCommand.Path) { Split-Path -Parent $MyInvocation.MyCommand.Path } else { (Get-Location).Path }
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $csc)) { $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
if (-not (Test-Path -LiteralPath $csc)) { throw '找不到 .NET Framework 4.x 的 csc.exe。' }

$appExe = Join-Path $root 'MemOpt.exe'
if (-not (Test-Path -LiteralPath $appExe)) { throw '找不到 MemOpt.exe，请先运行 build.ps1。' }
$icon = Join-Path $root 'assets\icon\memopt.ico'
if (-not (Test-Path -LiteralPath $icon)) { throw '找不到 assets\icon\memopt.ico，请先运行 tools\build_icon.py。' }
$readme = Join-Path $root 'README.md'
$source = Join-Path $root 'installer\MemOptSetup.cs'
$manifest = Join-Path $root 'installer\installer.manifest'
foreach ($f in @($readme, $source, $manifest)) {
    if (-not (Test-Path -LiteralPath $f)) { throw ("缺少文件：" + $f) }
}

$dist = Join-Path $root 'dist'
$payload = Join-Path $dist 'payload'
if (Test-Path -LiteralPath $dist) { Remove-Item -LiteralPath $dist -Recurse -Force }
New-Item -ItemType Directory -Force -Path $payload, (Join-Path $payload 'assets\icon') | Out-Null
Copy-Item -LiteralPath $appExe -Destination (Join-Path $payload 'MemOpt.exe') -Force
Copy-Item -LiteralPath $readme -Destination (Join-Path $payload 'README.md') -Force
Copy-Item -LiteralPath $icon -Destination (Join-Path $payload 'assets\icon\memopt.ico') -Force
$thanks = Join-Path $root '鸣谢名单.txt'
if (Test-Path -LiteralPath $thanks) {
    Copy-Item -LiteralPath $thanks -Destination (Join-Path $payload '鸣谢名单.txt') -Force
}
Get-ChildItem -LiteralPath $root -Filter 'preview*.png' | ForEach-Object {
    Copy-Item -LiteralPath $_.FullName -Destination (Join-Path $payload $_.Name) -Force
}

$zip = Join-Path $dist 'MemOptSetup.zip'
Add-Type -AssemblyName System.IO.Compression.FileSystem
[System.IO.Compression.ZipFile]::CreateFromDirectory($payload, $zip, [System.IO.Compression.CompressionLevel]::Optimal, $false)

$outExe = Join-Path $root 'MemOptSetup.exe'
foreach ($p in @(Get-Process -Name 'MemOptSetup' -ErrorAction SilentlyContinue)) {
    $path = $null
    try { $path = $p.MainModule.FileName } catch { }
    if ($path -and ([string]::Equals($path, $outExe, [StringComparison]::OrdinalIgnoreCase) -or ($ExportDir -and [string]::Equals($path, (Join-Path $ExportDir 'MemOptSetup.exe'), [StringComparison]::OrdinalIgnoreCase)))) {
        try { $p.Kill(); $p.WaitForExit(3000) | Out-Null } catch { }
    }
}

$cscArgs = @(
    '/nologo', '/codepage:65001', '/target:winexe', '/optimize+',
    ('/out:' + $outExe),
    ('/win32manifest:' + $manifest),
    ('/win32icon:' + $icon),
    ('/resource:' + $zip + ',MemOptSetup.payload.zip'),
    '/r:System.dll', '/r:System.Core.dll', '/r:System.Windows.Forms.dll', '/r:System.Drawing.dll',
    '/r:System.IO.Compression.dll', '/r:System.IO.Compression.FileSystem.dll',
    $source
)
& $csc $cscArgs
if ($LASTEXITCODE -ne 0) { throw ('安装程序编译失败，退出码 ' + $LASTEXITCODE) }
if (-not (Test-Path -LiteralPath $outExe)) { throw '未生成 MemOptSetup.exe。' }
$size = (Get-Item -LiteralPath $outExe).Length
Write-Host ('Built: ' + $outExe + ' (' + $size + ' bytes)')

if ($ExportDir) {
    if (-not (Test-Path -LiteralPath $ExportDir)) { New-Item -ItemType Directory -Force -Path $ExportDir | Out-Null }
    $target = Join-Path $ExportDir 'MemOptSetup.exe'
    Copy-Item -LiteralPath $outExe -Destination $target -Force
    Write-Host ('Copied: ' + $target)
}
