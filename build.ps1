$ErrorActionPreference = 'Stop'

# 定位脚本所在目录：
# - 正常通过文件运行（powershell -File .\build.ps1、右键“使用 PowerShell 运行”）时，$PSScriptRoot 有值；
# - 如果是把脚本内容粘贴到终端里执行，$PSScriptRoot / $MyInvocation.MyCommand.Path 可能为空，此时退回当前目录。
$root = $PSScriptRoot
if ([string]::IsNullOrEmpty($root) -and $MyInvocation.MyCommand.Path) {
    $root = Split-Path -Parent $MyInvocation.MyCommand.Path
}
if ([string]::IsNullOrEmpty($root)) {
    $root = (Get-Location).Path
}

$srcDir = Join-Path $root 'src'
if (-not (Test-Path -LiteralPath $srcDir -PathType Container)) {
    throw "找不到源码目录：$srcDir`n请先 cd 到 Mem-Opt 目录（包含 src 和 build.ps1 的目录），再运行 .\build.ps1"
}

$candidates = @(
    'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe',
    'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'
)
$csc = $candidates | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $csc) {
    throw '.NET Framework C# compiler (csc.exe) was not found.'
}

$sources = Get-ChildItem -LiteralPath $srcDir -Filter '*.cs' | ForEach-Object { $_.FullName }
$manifest = Join-Path $srcDir 'app.manifest'
$out = Join-Path $root 'MemOpt.exe'
$icon = Join-Path $root 'assets\icon\memopt.ico'
$logoPng = Join-Path $root 'assets\icon\memopt-icon.png'
if (-not (Test-Path -LiteralPath $icon -PathType Leaf)) {
    throw "找不到图标文件：$icon`n请确认 assets\icon\memopt.ico 存在（可用 tools\build_icon.py 从 SVG 重新生成）。"
}
if (-not (Test-Path -LiteralPath $logoPng -PathType Leaf)) {
    throw "找不到 Logo 文件：$logoPng`n请确认 assets\icon\memopt-icon.png 存在（可用 tools\build_icon.py 从 SVG 重新生成）。"
}

# 若旧版本正在运行，先结束本目录下的实例，否则 csc 无法覆盖正在被占用的 exe
$stopped = $false
$running = @(Get-Process -Name 'MemOpt' -ErrorAction SilentlyContinue | Where-Object {
    try { $_.Path -and ($_.Path.TrimEnd('\') -ieq $out.TrimEnd('\')) } catch { $false }
})
foreach ($p in $running) {
    try { Stop-Process -Id $p.Id -Force -ErrorAction Stop; $stopped = $true } catch { }
}
if ($stopped) {
    Start-Sleep -Milliseconds 800
    Write-Host '已停止正在运行的旧 MemOpt 实例。'
}

& $csc /nologo /codepage:65001 /target:winexe /optimize+ "/win32manifest:$manifest" "/win32icon:$icon" "/resource:$icon,MemOpt.memopt.ico" "/resource:$logoPng,MemOpt.memopt-logo.png" "/out:$out" /r:System.dll /r:System.Core.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll @sources

if ($LASTEXITCODE -ne 0) {
    throw "Build failed with exit code $LASTEXITCODE"
}
Write-Host "Built: $out"

if ($stopped) {
    $isAdmin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
    if ($isAdmin) {
        Start-Process -FilePath $out -ArgumentList '--minimized'
        Write-Host '已重新启动 MemOpt（后台托盘）。'
    }
    else {
        Write-Host '请手动启动 MemOpt.exe（会弹出 UAC 请求管理员权限）。'
    }
}
