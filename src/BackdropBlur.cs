// 真实背景模糊：Windows 的 DWM 只能模糊“窗口后方”的内容，因此这里用一个
// 完全透明、无边框、不抢焦点的辅助窗口紧贴主窗口客户区后方，开启系统级
// Blur Behind。主窗口保留原有的半透明层级，于是透出来的不再是被遮挡的
// 清晰文字，而是已经模糊的桌面/后方窗口；关闭磨砂或透明度为 0 时自动隐藏。
using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace MemOpt
{
    internal static class NativeGlass
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct AccentPolicy
        {
            public int AccentState;
            public int AccentFlags;
            public int GradientColor;
            public int AnimationId;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct WindowCompositionAttributeData
        {
            public int Attribute;
            public IntPtr Data;
            public int SizeOfData;
        }

        [DllImport("user32.dll")]
        private static extern int SetWindowCompositionAttribute(IntPtr hwnd, ref WindowCompositionAttributeData data);

        [DllImport("user32.dll", SetLastError = true)]
        internal static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint flags);

        private const int WcaAccentPolicy = 19;
        private const int AccentEnableBlurBehind = 3;
        private const int AccentDisabled = 0;

        /// <summary>开启系统级背景模糊（不带系统颗粒纹理）。失败时返回 false。</summary>
        public static bool EnableBlurBehind(IntPtr handle)
        {
            return SetAccent(handle, AccentEnableBlurBehind);
        }

        public static void DisableBlurBehind(IntPtr handle)
        {
            SetAccent(handle, AccentDisabled);
        }

        private static bool SetAccent(IntPtr handle, int state)
        {
            if (handle == IntPtr.Zero) return false;
            AccentPolicy policy = new AccentPolicy();
            policy.AccentState = state;
            policy.AccentFlags = 0;
            policy.GradientColor = 0;
            policy.AnimationId = 0;
            int size = Marshal.SizeOf(typeof(AccentPolicy));
            IntPtr ptr = Marshal.AllocHGlobal(size);
            try
            {
                Marshal.StructureToPtr(policy, ptr, false);
                WindowCompositionAttributeData data = new WindowCompositionAttributeData();
                data.Attribute = WcaAccentPolicy;
                data.Data = ptr;
                data.SizeOfData = size;
                return SetWindowCompositionAttribute(handle, ref data) != 0;
            }
            catch
            {
                // 旧版 Windows 没有该入口，退回原有的半透明表现。
                return false;
            }
            finally
            {
                Marshal.FreeHGlobal(ptr);
            }
        }
    }

    /// <summary>位于主窗体/设置窗体客户区后方的透明模糊层。</summary>
    internal sealed class BlurBackdrop : Form
    {
        private static readonly Color KeyColor = Color.FromArgb(255, 1, 2, 3);
        private const uint SwpNoActivate = 0x0010;
        private const uint SwpShowWindow = 0x0040;

        private bool blurReady;
        private bool unavailable;
        private float strength = 1f;

        public BlurBackdrop()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            BackColor = KeyColor;
            TransparencyKey = KeyColor;
            AutoScaleMode = AutoScaleMode.None;
            ControlBox = false;
            MinimizeBox = false;
            MaximizeBox = false;
            ShowIcon = false;
            Text = "";
        }

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                // 工具窗口 + 不激活，不出现在任务栏和 Alt+Tab 中。
                cp.ExStyle |= 0x00000080 | 0x08000000;
                return cp;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            blurReady = NativeGlass.EnableBlurBehind(Handle);
            ApplyStrength();
        }

        /// <summary>磨砂强度 0..1：数值越小，模糊层越淡，透出的清晰背景越多。</summary>
        public float Strength
        {
            get { return strength; }
            set
            {
                float v = Math.Max(0f, Math.Min(1f, value));
                if (Math.Abs(v - strength) < 0.002f) return;
                strength = v;
                ApplyStrength();
            }
        }

        private void ApplyStrength()
        {
            if (!IsHandleCreated) return;
            // 让辅助模糊层自身也随磨砂程度变淡，形成“清晰背景 + 模糊背景”的柔和混合。
            double op = Math.Max(0.02, Math.Min(1.0, (double)strength));
            if (Math.Abs(Opacity - op) > 0.001) Opacity = op;
        }

        /// <summary>把模糊层精确放到 owner 客户区的正后方并显示；不适合显示时自动隐藏。</summary>
        public void SyncBehind(Form owner)
        {
            if (owner == null || !owner.IsHandleCreated || !owner.Visible ||
                owner.WindowState == FormWindowState.Minimized)
            {
                HideBackdrop();
                return;
            }
            if (unavailable) return;

            // 访问 Handle 会触发生成窗口句柄，并在 OnHandleCreated 中开启系统模糊。
            IntPtr self = Handle;
            if (!blurReady)
            {
                unavailable = true;
                HideBackdrop();
                return;
            }

            Rectangle screen = owner.RectangleToScreen(owner.ClientRectangle);
            if (screen.Width <= 0 || screen.Height <= 0)
            {
                HideBackdrop();
                return;
            }
            if (!Visible)
            {
                Bounds = screen;
                Show();
            }
            else if (Bounds != screen)
            {
                Bounds = screen;
            }
            // hWndInsertAfter = owner.Handle：放到 owner 的正下方，并保持不抢焦点。
            NativeGlass.SetWindowPos(self, owner.Handle, screen.X, screen.Y, screen.Width, screen.Height,
                SwpNoActivate | SwpShowWindow);
        }

        public void HideBackdrop()
        {
            if (Visible) Hide();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && IsHandleCreated)
            {
                NativeGlass.DisableBlurBehind(Handle);
            }
            base.Dispose(disposing);
        }
    }
}
