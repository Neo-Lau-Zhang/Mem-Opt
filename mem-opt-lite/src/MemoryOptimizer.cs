// 引入基础类型和异常处理。
using System;
using System.Collections.Generic;
// 引入进程枚举与当前进程信息。
using System.Diagnostics;
// 引入不受地区影响的数字格式化。
using System.Globalization;
// 引入 DllImport 和结构布局等本机互操作能力。
using System.Runtime.InteropServices;

namespace MemOptLite
{
    // 该结构保存一次内存状态快照；字段均来自 Windows GlobalMemoryStatusEx API。
    internal sealed class MemStatus
    {
        // 系统内存总量：以字节为单位，包含物理内存而不是应用进程自己的内存。
        public ulong TotalBytes;
        // 系统当前可用物理内存：以字节为单位，可直接用于判断是否需要优化。
        public ulong AvailBytes;
        // 系统内存使用百分比：由 (总量-可用量) / 总量计算得出。
        public double UsedPercent;
    }

    internal sealed class OptimizationResult
    {
        // 本次优化结束时记录的本地时间，用于在界面显示“上次优化时间”。
        public DateTime Time = DateTime.Now;
        // 成功调用 EmptyWorkingSet 或备用方法的进程数量。
        public int ProcessCount;
        // 优化前系统可用物理内存，单位是字节。
        public long AvailBefore;
        // 优化后系统可用物理内存，单位是字节。
        public long AvailAfter;
        // 实际释放量：优化后可用内存减去优化前可用内存，负数会被归零。
        public long FreedBytes;
        // 是否成功使用 NtSetSystemInformation 清理待机内存列表。
        public bool StandbyPurged;
        // 是否成功调用 SetSystemFileCacheSize 清理系统文件缓存。
        public bool FileCacheCleared;
        // 优化过程中的异常消息；为空字符串表示未捕获到异常。
        public string Error = "";
        public int FailedCount;
        public int SkippedByRules;
        public int SkippedForeground;
        public double UsedPercentBefore;
        public double DurationMs;
        public OptimizationTrigger Trigger = OptimizationTrigger.Manual;
        public List<ProcessDetail> Details = new List<ProcessDetail>();
    }

    internal enum OptimizationTrigger
    {
        Manual = 0,
        ThresholdAuto = 1,
        DailySchedule = 2,
        LockSchedule = 3,
        WakeSchedule = 4,
        LowMemory = 5
    }

    internal sealed class ProcessDetail
    {
        public int Pid;
        public string Name = "";
        public long WorkingSetBefore;
        public long WorkingSetAfter;
        public long ReclaimedBytes;
    }

