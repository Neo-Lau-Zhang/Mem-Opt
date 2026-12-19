// 全局快捷键：使用 RegisterHotKey 注册，隐藏窗口接收 WM_HOTKEY。
// 注册失败时恢复之前可用的快捷键，避免出现部分生效。
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace MemOpt
{
    internal sealed class HotkeyManager : NativeWindow, IDisposable
    {
        private const int WM_HOTKEY = 0x0312;
        private const uint MOD_ALT = 0x0001;
        private const uint MOD_CONTROL = 0x0002;
        private const uint MOD_SHIFT = 0x0004;
        private const uint MOD_WIN = 0x0008;
        private const uint MOD_NOREPEAT = 0x4000;
        private const int HOTKEY_OPTIMIZE = 0x4D4F; // 'MO'
        private const int HOTKEY_PAUSE = 0x4D50;    // 'MP'
        private bool created;
        private bool optimizeRegistered;
        private bool pauseRegistered;

        public event Action OptimizePressed;
        public event Action PausePressed;
        public string ActiveOptimize { get; private set; }
        public string ActivePause { get; private set; }
        public string LastError { get; private set; }
        public bool IsRegistered { get { return optimizeRegistered || pauseRegistered; } }

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        public HotkeyManager()
        {
            ActiveOptimize = "";
            ActivePause = "";
        }

        private void EnsureHandle()
        {
            if (created) return;
            CreateHandle(new CreateParams());
            created = true;
        }

        public bool Register(string optimizeText, string pauseText, out string error)
        {
            EnsureHandle();
            error = null;
            LastError = null;
            string oldOptimize = ActiveOptimize;
            string oldPause = ActivePause;

            // 先判断格式，避免明显错误时卸载掉原本可用的快捷键。
            uint om = 0, ok = 0, pm = 0, pk = 0;
            string formatError;
            bool hasOptimize = !string.IsNullOrEmpty((optimizeText ?? "").Trim());
            bool hasPause = !string.IsNullOrEmpty((pauseText ?? "").Trim());
            if (hasOptimize && !TryParse(optimizeText, out om, out ok, out formatError))
            {
                error = Loc.Fmt("立即优化快捷键无效：{0}", Loc.T(formatError));
                LastError = error;
                return false;
            }
            if (hasPause && !TryParse(pauseText, out pm, out pk, out formatError))
            {
                error = Loc.Fmt("暂停/恢复快捷键无效：{0}", Loc.T(formatError));
                LastError = error;
                return false;
            }
            if (hasOptimize && hasPause)
            {
                bool sameVk = ok == pk;
                // 修饰键的重复判定：如果键值相同，必须是完全相同的组合才算冲突。
                if (sameVk && om == pm)
                {
                    error = Loc.T("两个全局快捷键不能相同。");
                    LastError = error;
                    return false;
                }
            }

            // 目标组合与当前已经成功注册的组合完全一致时直接复用，
            // 不再先注销再注册：这既避免无意义的系统调用，也避免重复应用设置时与自身冲突（错误 1409）。
            string normalizedOpt = hasOptimize ? Format(om, ok) : "";
            string normalizedPause = hasPause ? Format(pm, pk) : "";
            bool sameAsActive =
                string.Equals(normalizedOpt, ActiveOptimize ?? "", StringComparison.OrdinalIgnoreCase) &&
                string.Equals(normalizedPause, ActivePause ?? "", StringComparison.OrdinalIgnoreCase) &&
                (normalizedOpt.Length == 0 || optimizeRegistered) &&
                (normalizedPause.Length == 0 || pauseRegistered);
            if (sameAsActive)
            {
                error = null;
                LastError = null;
                return true;
            }

            UnregisterAllInternal();
            bool newOpt = false, newPause = false;
            if (hasOptimize)
            {
                newOpt = RegisterHotKey(Handle, HOTKEY_OPTIMIZE, om | MOD_NOREPEAT, ok);
                if (!newOpt)
                {
                    int err = Marshal.GetLastWin32Error();
                    Restore(oldOptimize, oldPause);
                    error = Loc.Fmt("立即优化快捷键 {0} 注册失败：可能已被其他程序占用（错误 {1}）。", optimizeText, err);
                    LastError = error;
                    return false;
                }
            }
            if (hasPause)
            {
                newPause = RegisterHotKey(Handle, HOTKEY_PAUSE, pm | MOD_NOREPEAT, pk);
                if (!newPause)
                {
                    int err = Marshal.GetLastWin32Error();
                    if (newOpt) UnregisterHotKey(Handle, HOTKEY_OPTIMIZE);
                    Restore(oldOptimize, oldPause);
                    error = Loc.Fmt("暂停/恢复快捷键 {0} 注册失败：可能已被其他程序占用（错误 {1}）。", pauseText, err);
                    LastError = error;
                    return false;
                }
            }
            optimizeRegistered = newOpt;
            pauseRegistered = newPause;
            ActiveOptimize = hasOptimize ? Format(om, ok) : "";
            ActivePause = hasPause ? Format(pm, pk) : "";
            return true;
        }

        private void Restore(string oldOptimize, string oldPause)
        {
            optimizeRegistered = false;
            pauseRegistered = false;
            uint om, ok, pm, pk;
            string e;
            if (!string.IsNullOrEmpty(oldOptimize) && TryParse(oldOptimize, out om, out ok, out e))
            {
                if (RegisterHotKey(Handle, HOTKEY_OPTIMIZE, om | MOD_NOREPEAT, ok)) optimizeRegistered = true;
            }
            if (!string.IsNullOrEmpty(oldPause) && TryParse(oldPause, out pm, out pk, out e))
            {
                if (RegisterHotKey(Handle, HOTKEY_PAUSE, pm | MOD_NOREPEAT, pk)) pauseRegistered = true;
            }
        }

        public void UnregisterAll()
        {
            UnregisterAllInternal();
            ActiveOptimize = "";
            ActivePause = "";
        }

        private void UnregisterAllInternal()
        {
            if (!created) return;
            if (optimizeRegistered) { UnregisterHotKey(Handle, HOTKEY_OPTIMIZE); optimizeRegistered = false; }
            if (pauseRegistered) { UnregisterHotKey(Handle, HOTKEY_PAUSE); pauseRegistered = false; }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_HOTKEY && m.WParam != IntPtr.Zero)
            {
                int id = m.WParam.ToInt32();
                if (id == HOTKEY_OPTIMIZE)
                {
                    Action a = OptimizePressed;
                    if (a != null) a();
                }
                else if (id == HOTKEY_PAUSE)
                {
                    Action a = PausePressed;
                    if (a != null) a();
                }
            }
            base.WndProc(ref m);
        }

        public void Dispose()
        {
            UnregisterAllInternal();
            if (created)
            {
                DestroyHandle();
                created = false;
            }
        }

        public static bool TryParse(string text, out uint modifiers, out uint vk, out string error)
        {
            modifiers = 0;
            vk = 0;
            error = "";
            string s = (text ?? "").Trim();
            if (s.Length == 0)
            {
                error = "快捷键不能为空。";
                return false;
            }
            string[] parts = s.Split(new char[] { '+' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 2)
            {
                error = "快捷键至少需要 Ctrl、Alt、Shift 或 Win 中的一个修饰键。";
                return false;
            }
            for (int i = 0; i < parts.Length; i++)
            {
                string t = parts[i].Trim().ToLowerInvariant();
                if (t.Length == 0)
                {
                    error = "快捷键格式不正确。";
                    return false;
                }
                bool isLast = i == parts.Length - 1;
                if (!isLast)
                {
                    if (t == "ctrl" || t == "control") { modifiers |= MOD_CONTROL; continue; }
                    if (t == "alt") { modifiers |= MOD_ALT; continue; }
                    if (t == "shift") { modifiers |= MOD_SHIFT; continue; }
                    if (t == "win" || t == "windows" || t == "meta" || t == "super") { modifiers |= MOD_WIN; continue; }
                    error = "快捷键格式不正确。";
                    return false;
                }
                Keys key;
                if (t.Length == 1)
                {
                    char c = char.ToUpperInvariant(t[0]);
                    if (c >= 'A' && c <= 'Z') { vk = (uint)c; modifiers |= 0; continue; }
                    if (c >= '0' && c <= '9') { vk = (uint)c; continue; }
                }
                string mapped = MapKeyName(t);
                if (mapped == null || !Enum.TryParse<Keys>(mapped, true, out key) || key == Keys.None)
                {
                    error = "不支持的按键名称。";
                    return false;
                }
                vk = (uint)key;
            }
            if (modifiers == 0)
            {
                error = "快捷键至少需要 Ctrl、Alt、Shift 或 Win 中的一个修饰键。";
                return false;
            }
            if (vk == 0)
            {
                error = "快捷键格式不正确。";
                return false;
            }
            return true;
        }

        private static string MapKeyName(string t)
        {
            switch (t)
            {
                case "space": case "spacebar": return "Space";
                case "enter": case "return": return "Return";
                case "esc": case "escape": return "Escape";
                case "tab": return "Tab";
                case "backspace": case "back": return "Back";
                case "del": case "delete": return "Delete";
                case "ins": case "insert": return "Insert";
                case "home": return "Home";
                case "end": return "End";
                case "pgup": case "pageup": return "PageUp";
                case "pgdn": case "pagedown": return "PageDown";
                case "up": return "Up";
                case "down": return "Down";
                case "left": return "Left";
                case "right": return "Right";
                case "prtsc": case "printscreen": return "PrintScreen";
                case "pause": case "break": return "Pause";
                case "capslock": return "Capital";
                case "numlock": return "NumLock";
                case "scrolllock": return "Scroll";
                case ",": case "comma": return "Oemcomma";
                case ".": case "period": return "OemPeriod";
                case "-": case "minus": return "OemMinus";
                case "=": case "equals": return "Oemplus";
                case "/": case "slash": return "OemQuestion";
                case ";": case "semicolon": return "Oem1";
                case "'": case "quote": return "Oem7";
                case "[": case "lbracket": return "Oem4";
                case "]": case "rbracket": return "Oem6";
                case "`": case "backquote": return "Oem3";
                case "\\": case "backslash": return "Oem5";
            }
            if (t.Length >= 2 && t[0] == 'f')
            {
                int n;
                if (int.TryParse(t.Substring(1), NumberStyles.Integer, CultureInfo.InvariantCulture, out n) && n >= 1 && n <= 24)
                    return "F" + n.ToString(CultureInfo.InvariantCulture);
            }
            return t;
        }

        public static string Format(uint mods, uint vk)
        {
            List<string> parts = new List<string>();
            if ((mods & MOD_CONTROL) != 0) parts.Add("Ctrl");
            if ((mods & MOD_ALT) != 0) parts.Add("Alt");
            if ((mods & MOD_SHIFT) != 0) parts.Add("Shift");
            if ((mods & MOD_WIN) != 0) parts.Add("Win");
            Keys key = (Keys)vk;
            string name;
            if (vk >= 'A' && vk <= 'Z') name = ((char)vk).ToString();
            else if (vk >= '0' && vk <= '9') name = ((char)vk).ToString();
            else if (key == Keys.Return) name = "Enter";
            else if (key == Keys.Escape) name = "Esc";
            else if (key == Keys.Back) name = "Backspace";
            else if (key == Keys.Delete) name = "Delete";
            else if (key == Keys.Insert) name = "Insert";
            else if (key == Keys.Up) name = "Up";
            else if (key == Keys.Down) name = "Down";
            else if (key == Keys.Left) name = "Left";
            else if (key == Keys.Right) name = "Right";
            else if (key == Keys.Capital) name = "CapsLock";
            else if (key == Keys.NumLock) name = "NumLock";
            else if (key == Keys.Scroll) name = "ScrollLock";
            else name = key.ToString();
            parts.Add(name);
            return string.Join("+", parts.ToArray());
        }
    }
}
