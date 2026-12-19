// MemOpt Lite 安装程序：单文件 MemOptLiteSetup.exe，内嵌压缩后的程序与服务文件。
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace MemOptLiteSetup
{
    internal sealed class InstallOptions
    {
        public string TargetDir = DefaultDir();
        public bool DesktopShortcut = true;
        public bool StartMenuShortcut = true;
        public bool Startup = true;
        public bool Launch = true;
        public bool KillRunning = true;
        public bool Silent = false;

        public static string DefaultDir()
        {
            string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            return Path.Combine(pf, "MemOptLite");
        }
    }

    // 安装器语言：在进入安装界面前先由用户选择，之后所有界面与进度文字都按该语言显示。
    internal static class InstallerLang
    {
        public static bool IsEnglish = false;

        public static void Set(string code)
        {
            IsEnglish = !string.IsNullOrEmpty(code) &&
                code.StartsWith("en", StringComparison.OrdinalIgnoreCase);
        }

        public static string T(string zh, string en)
        {
            return IsEnglish ? en : zh;
        }
    }

    internal sealed class LanguageForm : Form
    {
        private readonly float scale;

        public LanguageForm()
        {
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) scale = g.DpiX / 96f;
            Text = "选择安装语言 · Select Language";
            ClientSize = S(400, 178);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(246, 248, 253);
            Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            Label title = new Label();
            title.Text = "请选择安装语言 / Choose setup language";
            title.Location = P(24, 22);
            title.Size = S(352, 30);
            title.Font = new Font("Microsoft YaHei UI", 12F, FontStyle.Bold, GraphicsUnit.Point);
            title.ForeColor = Color.FromArgb(23, 43, 72);
            Controls.Add(title);

            Label sub = new Label();
            sub.Text = "选择后将进入 MemOpt Lite 安装界面。 / The setup wizard opens in the selected language.";
            sub.Location = P(24, 56);
            sub.Size = S(352, 40);
            sub.ForeColor = Color.FromArgb(90, 104, 128);
            Controls.Add(sub);

            Button zh = new Button();
            zh.Text = "简体中文";
            zh.Location = P(24, 110);
            zh.Size = S(164, 40);
            zh.UseVisualStyleBackColor = true;
            zh.Click += delegate { InstallerLang.Set("zh-CN"); DialogResult = DialogResult.OK; Close(); };
            Controls.Add(zh);

            Button en = new Button();
            en.Text = "English";
            en.Location = P(212, 110);
            en.Size = S(164, 40);
            en.UseVisualStyleBackColor = true;
            en.Click += delegate { InstallerLang.Set("en-US"); DialogResult = DialogResult.OK; Close(); };
            Controls.Add(en);

            CancelButton = null;
        }

        private Point P(int x, int y) { return new Point((int)Math.Round(x * scale), (int)Math.Round(y * scale)); }
        private Size S(int w, int h) { return new Size((int)Math.Round(w * scale), (int)Math.Round(h * scale)); }
    }

    internal static class InstallerEngine
    {
        private static string L(string zh, string en) { return InstallerLang.IsEnglish ? en : zh; }
        private const string TaskName = "MemOptLite";
        private const string PayloadResource = "MemOptLiteLiteSetup.payload.zip";

        public static bool Install(InstallOptions o, Action<int, string> progress, out string error)
        {
            error = "";
            string target;
            try { target = Path.GetFullPath((o.TargetDir ?? "").Trim()); }
            catch (Exception ex) { error = L("安装路径无效：", "Invalid install path: ") + ex.Message; return false; }
            if (target.Length < 4 || string.Equals(target.TrimEnd('\\'), Path.GetPathRoot(target).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
            {
                error = L("安装路径不能是磁盘根目录，请选择一个子文件夹。", "The install path cannot be a drive root. Choose a subfolder.");
                return false;
            }
            string stage = Path.Combine(Path.GetTempPath(), "MemOptLiteSetup-" + Guid.NewGuid().ToString("N"));
            try
            {
                if (o.KillRunning) StopInstalledApp(progress);
                progress(10, L("正在解压安装文件…", "Extracting files…"));
                Directory.CreateDirectory(stage);
                using (Stream rs = Assembly.GetExecutingAssembly().GetManifestResourceStream(PayloadResource))
                {
                    if (rs == null) { error = L("安装包损坏：找不到内嵌负载。", "Corrupt package: embedded payload not found."); return false; }
                    using (ZipArchive zip = new ZipArchive(rs, ZipArchiveMode.Read))
                    {
                        foreach (ZipArchiveEntry entry in zip.Entries)
                        {
                            string rel = entry.FullName.Replace('/', Path.DirectorySeparatorChar);
                            if (rel.EndsWith(Path.DirectorySeparatorChar.ToString())) continue;
                            string dest = Path.Combine(stage, rel);
                            string destDir = Path.GetDirectoryName(dest);
                            if (!string.IsNullOrEmpty(destDir)) Directory.CreateDirectory(destDir);
                            using (Stream input = entry.Open())
                            using (FileStream output = File.Create(dest)) input.CopyTo(output);
                        }
                    }
                }
                progress(45, L("正在写入 ", "Writing ") + target + " …");
                Directory.CreateDirectory(target);
                CopyTree(stage, target);
                string exe = Path.Combine(target, "MemOptLite.exe");
                if (!File.Exists(exe)) { error = L("安装失败：MemOptLite.exe 未写入。", "Installation failed: MemOptLite.exe was not written."); return false; }

                progress(65, L("正在创建快捷方式…", "Creating shortcuts…"));
                string shortcutError = "";
                if (o.DesktopShortcut)
                {
                    try
                    {
                        string lnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "MemOptLite.lnk");
                        CreateShortcut(lnk, exe, target, "MemOpt Lite · 后台内存优化");
                    }
                    catch (Exception ex) { shortcutError += L("桌面快捷方式创建失败：", "Desktop shortcut failed: ") + ex.Message + "\n"; }
                }
                if (o.StartMenuShortcut)
                {
                    try
                    {
                        string programs = Environment.GetFolderPath(Environment.SpecialFolder.Programs);
                        string dir = Path.Combine(programs, "MemOptLite");
                        Directory.CreateDirectory(dir);
                        string lnk = Path.Combine(dir, "MemOptLite.lnk");
                        CreateShortcut(lnk, exe, target, "MemOpt Lite · 后台内存优化");
                    }
                    catch (Exception ex) { shortcutError += L("开始菜单快捷方式创建失败：", "Start Menu shortcut failed: ") + ex.Message + "\n"; }
                }

                progress(82, o.Startup ? L("正在注册开机自动启动任务…", "Registering auto-start task…") : L("正在清理旧的自动启动任务…", "Removing old auto-start task…"));
                string taskError = "";
                try
                {
                    if (o.Startup) RegisterStartupTask(exe);
                    else RemoveTaskIgnoreMissing();
                }
                catch (Exception ex) { taskError = ex.Message; }

                progress(96, L("正在完成安装…", "Finishing installation…"));
                if (o.Launch && !o.Silent)
                {
                    try { Process.Start(new ProcessStartInfo(exe, "--minimized") { UseShellExecute = true, WorkingDirectory = target }); }
                    catch (Exception ex) { shortcutError += L("启动 MemOpt Lite 失败：", "Failed to launch MemOptLite: ") + ex.Message + "\n"; }
                }
                progress(100, L("安装完成", "Installation complete"));
                if (shortcutError.Length > 0 || taskError.Length > 0)
                {
                    error = (shortcutError + (taskError.Length > 0 ? L("开机自动启动任务注册失败：", "Auto-start task registration failed: ") + taskError + "\n" : "")).Trim();
                    return false;
                }
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
            finally
            {
                try { if (Directory.Exists(stage)) Directory.Delete(stage, true); } catch { }
            }
        }

        private static void StopInstalledApp(Action<int, string> progress)
        {
            Process[] list = Process.GetProcessesByName("MemOptLite");
            if (list.Length == 0) return;
            progress(5, L("正在关闭正在运行的 MemOpt Lite…", "Closing the running MemOpt Lite…"));
            foreach (Process p in list)
            {
                try
                {
                    p.Kill();
                    p.WaitForExit(3000);
                }
                catch { }
                finally { try { p.Dispose(); } catch { } }
            }
            Thread.Sleep(250);
        }

        private static void CopyTree(string sourceDir, string targetDir)
        {
            foreach (string dir in Directory.GetDirectories(sourceDir, "*", SearchOption.AllDirectories))
            {
                string rel = dir.Substring(sourceDir.Length).TrimStart(Path.DirectorySeparatorChar);
                Directory.CreateDirectory(Path.Combine(targetDir, rel));
            }
            foreach (string file in Directory.GetFiles(sourceDir, "*", SearchOption.AllDirectories))
            {
                string rel = file.Substring(sourceDir.Length).TrimStart(Path.DirectorySeparatorChar);
                string dest = Path.Combine(targetDir, rel);
                string d = Path.GetDirectoryName(dest);
                if (!string.IsNullOrEmpty(d)) Directory.CreateDirectory(d);
                if (rel.IndexOf(Path.DirectorySeparatorChar) < 0)
                {
                    bool keepExisting =
                        string.Equals(rel, "MemOptLiteSetting.ini", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(rel, "鸣谢名单.txt", StringComparison.OrdinalIgnoreCase);
                    if (keepExisting && File.Exists(dest)) continue;
                }
                File.Copy(file, dest, true);
            }
        }

        private static void CreateShortcut(string lnkPath, string exe, string workDir, string description)
        {
            string dir = Path.GetDirectoryName(lnkPath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            Type shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType == null) throw new InvalidOperationException("系统缺少 WScript.Shell。");
            object shell = Activator.CreateInstance(shellType);
            object sc = shellType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { lnkPath });
            Type scType = sc.GetType();
            scType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, sc, new object[] { exe });
            scType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, sc, new object[] { workDir });
            scType.InvokeMember("IconLocation", BindingFlags.SetProperty, null, sc, new object[] { exe + ",0" });
            scType.InvokeMember("Description", BindingFlags.SetProperty, null, sc, new object[] { description });
            scType.InvokeMember("Save", BindingFlags.InvokeMethod, null, sc, null);
            Marshal.FinalReleaseComObject(sc);
            Marshal.FinalReleaseComObject(shell);
        }

        public static void RegisterStartupTask(string exe)
        {
            string xml = BuildTaskXml(exe);
            string temp = Path.Combine(Path.GetTempPath(), "memopt-setup-task-" + Guid.NewGuid().ToString("N") + ".xml");
            try
            {
                File.WriteAllText(temp, xml, Encoding.Unicode);
                string output;
                int code = RunSchtasks("/Create /TN \"" + TaskName + "\" /XML \"" + temp + "\" /F", out output);
                if (code != 0) throw new InvalidOperationException(LastLine(output));
            }
            finally { try { File.Delete(temp); } catch { } }
        }

        public static void RemoveTaskIgnoreMissing()
        {
            try
            {
                string output;
                RunSchtasks("/Delete /TN \"" + TaskName + "\" /F", out output);
            }
            catch { }
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
                if (key != null) key.DeleteValue("MemOptLite", false);
            }
            catch { }
        }

        private static string BuildTaskXml(string exe)
        {
            string user = SecurityElement.Escape(WindowsIdentity.GetCurrent().Name);
            string cmd = SecurityElement.Escape(exe);
            return "<?xml version=\"1.0\" encoding=\"UTF-16\"?>\r\n" +
                "<Task version=\"1.2\" xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\">\r\n" +
                "  <RegistrationInfo><Author>" + user + "</Author><Description>MemOpt Lite 内存优化：登录时以管理员权限后台启动</Description></RegistrationInfo>\r\n" +
                "  <Triggers><LogonTrigger><Enabled>true</Enabled><UserId>" + user + "</UserId><Delay>PT8S</Delay></LogonTrigger></Triggers>\r\n" +
                "  <Principals><Principal id=\"Author\"><UserId>" + user + "</UserId><LogonType>InteractiveToken</LogonType><RunLevel>HighestAvailable</RunLevel></Principal></Principals>\r\n" +
                "  <Settings><MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy><DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries><StopIfGoingOnBatteries>false</StopIfGoingOnBatteries><AllowHardTerminate>true</AllowHardTerminate><StartWhenAvailable>false</StartWhenAvailable><RunOnlyIfNetworkAvailable>false</RunOnlyIfNetworkAvailable><IdleSettings><StopOnIdleEnd>false</StopOnIdleEnd><RestartOnIdle>false</RestartOnIdle></IdleSettings><AllowStartOnDemand>true</AllowStartOnDemand><Enabled>true</Enabled><Hidden>false</Hidden><RunOnlyIfIdle>false</RunOnlyIfIdle><WakeToRun>false</WakeToRun><ExecutionTimeLimit>PT0S</ExecutionTimeLimit><Priority>7</Priority><RestartOnFailure><Interval>PT1M</Interval><Count>3</Count></RestartOnFailure></Settings>\r\n" +
                "  <Actions Context=\"Author\"><Exec><Command>" + cmd + "</Command><Arguments>--minimized</Arguments></Exec></Actions>\r\n" +
                "</Task>\r\n";
        }

        private static int RunSchtasks(string arguments, out string output)
        {
            ProcessStartInfo psi = new ProcessStartInfo("schtasks.exe", arguments);
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            using (Process p = Process.Start(psi))
            {
                string stdout = p.StandardOutput.ReadToEnd();
                string stderr = p.StandardError.ReadToEnd();
                p.WaitForExit();
                output = string.IsNullOrEmpty(stderr) ? stdout : (stdout + "\r\n" + stderr);
                return p.ExitCode;
            }
        }

        private static string LastLine(string text)
        {
            if (string.IsNullOrEmpty(text)) return "未知错误";
            string[] lines = text.Replace("\r", "").Split('\n');
            for (int i = lines.Length - 1; i >= 0; i--)
            {
                string s = lines[i].Trim();
                if (s.Length > 0) return s;
            }
            return "未知错误";
        }
    }

    internal sealed class SetupForm : Form
    {
        private static string L(string zh, string en) { return InstallerLang.IsEnglish ? en : zh; }

        private readonly float scale;
        private readonly TextBox txtDir;
        private readonly Button btnBrowse;
        private readonly Button btnInstall;
        private readonly Button btnCancel;
        private readonly CheckBox chkDesktop;
        private readonly CheckBox chkStartMenu;
        private readonly CheckBox chkStartup;
        private readonly CheckBox chkLaunch;
        private readonly Label lblStatus;
        private readonly ProgressBar progress;
        private bool busy;

        public SetupForm()
        {
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) scale = g.DpiX / 96f;
            Text = L("MemOpt Lite 安装程序", "MemOpt Lite Setup");
            ClientSize = S(524, 430);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(246, 248, 253);
            Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            Panel header = new Panel();
            header.Location = new Point(0, 0);
            header.Size = S(524, 96);
            header.Paint += PaintHeader;
            Controls.Add(header);

            Label lblPath = MakeLabel(L("安装位置", "Install location"), 24, 114, 200, 22);
            txtDir = new TextBox();
            txtDir.Location = P(24, 138);
            txtDir.Size = S(382, 30);
            txtDir.Text = InstallOptions.DefaultDir();
            txtDir.Font = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Regular, GraphicsUnit.Point);
            Controls.Add(txtDir);
            btnBrowse = MakeButton(L("浏览…", "Browse…"), 416, 137, 84, 32);
            btnBrowse.Click += delegate
            {
                using (FolderBrowserDialog dlg = new FolderBrowserDialog())
                {
                    dlg.Description = L("选择 MemOpt Lite 的安装文件夹", "Choose the folder to install MemOpt Lite into");
                    dlg.ShowNewFolderButton = true;
                    string cur = txtDir.Text.Trim();
                    try { if (cur.Length > 0 && Directory.Exists(Path.GetDirectoryName(cur))) dlg.SelectedPath = Path.GetDirectoryName(cur); } catch { }
                    if (dlg.ShowDialog(this) == DialogResult.OK) txtDir.Text = dlg.SelectedPath;
                }
            };

            chkDesktop = MakeCheck(L("创建桌面快捷方式", "Create a desktop shortcut"), 24, 184, true);
            chkStartMenu = MakeCheck(L("创建开始菜单快捷方式", "Create a Start Menu shortcut"), 24, 210, true);
            chkStartup = MakeCheck(L("开机自动启动（管理员权限，后台静默运行）", "Start automatically at sign-in (admin, hidden in tray)"), 24, 236, true);
            chkLaunch = MakeCheck(L("安装完成后立即启动 MemOptLite", "Launch MemOpt Lite after installation"), 24, 262, true);

            Label note = MakeLabel(L("安装不会覆盖已有的 MemOptLiteSetting.ini 与鸣谢名单。", "Existing MemOptLiteSetting.ini and credits list are preserved."), 24, 298, 476, 20);
            note.ForeColor = Color.FromArgb(96, 108, 130);
            note.Font = new Font("Microsoft YaHei UI", 8.5F, FontStyle.Regular, GraphicsUnit.Point);
            Label note2 = MakeLabel(L("程序基于 .NET Framework 4.x；卸载时退出程序并删除安装目录及快捷方式即可。", "Requires .NET Framework 4.x. Uninstall: delete the app folder and shortcuts."), 24, 320, 476, 20);
            note2.ForeColor = Color.FromArgb(96, 108, 130);
            note2.Font = new Font("Microsoft YaHei UI", 8.5F, FontStyle.Regular, GraphicsUnit.Point);

            lblStatus = MakeLabel(L("准备就绪，点击“安装”开始。", "Ready. Click Install to begin."), 24, 350, 476, 22);
            lblStatus.ForeColor = Color.FromArgb(55, 70, 98);
            progress = new ProgressBar();
            progress.Location = P(24, 376);
            progress.Size = S(476, 12);
            progress.Style = ProgressBarStyle.Continuous;
            progress.Maximum = 100;
            progress.Value = 0;
            Controls.Add(progress);

            btnInstall = MakeButton(L("安装", "Install"), 300, 394, 104, 34);
            btnInstall.BackColor = Color.FromArgb(79, 112, 214);
            btnInstall.ForeColor = Color.White;
            btnInstall.FlatStyle = FlatStyle.Flat;
            btnInstall.FlatAppearance.BorderSize = 0;
            btnInstall.Click += delegate { StartInstall(); };
            btnCancel = MakeButton(L("取消", "Cancel"), 414, 394, 86, 34);
            btnCancel.Click += delegate { if (!busy) Close(); };
        }

        private void PaintHeader(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = ((Panel)sender).ClientRectangle;
            using (LinearGradientBrush br = new LinearGradientBrush(r, Color.FromArgb(24, 57, 80), Color.FromArgb(14, 32, 50), 20f))
                g.FillRectangle(br, r);
            Color c1 = Color.FromArgb(120, 235, 220);
            Color c2 = Color.FromArgb(120, 170, 245);
            using (SolidBrush b = new SolidBrush(Color.FromArgb(55, c1))) g.FillEllipse(b, R(340, -70, 250, 250));
            using (SolidBrush b = new SolidBrush(Color.FromArgb(42, c2))) g.FillEllipse(b, R(430, 30, 170, 170));
            try
            {
                using (Icon ic = Icon.ExtractAssociatedIcon(Application.ExecutablePath))
                using (Bitmap bmp = ic.ToBitmap())
                    g.DrawImage(bmp, R(24, 22, 52, 52));
            }
            catch { }
            using (Font tf = new Font("Microsoft YaHei UI", 17F, FontStyle.Bold, GraphicsUnit.Point))
            using (SolidBrush tb = new SolidBrush(Color.White))
                g.DrawString(L("MemOpt Lite 安装程序", "MemOpt Lite Setup"), tf, tb, P(90, 20));
            using (Font sf = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point))
            using (SolidBrush sb = new SolidBrush(Color.FromArgb(190, 225, 242, 250)))
                g.DrawString(L("极简内存优化工具 · Lite v1.0.0", "Minimal memory optimizer · Lite v1.0.0"), sf, sb, P(92, 54));
        }

        private Label MakeLabel(string text, int x, int y, int w, int h)
        {
            Label l = new Label();
            l.Text = text;
            l.AutoSize = false;
            l.Location = P(x, y);
            l.Size = S(w, h);
            l.BackColor = Color.Transparent;
            l.TextAlign = ContentAlignment.MiddleLeft;
            Controls.Add(l);
            return l;
        }

        private Button MakeButton(string text, int x, int y, int w, int h)
        {
            Button b = new Button();
            b.Text = text;
            b.Location = P(x, y);
            b.Size = S(w, h);
            b.UseVisualStyleBackColor = true;
            Controls.Add(b);
            return b;
        }

        private CheckBox MakeCheck(string text, int x, int y, bool isChecked)
        {
            CheckBox c = new CheckBox();
            c.Text = text;
            c.Checked = isChecked;
            c.AutoSize = true;
            c.Location = P(x, y);
            c.BackColor = Color.Transparent;
            Controls.Add(c);
            return c;
        }

        private Point P(int x, int y) { return new Point((int)Math.Round(x * scale), (int)Math.Round(y * scale)); }
        private Size S(int w, int h) { return new Size((int)Math.Round(w * scale), (int)Math.Round(h * scale)); }
        private Rectangle R(int x, int y, int w, int h) { return new Rectangle(P(x, y), S(w, h)); }

        private void StartInstall()
        {
            if (busy) return;
            InstallOptions o = new InstallOptions();
            o.TargetDir = txtDir.Text.Trim();
            o.DesktopShortcut = chkDesktop.Checked;
            o.StartMenuShortcut = chkStartMenu.Checked;
            o.Startup = chkStartup.Checked;
            o.Launch = chkLaunch.Checked;
            o.KillRunning = true;
            busy = true;
            btnInstall.Enabled = false;
            btnCancel.Enabled = false;
            btnBrowse.Enabled = false;
            txtDir.Enabled = false;
            chkDesktop.Enabled = false;
            chkStartMenu.Enabled = false;
            chkStartup.Enabled = false;
            chkLaunch.Enabled = false;
            progress.Value = 0;
            lblStatus.Text = L("正在准备安装…", "Preparing installation…");

            Thread t = new Thread(delegate()
            {
                string err;
                bool ok = InstallerEngine.Install(o, delegate(int p, string msg)
                {
                    try
                    {
                        BeginInvoke((MethodInvoker)delegate
                        {
                            progress.Value = Math.Max(0, Math.Min(100, p));
                            lblStatus.Text = msg;
                        });
                    }
                    catch { }
                }, out err);
                try { BeginInvoke((MethodInvoker)delegate { Finish(ok, err, o); }); }
                catch { }
            });
            t.IsBackground = true;
            t.Start();
        }

        private void Finish(bool ok, string err, InstallOptions o)
        {
            busy = false;
            if (ok)
            {
                progress.Value = 100;
                lblStatus.Text = L("安装完成。", "Installation complete.");
                string doneText = InstallerLang.IsEnglish
                    ? "MemOpt Lite was installed to:\n" + Path.GetFullPath(o.TargetDir)
                        + "\n\n" + (o.Startup ? "Auto-start at sign-in is enabled (admin, hidden)." : "Auto-start at sign-in is disabled.")
                        + "\n" + (o.DesktopShortcut ? "Desktop shortcut created." : "Desktop shortcut not created.")
                        + "\n" + (o.Launch ? "MemOpt Lite has been launched; look for its tray icon." : "Start MemOpt Lite from the desktop or Start Menu.")
                    : "MemOpt Lite 已成功安装到：\n" + Path.GetFullPath(o.TargetDir)
                        + "\n\n" + (o.Startup ? "已注册开机自动启动（管理员权限、后台静默运行）。" : "未启用开机自动启动。")
                        + "\n" + (o.DesktopShortcut ? "已创建桌面快捷方式。" : "未创建桌面快捷方式。")
                        + "\n" + (o.Launch ? "已启动 MemOpt Lite，可在系统托盘找到它。" : "可从桌面或开始菜单启动 MemOpt Lite。");
                MessageBox.Show(this, doneText, L("MemOpt Lite 安装完成", "MemOpt Lite Setup complete"),
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                Close();
                return;
            }
            lblStatus.Text = L("安装失败：", "Installation failed: ") + err;
            MessageBox.Show(this, L("安装过程中出现问题：\n", "The installer encountered a problem:\n") + err,
                L("MemOpt Lite 安装失败", "MemOpt Lite Setup failed"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            btnInstall.Enabled = true;
            btnCancel.Enabled = true;
            btnBrowse.Enabled = true;
            txtDir.Enabled = true;
            chkDesktop.Enabled = true;
            chkStartMenu.Enabled = true;
            chkStartup.Enabled = true;
            chkLaunch.Enabled = true;
        }
    }

    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            InstallOptions o = new InstallOptions();
            bool silent = false;
            bool languageChosen = false;
            foreach (string raw in args)
            {
                string a = (raw ?? "").Trim();
                if (a == "--silent" || a == "/S" || a == "-silent") silent = true;
                else if (a == "--no-desktop") o.DesktopShortcut = false;
                else if (a == "--no-startmenu") o.StartMenuShortcut = false;
                else if (a == "--no-startup") o.Startup = false;
                else if (a == "--no-launch") o.Launch = false;
                else if (a == "--no-kill") o.KillRunning = false;
                else if (a.StartsWith("--dir=", StringComparison.OrdinalIgnoreCase)) o.TargetDir = a.Substring(6).Trim('"');
                else if (a.StartsWith("--lang=", StringComparison.OrdinalIgnoreCase))
                {
                    InstallerLang.Set(a.Substring(7).Trim('"'));
                    languageChosen = true;
                }
            }
            o.Silent = silent;
            if (silent)
            {
                string err;
                bool ok = InstallerEngine.Install(o, delegate(int p, string m) { Console.WriteLine(p + "% " + m); }, out err);
                if (!ok) Console.Error.WriteLine("INSTALL FAILED: " + err);
                return ok ? 0 : 1;
            }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            if (!languageChosen)
            {
                using (LanguageForm lang = new LanguageForm())
                {
                    if (lang.ShowDialog() != DialogResult.OK) return 0;
                }
            }
            Application.Run(new SetupForm());
            return 0;
        }
    }
}
