#Requires -RunAsAdministrator
# 为当前用户注册 MemOpt 的“登录时以管理员权限自动启动”计划任务。
# 用法：右键“以管理员身份运行 PowerShell”，执行：
#   powershell -ExecutionPolicy Bypass -File .\install-startup.ps1
$ErrorActionPreference = 'Stop'
$logPath = Join-Path $env:TEMP 'memopt-install-startup.log'
try {
    # 正常通过文件运行时用 $PSScriptRoot；如果是粘贴内容到终端执行，则退回当前目录
    $root = $PSScriptRoot
    if ([string]::IsNullOrEmpty($root) -and $MyInvocation.MyCommand.Path) {
        $root = Split-Path -Parent $MyInvocation.MyCommand.Path
    }
    if ([string]::IsNullOrEmpty($root)) {
        $root = (Get-Location).Path
    }
    $exe = Join-Path $root 'MemOpt.exe'
    if (-not (Test-Path -LiteralPath $exe)) {
        throw "MemOpt.exe not found: $exe （请先 cd 到 Mem-Opt 目录，再运行 install-startup.ps1）"
    }

    $user = [System.Security.Principal.WindowsIdentity]::GetCurrent().Name
    $userXml = [System.Security.SecurityElement]::Escape($user)
    $exeXml = [System.Security.SecurityElement]::Escape($exe)

    $xml = @"
<?xml version="1.0" encoding="UTF-16"?>
<Task version="1.2" xmlns="http://schemas.microsoft.com/windows/2004/02/mit/task">
  <RegistrationInfo>
    <Author>$userXml</Author>
    <Description>MemOpt 内存优化：登录时以管理员权限后台启动</Description>
  </RegistrationInfo>
  <Triggers>
    <LogonTrigger>
      <Enabled>true</Enabled>
      <UserId>$userXml</UserId>
      <Delay>PT8S</Delay>
    </LogonTrigger>
  </Triggers>
  <Principals>
    <Principal id="Author">
      <UserId>$userXml</UserId>
      <LogonType>InteractiveToken</LogonType>
      <RunLevel>HighestAvailable</RunLevel>
    </Principal>
  </Principals>
  <Settings>
    <MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy>
    <DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>
    <StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>
    <AllowHardTerminate>true</AllowHardTerminate>
    <StartWhenAvailable>false</StartWhenAvailable>
    <RunOnlyIfNetworkAvailable>false</RunOnlyIfNetworkAvailable>
    <IdleSettings>
      <StopOnIdleEnd>false</StopOnIdleEnd>
      <RestartOnIdle>false</RestartOnIdle>
    </IdleSettings>
    <AllowStartOnDemand>true</AllowStartOnDemand>
    <Enabled>true</Enabled>
    <Hidden>false</Hidden>
    <RunOnlyIfIdle>false</RunOnlyIfIdle>
    <WakeToRun>false</WakeToRun>
    <ExecutionTimeLimit>PT0S</ExecutionTimeLimit>
    <Priority>7</Priority>
    <RestartOnFailure>
      <Interval>PT1M</Interval>
      <Count>3</Count>
    </RestartOnFailure>
  </Settings>
  <Actions Context="Author">
    <Exec>
      <Command>$exeXml</Command>
      <Arguments>--minimized</Arguments>
    </Exec>
  </Actions>
</Task>
"@

    $tmp = Join-Path $env:TEMP ('memopt-task-' + [guid]::NewGuid().ToString('N') + '.xml')
    [System.IO.File]::WriteAllText($tmp, $xml, [System.Text.Encoding]::Unicode)
    try {
        $out = & schtasks.exe /Create /TN 'MemOpt' /XML $tmp /F 2>&1 | Out-String
        if ($LASTEXITCODE -ne 0) { throw "schtasks /Create failed: $out" }
    }
    finally {
        Remove-Item $tmp -Force -ErrorAction SilentlyContinue
    }
    # 清理旧版 HKCU Run 启动项，避免重复启动
    Remove-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run' -Name 'MemOpt' -ErrorAction SilentlyContinue
    Write-Host 'MemOpt 已注册：登录后将自动以管理员权限后台启动。'
    "OK $(Get-Date -Format o) exe=$exe user=$user out=$out" | Out-File -FilePath $logPath -Encoding UTF8
}
catch {
    ("ERROR: " + $_.Exception.Message + "`r`n" + $_.ScriptStackTrace) | Out-File -FilePath $logPath -Encoding UTF8
    throw
}
