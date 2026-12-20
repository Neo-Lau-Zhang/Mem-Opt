// 引入基础类型和异常。
using System;
// 引入进程启动与退出码读取。
using System.Diagnostics;
// 引入临时文件和 XML 文件读写。
using System.IO;
// 引入 XML 特殊字符转义功能。
using System.Security;
// 引入 UTF-16 编码支持。
using System.Text;
// 引入应用可执行文件路径。
using System.Windows.Forms;
// 引入注册表旧启动项清理能力。
using Microsoft.Win32;

namespace MemOptLite
{
    /// <summary>
    /// 通过计划任务实现“登录时以管理员权限自动启动”。
    /// 计划任务以 HighestAvailable 运行，登录时不会弹出 UAC 提示；
    /// 旧版本写在 HKCU\...\Run 的启动项会被自动清除，避免重复启动。
    /// </summary>
    internal static class StartupManager
    {
        // 计划任务的固定名称与注册表旧启动项名称共用相同的产品标识。
        public const string TaskName = "MemOptLite";
        // LegacyRunKeyPath 指向旧版写入 HKCU 启动项的注册表位置。
        private const string LegacyRunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        // LegacyValueName 是旧启动项在该注册表位置使用的值名称。
        private const string LegacyValueName = "MemOptLite";

        public static bool IsEnabled()
        {
            try
            {
                // schtasks.exe 的 /Query 返回零表示任务已存在且可查询。
                string output;
                int exit = RunSchtasks("/Query /TN \"" + TaskName + "\"", out output);
                return exit == 0;
            }
            catch
            {
                return false;
            }
        }

        public static void SetEnabled(bool enable)
        {
            // 无论启用还是禁用，先清理旧版 Run 启动项，确保迁移后不会重复启动。
            RemoveLegacyRunEntry();
            string output;
            if (enable)
            {
                string xml = BuildTaskXml();
                // 使用 GUID 命名临时 XML，避免多个进程或并发操作互相覆盖。
                string temp = Path.Combine(Path.GetTempPath(),
                    "memopt-task-" + Guid.NewGuid().ToString("N") + ".xml");
                try
                {
                    File.WriteAllText(temp, xml, Encoding.Unicode);
                    // /Create 创建任务，/F 强制覆盖同名任务以保证配置更新。
                    int exit = RunSchtasks("/Create /TN \"" + TaskName + "\" /XML \"" + temp + "\" /F", out output);
                    if (exit != 0)
                    {
                        throw new InvalidOperationException(
                            LiteLoc.T("startup.enableFailed") + LastLine(output));
                    }
                }
                finally
                {
                    // 临时 XML 是一次性文件；删除失败不影响计划任务本身。
                    try { File.Delete(temp); } catch { }
                }
            }
            else
            {
                // 删除任务；若任务已不存在且 IsEnabled 又返回 false，则视为正常。
                int exit = RunSchtasks("/Delete /TN \"" + TaskName + "\" /F", out output);
                if (exit != 0 && IsEnabled())
                {
                    throw new InvalidOperationException(LiteLoc.T("startup.removeFailed") + LastLine(output));
                }
            }
        }