    /// <summary>
    /// 内存优化核心：遍历进程并调用 EmptyWorkingSet（等价于 PCL 启动器“内存优化”的做法，
    /// 把进程工作集中不常用的页压缩到待机列表/页面文件），可选地再清理系统文件缓存与待机列表。
    /// </summary>
    internal static class MemoryOptimizer
    {
        // MEMORYSTATUSEX 是 Windows API 的内存状态结构；字段顺序和类型必须与原生结构完全一致。
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private struct MEMORYSTATUSEX
        {
            // dwLength 必须由调用方设为结构长度，否则 Windows API可能拒绝读取。
            public uint dwLength;
            // dwMemoryLoad 表示内存占用百分比，API 另有更精确的字节字段。
            public uint dwMemoryLoad;
            // ullTotalPhys 表示系统物理内存总量。
            public ulong ullTotalPhys;
            // ullAvailPhys 表示系统当前可用物理内存。
            public ulong ullAvailPhys;
            // ullTotalPageFile 表示提交限制对应的页面文件总量。
            public ulong ullTotalPageFile;
            // ullAvailPageFile 表示页面文件当前可用量。
            public ulong ullAvailPageFile;
            // ullTotalVirtual 表示进程可寻址的虚拟地址空间总量。
            public ulong ullTotalVirtual;
            // ullAvailVirtual 表示进程可寻址的虚拟地址空间可用量。
            public ulong ullAvailVirtual;
            // ullAvailExtendedVirtual 表示扩展虚拟地址空间可用量。
            public ulong ullAvailExtendedVirtual;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct LUID
        {
            // LowPart 和 HighPart 合起来构成 Windows 本地唯一标识符。
            public uint LowPart;
            public int HighPart;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct LUID_AND_ATTRIBUTES
        {
            // Luid 标识某个特权。
            public LUID Luid;
            // Attributes 描述该特权当前状态，例如启用标记。
            public uint Attributes;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct TOKEN_PRIVILEGES
        {
            // PrivilegeCount 表示结构中包含多少项特权。
            public uint PrivilegeCount;
            // Privilege 是本次启用的单个特权及其属性。
            public LUID_AND_ATTRIBUTES Privilege;
        }

        // 查询系统物理内存与可用内存；Marshal 会负责托管结构和本地内存之间的转换。
        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);

        // 打开进程句柄；句柄成功取得后，可用查询或设置工作集权限进行后续操作。
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(uint dwDesiredAccess, [MarshalAs(UnmanagedType.Bool)] bool bInheritHandle, int dwProcessId);

        // 所有通过 OpenProcess 获取的句柄都应在 finally 中关闭，避免句柄泄漏。
        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool CloseHandle(IntPtr hObject);

        // EmptyWorkingSet 将进程工作集中不常用的页面移出，是本程序的主要优化入口。
        [DllImport("psapi.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool EmptyWorkingSet(IntPtr hProcess);

        // 若 EmptyWorkingSet 失败，备用方案是将进程工作集大小重置为系统默认范围。
        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetProcessWorkingSetSize(IntPtr hProcess, IntPtr dwMinimumWorkingSetSize, IntPtr dwMaximumWorkingSetSize);

        // NtSetSystemInformation 是未公开的本机 API，用于向系统请求清理待机内存列表。
        [DllImport("ntdll.dll")]
        private static extern int NtSetSystemInformation(int SystemInformationClass, ref int SystemInformation, int SystemInformationLength);

        // 设置系统文件缓存上限；传入 -1 可表示让系统恢复或使用默认值。
        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetSystemFileCacheSize(IntPtr MinimumFileCacheSize, IntPtr MaximumFileCacheSize, uint Flags);

        // 取得当前进程令牌，后续可在令牌上启用管理员特权。
        [DllImport("advapi32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool OpenProcessToken(IntPtr ProcessHandle, uint DesiredAccess, out IntPtr TokenHandle);

        // 根据特权名称（如 SeIncreaseQuotaPrivilege）查找对应的本地唯一标识符。
        [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool LookupPrivilegeValue(string lpSystemName, string lpName, out LUID lpLuid);

        // 将查找到的特权写入令牌并启用；成功与否还需检查最后一个 Win32 错误码。
        [DllImport("advapi32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool AdjustTokenPrivileges(IntPtr TokenHandle, [MarshalAs(UnmanagedType.Bool)] bool DisableAllPrivileges,
            ref TOKEN_PRIVILEGES NewState, uint BufferLength, IntPtr PreviousState, IntPtr ReturnLength);

        // 获取当前进程伪句柄，用于打开属于自身进程的令牌。
        [DllImport("kernel32.dll")]
        private static extern IntPtr GetCurrentProcess();

        // PROCESS_* 常量控制 OpenProcess 要申请的访问权限。
        private const uint PROCESS_QUERY_INFORMATION = 0x0400;
        private const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;
        private const uint PROCESS_SET_QUOTA = 0x0100;

        // 令牌特权常量：调整权限、查询权限以及启用特权标记。
        private const uint TOKEN_ADJUST_PRIVILEGES = 0x0020;
        private const uint TOKEN_QUERY = 0x0008;
        private const uint SE_PRIVILEGE_ENABLED = 0x00000002;

        // SystemMemoryListInformation 是内存列表类；MemoryPurgeStandbyList 表示清理待机列表命令。
        private const int SystemMemoryListInformation = 0x50;
        private const int MemoryPurgeStandbyList = 4;

        // 读取当前可用内存和使用百分比；初始化 dwLength 是 API 正常工作的必要步骤。
        public static MemStatus GetStatus()
        {
            // 创建用于接收内存状态的结构实例。
            MEMORYSTATUSEX m = new MEMORYSTATUSEX();
            // 填充结构长度是调用 Windows API 前必须完成的初始化。
            m.dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX));
            // 创建应用侧状态对象；即使 API 失败也能返回安全默认值。
            MemStatus s = new MemStatus();
            // API 调用失败时直接返回零值状态，由调用方判断无有效数据。
            if (!GlobalMemoryStatusEx(ref m))
            {
                return s;
            }
            // 从 API 返回结构复制物理内存总量和可用量。
            s.TotalBytes = m.ullTotalPhys;
            s.AvailBytes = m.ullAvailPhys;
            // 当总量有效时计算已用百分比；总量为零时保持百分比为零。
            s.UsedPercent = m.ullTotalPhys == 0 ? 0.0 : (m.ullTotalPhys - m.ullAvailPhys) * 100.0 / m.ullTotalPhys;
            // 返回聚合后的状态对象。
            return s;
        }

        // 通过 Windows 身份与内置管理员组比较判断进程是否拥有管理员权限。
        public static bool IsAdministrator()
        {
            try
            {
                // 获取当前线程进程所使用的 Windows 身份令牌。
                System.Security.Principal.WindowsIdentity id = System.Security.Principal.WindowsIdentity.GetCurrent();
                // 由身份令牌创建用于角色检查的 WindowsPrincipal。
                System.Security.Principal.WindowsPrincipal p = new System.Security.Principal.WindowsPrincipal(id);
                // 检查内置 Administrator 角色是否包含在该令牌的用户组中。
                return p.IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
            }
            // 身份检查失败时保守地返回 false，使管理员选项保持不可用。
            catch
            {
                return false;
            }
        }

        // 执行一次完整优化：先读取可用内存，再处理进程和可选的系统级缓存，最后统计差值。
        public static OptimizationResult Optimize(int minProcessMB, bool adminFeatures)
        {
            return Optimize(minProcessMB, adminFeatures, null, OptimizationTrigger.Manual);
        }

        public static OptimizationResult Optimize(int minProcessMB, bool adminFeatures, IList<string> exclusions, OptimizationTrigger trigger)
        {
            return Optimize(minProcessMB, adminFeatures, exclusions, trigger, null, false, 0);
        }

        // 带细粒度进程规则与前台进程保护的完整版本。rules 为 null 时行为与旧版一致。
        public static OptimizationResult Optimize(int minProcessMB, bool adminFeatures, IList<string> exclusions, OptimizationTrigger trigger, IList<ProcessRule> rules, bool protectForeground, int foregroundPid)
        {
            // 为本次优化创建结果对象，默认未清理缓存且错误为空。
            OptimizationResult r = new OptimizationResult();
            r.Trigger = trigger;
            Stopwatch watch = Stopwatch.StartNew();
            List<ProcessDetail> successes = new List<ProcessDetail>();
            try
            {
                // 优化前读取一次内存状态，作为后续释放量的基准。
                MemStatus before = GetStatus();
                r.UsedPercentBefore = before.UsedPercent;
                // 将 64 位可用字节值转换为结果结构使用的有符号 long。
                r.AvailBefore = (long)before.AvailBytes;

                // 当前 MemOpt 自身和系统核心进程不参与优化，避免破坏应用运行或特权进程。
                int self = Process.GetCurrentProcess().Id;
                // 用户设置的 MB 阈值转换为字节，并保证至少为 1 MB。
                long minBytes = (long)Math.Max(1, minProcessMB) * 1024L * 1024L;

                // 一次性枚举系统中所有进程。
                Process[] procs = Process.GetProcesses();
                foreach (Process p in procs)
                {
                    try
                    {
                        // 排除自身、PID 小于或等于 4 的系统进程以及已知特殊进程。
                        if (p.Id == self || p.Id <= 4) continue;
                        // 自动优化可跳过当前前台进程，避免影响正在交互或游戏的窗口。
                        if (protectForeground && foregroundPid > 4 && p.Id == foregroundPid)
                        {
                            r.SkippedForeground++;
                            continue;
                        }
                        // 读取进程名称用于应用排除规则。
                        string name = p.ProcessName;
                        if (IsExcluded(name) || IsInExclusionList(name, exclusions)) continue;
                        // 更细粒度进程规则：exclude 跳过；threshold/always 使用该进程自己的阈值。
                        ProcessRule rule = FindRule(name, rules);
                        if (rule != null && rule.Mode == PresetStore.ModeExclude)
                        {
                            r.SkippedByRules++;
                            continue;
                        }
                        long thresholdBytes = minBytes;
                        if (rule != null && (rule.Mode == PresetStore.ModeThreshold || rule.Mode == PresetStore.ModeAlways) && rule.ThresholdMB > 0)
                        {
                            thresholdBytes = (long)Math.Max(1, rule.ThresholdMB) * 1024L * 1024L;
                        }

                        // 只有工作集大于该进程阈值的进程才值得处理，读取失败则跳过该进程。
                        long ws;
                        // WorkingSet64 获取进程当前工作集字节数；异常时直接跳过。
                        try { ws = p.WorkingSet64; }
                        catch { r.FailedCount++; continue; }
                        // 工作集低于阈值的进程不进入优化。
                        if (ws < thresholdBytes) continue;

                        // 优先申请完整的查询和配额权限；受限进程可降级使用有限信息权限重试。
                        IntPtr h = OpenProcess(PROCESS_QUERY_INFORMATION | PROCESS_SET_QUOTA, false, p.Id);
                        if (h == IntPtr.Zero)
                        {
                            h = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION | PROCESS_SET_QUOTA, false, p.Id);
                        }
                        if (h == IntPtr.Zero)
                        {
                            r.FailedCount++;
                            continue;
                        }

                        try
                        {
                            // 首选 EmptyWorkingSet；失败时尝试 SetProcessWorkingSetSize(-1, -1) 作为兼容方案。
                            bool ok = EmptyWorkingSet(h);
                            if (!ok)
                            {
                                ok = SetProcessWorkingSetSize(h, new IntPtr(-1), new IntPtr(-1));
                            }
                            if (ok)
                            {
                                r.ProcessCount++;
                                long afterWs = ws;
                                try { p.Refresh(); afterWs = p.WorkingSet64; } catch { }
                                ProcessDetail d = new ProcessDetail();
                                d.Pid = p.Id;
                                d.Name = name;
                                d.WorkingSetBefore = ws;
                                d.WorkingSetAfter = afterWs;
                                d.ReclaimedBytes = ws > afterWs ? ws - afterWs : 0;
                                successes.Add(d);
                            }
                            else
                            {
                                r.FailedCount++;
                            }
                        }
                        finally
                        {
                            CloseHandle(h);
                        }
                    }
                    catch
                    {
                        r.FailedCount++;
                    }
                    finally
                    {
                        try { p.Dispose(); } catch { }
                    }
                }

                if (adminFeatures && IsAdministrator())
                {
                    // 启用特权后清理待机列表；NT API 成员返回值小于零表示失败。
                    if (EnablePrivilege("SeProfileSingleProcessPrivilege"))
                    {
                        try
                        {
                            int cmd = MemoryPurgeStandbyList;
                            if (NtSetSystemInformation(SystemMemoryListInformation, ref cmd, sizeof(int)) >= 0)
                            {
                                r.StandbyPurged = true;
                            }
                        }
                        catch { }
                    }
                    if (EnablePrivilege("SeIncreaseQuotaPrivilege"))
                    {
                        try
                        {
                            // 通知系统释放文件缓存；-1 表示使用系统默认的缓存限制。
                            if (SetSystemFileCacheSize(new IntPtr(-1), new IntPtr(-1), 0))
                            {
                                r.FileCacheCleared = true;
                            }
                        }
                        catch { }
                    }
                }

                MemStatus after = GetStatus();
                r.AvailAfter = (long)after.AvailBytes;
                // 只记录正向变化；若系统动态波动导致可用内存未增加，显示为零。
                long freed = r.AvailAfter - r.AvailBefore;
                r.FreedBytes = freed > 0 ? freed : 0;
                r.Time = DateTime.Now;
            }
            catch (Exception ex)
            {
                r.Error = ex.Message;
                r.Time = DateTime.Now;
            }
            watch.Stop();
            r.DurationMs = watch.Elapsed.TotalMilliseconds;
            successes.Sort(delegate(ProcessDetail a, ProcessDetail b)
            {
                int c = b.WorkingSetBefore.CompareTo(a.WorkingSetBefore);
                if (c != 0) return c;
                return b.ReclaimedBytes.CompareTo(a.ReclaimedBytes);
            });
            for (int i = 0; i < successes.Count && i < 10; i++) r.Details.Add(successes[i]);
            return r;
        }

        public static ProcessRule FindRule(string name, IList<ProcessRule> rules)
        {
            if (string.IsNullOrEmpty(name) || rules == null || rules.Count == 0) return null;
            string plain = NormalizeProcessName(name);
            for (int i = 0; i < rules.Count; i++)
            {
                ProcessRule rule = rules[i];
                if (rule != null && NormalizeProcessName(rule.Name) == plain) return rule;
            }
            return null;
        }

        public static bool IsInExclusionList(string name, IList<string> exclusions)
        {
            if (string.IsNullOrEmpty(name) || exclusions == null || exclusions.Count == 0) return false;
            string plain = NormalizeProcessName(name);
            for (int i = 0; i < exclusions.Count; i++)
            {
                if (NormalizeProcessName(exclusions[i]) == plain) return true;
            }
            return false;
        }

        public static string NormalizeProcessName(string name)
        {
            if (name == null) return "";
            string s = name.Trim().Trim('"');
            if (s.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) s = s.Substring(0, s.Length - 4);
            return s.ToLowerInvariant();
        }

        public static string[] ParseExclusions(string text)
        {
            List<string> list = new List<string>();
            if (string.IsNullOrEmpty(text)) return list.ToArray();
            string[] parts = text.Split(new char[] { ';', ',', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < parts.Length; i++)
            {
                string n = NormalizeProcessName(parts[i]);
                if (n.Length > 0 && !list.Contains(n)) list.Add(n);
            }
            return list.ToArray();
        }

        // 排除系统保留进程，防止操作核心组件或压缩进程本身。
        private static bool IsExcluded(string name)
        {
            if (string.IsNullOrEmpty(name)) return true;
            switch (name.ToLowerInvariant())
            {
                case "idle":
                case "system":
                case "registry":
                case "memory compression":
                case "secure system":
                    return true;
            }
            return false;
        }

        // 为当前进程令牌启用指定特权；AdjustTokenPrivileges 成功后仍需检查 Win32Error。
        private static bool EnablePrivilege(string privilegeName)
        {
            IntPtr token = IntPtr.Zero;
            try
            {
                if (!OpenProcessToken(GetCurrentProcess(), TOKEN_ADJUST_PRIVILEGES | TOKEN_QUERY, out token))
                {
                    return false;
                }
                LUID luid;
                if (!LookupPrivilegeValue(null, privilegeName, out luid))
                {
                    return false;
                }
                TOKEN_PRIVILEGES tp = new TOKEN_PRIVILEGES();
                tp.PrivilegeCount = 1;
                tp.Privilege.Luid = luid;
                tp.Privilege.Attributes = SE_PRIVILEGE_ENABLED;
                bool ok = AdjustTokenPrivileges(token, false, ref tp, 0, IntPtr.Zero, IntPtr.Zero);
                return ok && Marshal.GetLastWin32Error() == 0;
            }
            catch
            {
                return false;
            }
            finally
            {
                if (token != IntPtr.Zero) CloseHandle(token);
            }
        }

        // 将字节数格式化为便于界面展示的 MB 或 GB；负数按零处理。
        public static string FormatSize(long bytes)
        {
            if (bytes < 0) bytes = 0;
            double mb = bytes / 1048576.0;
            if (mb >= 1024.0)
            {
                return (mb / 1024.0).ToString("0.00", CultureInfo.InvariantCulture) + " GB";
            }
            return mb.ToString("0.0", CultureInfo.InvariantCulture) + " MB";
        }
    }
}
