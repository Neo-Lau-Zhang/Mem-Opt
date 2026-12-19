$ErrorActionPreference = 'Stop'
$root = if ($PSScriptRoot) { $PSScriptRoot } elseif ($MyInvocation.MyCommand.Path) { Split-Path -Parent $MyInvocation.MyCommand.Path } else { (Get-Location).Path }
$src = Join-Path $root 'src'
$outExe = Join-Path $root 'MemOptLite.exe'
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $csc)) { $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
if (-not (Test-Path -LiteralPath $csc)) { throw 'csc.exe (.NET Framework 4.x) was not found.' }
$icon = Join-Path $root 'assets\icon\memopt.ico'
$manifest = Join-Path $src 'app.manifest'
foreach ($f in @($icon, $manifest)) { if (-not (Test-Path -LiteralPath $f)) { throw ('Missing file: ' + $f) } }
$files = @(Get-ChildItem -LiteralPath $src -Filter '*.cs' | ForEach-Object { $_.FullName })
if ($files.Count -eq 0) { throw 'No source files found in src.' }

foreach ($p in @(Get-Process -Name 'MemOptLite' -ErrorAction SilentlyContinue)) {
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
    ('/resource:' + $icon + ',MemOptLite.memopt.ico'),
    '/r:System.dll', '/r:System.Core.dll', '/r:System.Windows.Forms.dll', '/r:System.Drawing.dll', '/r:System.Web.Extensions.dll'
) + $files
& $csc @cscArgs
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
if (-not (Test-Path -LiteralPath $outExe)) { throw 'MemOptLite.exe was not produced.' }
Write-Host ('Built: ' + $outExe + ' (' + (Get-Item -LiteralPath $outExe).Length + ' bytes)')