        /// <summary>删除旧版本写入 HKCU Run 的启动项（旧方式无法获得管理员权限）。</summary>
        public static void RemoveLegacyRunEntry()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(LegacyRunKeyPath, true))
                {
                    if (key != null) key.DeleteValue(LegacyValueName, false);
                }
            }
            catch
            {
                // 清理旧启动项失败不影响主流程
            }
        }

        private static string BuildTaskXml()
        {
            // XML 中的用户名和可执行文件路径都进行转义，防止特殊字符破坏结构。
            string user = SecurityElement.Escape(WindowsIdentityName());
            string exe = SecurityElement.Escape(Application.ExecutablePath);
            return
                // XML 声明指定 UTF-16 编码，与 schtasks 创建任务时的预期格式一致。
                "<?xml version=\"1.0\" encoding=\"UTF-16\"?>\r\n" +
                // LogonTrigger 在用户登录后触发；Delay 设置为 8 秒给桌面和系统组件时间初始化。
                "<Task version=\"1.2\" xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\">\r\n" +
                // RegistrationInfo 保存任务作者和描述。
                "  <RegistrationInfo>\r\n" +
                "    <Author>" + user + "</Author>\r\n" +
                "    <Description>" + SecurityElement.Escape(LiteLoc.T("startup.taskDescription")) + "</Description>\r\n" +
                "  </RegistrationInfo>\r\n" +
                // Triggers 定义用户登录后延迟 8 秒触发任务。
                "  <Triggers>\r\n" +
                "    <LogonTrigger>\r\n" +
                "      <Enabled>true</Enabled>\r\n" +
                "      <UserId>" + user + "</UserId>\r\n" +
                "      <Delay>PT8S</Delay>\r\n" +
                "    </LogonTrigger>\r\n" +
                "  </Triggers>\r\n" +
                // Principals 指定任务以当前交互用户的最高可用权限运行。
                "  <Principals>\r\n" +
                "    <Principal id=\"Author\">\r\n" +
                "      <UserId>" + user + "</UserId>\r\n" +
                "      <LogonType>InteractiveToken</LogonType>\r\n" +
                "      <RunLevel>HighestAvailable</RunLevel>\r\n" +
                "    </Principal>\r\n" +
                "  </Principals>\r\n" +
                // Settings 控制电池策略、空闲策略、执行时限和失败重启行为。
                "  <Settings>\r\n" +
                "    <MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy>\r\n" +
                "    <DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>\r\n" +
                "    <StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>\r\n" +
                "    <AllowHardTerminate>true</AllowHardTerminate>\r\n" +
                "    <StartWhenAvailable>false</StartWhenAvailable>\r\n" +
                "    <RunOnlyIfNetworkAvailable>false</RunOnlyIfNetworkAvailable>\r\n" +
                "    <IdleSettings>\r\n" +
                "      <StopOnIdleEnd>false</StopOnIdleEnd>\r\n" +
                "      <RestartOnIdle>false</RestartOnIdle>\r\n" +
                "    </IdleSettings>\r\n" +
                "    <AllowStartOnDemand>true</AllowStartOnDemand>\r\n" +
                "    <Enabled>true</Enabled>\r\n" +
                "    <Hidden>false</Hidden>\r\n" +
                "    <RunOnlyIfIdle>false</RunOnlyIfIdle>\r\n" +
                "    <WakeToRun>false</WakeToRun>\r\n" +
                "    <ExecutionTimeLimit>PT0S</ExecutionTimeLimit>\r\n" +
                "    <Priority>7</Priority>\r\n" +
                "    <RestartOnFailure>\r\n" +
                "      <Interval>PT1M</Interval>\r\n" +
                "      <Count>3</Count>\r\n" +
                "    </RestartOnFailure>\r\n" +
                "  </Settings>\r\n" +
                // Actions 指定登录后真正执行的可执行文件和 --minimized 参数。
                "  <Actions Context=\"Author\">\r\n" +
                "    <Exec>\r\n" +
                "      <Command>" + exe + "</Command>\r\n" +
                "      <Arguments>--minimized</Arguments>\r\n" +
                "    </Exec>\r\n" +
                "  </Actions>\r\n" +
                "</Task>\r\n";
        }

        private static string WindowsIdentityName()
        {
            // WindowsIdentity.Name 返回如 DOMAIN\\User 或 Computer\\User 的完整身份名。
            return System.Security.Principal.WindowsIdentity.GetCurrent().Name;
        }

        private static int RunSchtasks(string arguments, out string output)
        {
            // 隐藏窗口并重定向输出，既不会打扰桌面，也能提取错误信息供界面展示。
            ProcessStartInfo psi = new ProcessStartInfo("schtasks.exe", arguments);
            // 禁止使用外壳解析，以便参数中的引号能由 Windows 进程按原意传递。
            psi.UseShellExecute = false;
            // 不显示 schtasks 控制台窗口。
            psi.CreateNoWindow = true;
            // 重定向标准输出和错误流，便于读取任务操作结果。
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            using (Process p = Process.Start(psi))
            {
                // 先读取输出流再等待退出，避免子进程因缓冲区阻塞。
                string stdout = p.StandardOutput.ReadToEnd();
                string stderr = p.StandardError.ReadToEnd();
                p.WaitForExit();
                // 优先合并错误流；若没有错误流则只保留标准输出。
                output = string.IsNullOrEmpty(stderr) ? stdout : (stdout + "\r\n" + stderr);
                // ExitCode 为零通常表示 schtasks 操作成功。
                return p.ExitCode;
            }
        }

        private static string LastLine(string text)
        {
            // 没有任何输出时使用可读的兜底文本。
            if (string.IsNullOrEmpty(text)) return LiteLoc.T("startup.unknownError");
            // 去除回车符并按换行拆分，便于取最后一行有效错误。
            string[] lines = text.Replace("\r", "").Split('\n');
            for (int i = lines.Length - 1; i >= 0; i--)
            {
                string s = lines[i].Trim();
                if (s.Length > 0) return s;
            }
            return LiteLoc.T("startup.unknownError");
        }
    }
}
