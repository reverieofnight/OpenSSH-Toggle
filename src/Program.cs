using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.ServiceProcess;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("OpenSSH 服务开关")]
[assembly: AssemblyDescription("管理本机 Windows OpenSSH Server：一键开启或关闭 sshd 服务，并可独立设置是否随 Windows 开机自启。")]
[assembly: AssemblyProduct("OpenSSH 服务开关")]
[assembly: AssemblyCompany("RainyNight")]
[assembly: AssemblyCopyright("Copyright © 2026 RainyNight")]
[assembly: AssemblyVersion("1.4.2.0")]
[assembly: AssemblyFileVersion("1.4.2.0")]
[assembly: AssemblyInformationalVersion("1.4.2")]
[assembly: ComVisible(false)]

namespace OpenSshToggle
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new ToggleForm());
        }
    }

    internal sealed class ServiceInfo
    {
        public bool Installed;
        public ServiceControllerStatus Status;
        public int StartValue;
    }

    internal sealed class ToggleSwitch : CheckBox
    {
        private static readonly Color OnColor = Color.FromArgb(22, 163, 74);
        private static readonly Color OffColor = Color.FromArgb(148, 163, 184);

        public ToggleSwitch()
        {
            Appearance = Appearance.Button;
            AutoSize = false;
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.SupportsTransparentBackColor,
                true);
            Cursor = Cursors.Hand;
        }

        protected override void OnCheckedChanged(EventArgs e)
        {
            base.OnCheckedChanged(e);
            Invalidate();
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Cursor = Enabled ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            Invalidate();
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            RectangleF track = new RectangleF(1F, 1F, Width - 2F, Height - 2F);
            float radius = track.Height / 2F;
            Color trackColor = Checked ? OnColor : OffColor;
            if (!Enabled)
            {
                trackColor = Checked ? Color.FromArgb(134, 190, 157) : Color.FromArgb(203, 213, 225);
            }

            using (GraphicsPath path = RoundRect(track, radius))
            {
                using (SolidBrush brush = new SolidBrush(trackColor))
                {
                    g.FillPath(brush, path);
                }
                if (Focused)
                {
                    using (Pen focusPen = new Pen(Color.FromArgb(59, 130, 246), Math.Max(1.5F, Width / 32F)))
                    {
                        g.DrawPath(focusPen, path);
                    }
                }
            }

            float gap = Math.Max(2.5F, Height / 10F);
            float knob = track.Height - 2F * gap;
            float knobX = Checked ? track.Right - gap - knob : track.Left + gap;
            float knobY = track.Top + gap;
            using (SolidBrush knobShadow = new SolidBrush(Color.FromArgb(32, 15, 23, 42)))
            {
                g.FillEllipse(knobShadow, knobX, knobY + 1.2F, knob, knob);
            }
            using (SolidBrush knobBrush = new SolidBrush(Color.White))
            {
                g.FillEllipse(knobBrush, knobX, knobY, knob, knob);
            }
        }

        internal static GraphicsPath RoundRect(RectangleF rect, float radius)
        {
            float diameter = radius * 2F;
            GraphicsPath path = new GraphicsPath();
            path.AddArc(rect.X, rect.Y, diameter, diameter, 180F, 90F);
            path.AddArc(rect.Right - diameter, rect.Y, diameter, diameter, 270F, 90F);
            path.AddArc(rect.Right - diameter, rect.Bottom - diameter, diameter, diameter, 0F, 90F);
            path.AddArc(rect.X, rect.Bottom - diameter, diameter, diameter, 90F, 90F);
            path.CloseFigure();
            return path;
        }
    }

    internal sealed class BrandMark : Control
    {
        private readonly Color pageBack;

        public BrandMark(Color pageBack)
        {
            this.pageBack = pageBack;
            BackColor = pageBack;
            TabStop = false;
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(pageBack);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            float size = Math.Min(Width, Height);
            float pad = size * 0.03125F;
            RectangleF tile = new RectangleF(pad, pad, size - 2F * pad, size - 2F * pad);
            using (GraphicsPath path = ToggleSwitch.RoundRect(tile, tile.Width * 0.211F))
            using (LinearGradientBrush fill = new LinearGradientBrush(tile, Color.FromArgb(37, 99, 235), Color.FromArgb(13, 148, 136), 45F))
            {
                g.FillPath(fill, path);
            }

            float stroke = size * 0.09375F;
            using (Pen pen = new Pen(Color.White, stroke))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                RectangleF arc = new RectangleF(size * 0.266F, size * 0.320F, size * 0.469F, size * 0.469F);
                g.DrawArc(pen, arc, -55F, 290F);
                g.DrawLine(pen, size * 0.5F, size * 0.211F, size * 0.5F, size * 0.523F);
            }
        }
    }

    internal sealed class RoundedPanel : Panel
    {
        private Color fillColor = Color.White;
        private Color borderColor = Color.FromArgb(226, 232, 240);
        private int radius = 16;

        public RoundedPanel()
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);
            TabStop = false;
        }

        public Color FillColor
        {
            get { return fillColor; }
            set { fillColor = value; Invalidate(); }
        }

        public Color BorderColor
        {
            get { return borderColor; }
            set { borderColor = value; Invalidate(); }
        }

        public int Radius
        {
            get { return radius; }
            set { radius = value; Invalidate(); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            RectangleF rect = new RectangleF(0.5F, 0.5F, Width - 1F, Height - 1F);
            using (GraphicsPath path = ToggleSwitch.RoundRect(rect, radius))
            using (SolidBrush fill = new SolidBrush(fillColor))
            using (Pen border = new Pen(borderColor, 1F))
            {
                g.FillPath(fill, path);
                g.DrawPath(border, path);
            }
        }
    }

    internal sealed class StatusDot : Control
    {
        private Color dotColor = Color.FromArgb(148, 163, 184);

        public StatusDot()
        {
            TabStop = false;
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);
        }

        public Color DotColor
        {
            get { return dotColor; }
            set { dotColor = value; Invalidate(); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float core = Math.Min(Width, Height) * 0.46F;
            float glow = Math.Min(Width, Height);
            using (SolidBrush halo = new SolidBrush(Color.FromArgb(42, dotColor)))
            {
                g.FillEllipse(halo, (Width - glow) / 2F, (Height - glow) / 2F, glow, glow);
            }
            using (SolidBrush solid = new SolidBrush(dotColor))
            {
                g.FillEllipse(solid, (Width - core) / 2F, (Height - core) / 2F, core, core);
            }
        }
    }

    internal sealed class RoundedButton : Button
    {
        private bool hovering;
        private bool pressing;
        private int cornerRadius = 12;

        public RoundedButton()
        {
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            UseVisualStyleBackColor = false;
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);
        }

        public int CornerRadius
        {
            get { return cornerRadius; }
            set { cornerRadius = value; Invalidate(); }
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            if (!Enabled)
            {
                hovering = false;
                pressing = false;
            }
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            hovering = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            hovering = false;
            pressing = false;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs mevent)
        {
            base.OnMouseDown(mevent);
            if (mevent.Button == MouseButtons.Left)
            {
                pressing = true;
                Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs mevent)
        {
            base.OnMouseUp(mevent);
            pressing = false;
            Invalidate();
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            Invalidate();
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            Graphics g = pevent.Graphics;
            g.Clear(Parent != null ? Parent.BackColor : SystemColors.Control);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color fill = BackColor;
            if (Enabled)
            {
                if (pressing)
                {
                    fill = FlatAppearance.MouseDownBackColor;
                }
                else if (hovering)
                {
                    fill = FlatAppearance.MouseOverBackColor;
                }
            }

            RectangleF bounds = new RectangleF(0F, 0F, Width, Height);
            using (GraphicsPath path = ToggleSwitch.RoundRect(bounds, cornerRadius))
            using (SolidBrush brush = new SolidBrush(fill))
            {
                g.FillPath(brush, path);
                if (Focused && Enabled)
                {
                    RectangleF ring = RectangleF.Inflate(bounds, -2.5F, -2.5F);
                    using (GraphicsPath ringPath = ToggleSwitch.RoundRect(ring, Math.Max(1F, cornerRadius - 2.5F)))
                    using (Pen focus = new Pen(Color.FromArgb(150, 255, 255, 255), 1.5F))
                    {
                        g.DrawPath(focus, ringPath);
                    }
                }
            }

            TextRenderer.DrawText(
                g,
                Text,
                Font,
                ClientRectangle,
                Enabled ? ForeColor : Color.White,
                TextFormatFlags.HorizontalCenter |
                TextFormatFlags.VerticalCenter |
                TextFormatFlags.SingleLine |
                TextFormatFlags.NoPadding |
                TextFormatFlags.EndEllipsis);
        }
    }

    internal sealed class ToggleForm : Form
    {
        private const string ServiceName = "sshd";
        private const string ServiceRegistryPath = @"SYSTEM\CurrentControlSet\Services\sshd";
        private static readonly TimeSpan OperationTimeout = TimeSpan.FromSeconds(30);

        private static readonly Color PageBack = Color.FromArgb(243, 246, 250);
        private static readonly Color Ink = Color.FromArgb(15, 23, 42);
        private static readonly Color Muted = Color.FromArgb(100, 116, 139);
        private static readonly Color Silent = Color.FromArgb(148, 163, 184);
        private static readonly Color CardBorder = Color.FromArgb(226, 232, 240);
        private static readonly Color White = Color.White;
        private static readonly Color Green = Color.FromArgb(21, 128, 61);
        private static readonly Color GreenHover = Color.FromArgb(22, 163, 74);
        private static readonly Color GreenPressed = Color.FromArgb(20, 110, 55);
        private static readonly Color Red = Color.FromArgb(185, 28, 28);
        private static readonly Color RedHover = Color.FromArgb(220, 38, 38);
        private static readonly Color RedPressed = Color.FromArgb(153, 27, 27);
        private static readonly Color Amber = Color.FromArgb(180, 83, 9);
        private static readonly Color DisabledBack = Color.FromArgb(148, 163, 184);
        private static readonly Color RunningBack = Color.FromArgb(236, 253, 245);
        private static readonly Color RunningBorder = Color.FromArgb(167, 243, 208);
        private static readonly Color RunningInk = Color.FromArgb(4, 120, 87);
        private static readonly Color RunningDot = Color.FromArgb(16, 185, 129);
        private static readonly Color WaitingBack = Color.FromArgb(255, 247, 237);
        private static readonly Color WaitingBorder = Color.FromArgb(254, 215, 170);
        private static readonly Color WaitingDot = Color.FromArgb(245, 158, 11);
        private static readonly Color ErrorBack = Color.FromArgb(254, 242, 242);
        private static readonly Color ErrorBorder = Color.FromArgb(254, 202, 202);
        private static readonly Color ErrorInk = Color.FromArgb(185, 28, 28);
        private static readonly Color ErrorDot = Color.FromArgb(239, 68, 68);

        private readonly RoundedPanel statusCard;
        private readonly RoundedPanel autoCard;
        private readonly StatusDot statusDot;
        private readonly Label statusCaption;
        private readonly Label statusMain;
        private readonly Label serviceTag;
        private readonly Label autoStateLabel;
        private readonly ToggleSwitch autoSwitch;
        private readonly RoundedButton actionButton;
        private readonly Timer refreshTimer;

        private ServiceInfo current;
        private bool busy;

        public ToggleForm()
        {
            Text = "OpenSSH 服务开关";
            AccessibleName = "OpenSSH 服务开关";
            AccessibleDescription = "管理本机 Windows OpenSSH Server：开启或关闭 sshd 服务，并可独立设置开机自启。";
            Font = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Regular, GraphicsUnit.Point);
            // Lay out manually from the real monitor DPI. Font sizes are already
            // expressed in points (and scaled by GDI); positions and box sizes
            // are multiplied explicitly so high-DPI displays stay pixel-sharp.
            AutoScaleMode = AutoScaleMode.None;
            float scale;
            using (Graphics screen = Graphics.FromHwnd(IntPtr.Zero))
            {
                scale = Math.Max(1F, screen.DpiX / 96F);
            }
            ClientSize = new Size(S(456, scale), S(374, scale));
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = PageBack;
            ForeColor = Ink;
            DoubleBuffered = true;
            try
            {
                Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
            catch
            {
                // A missing icon must never stop the utility from opening.
            }

            BrandMark brandMark = new BrandMark(PageBack);
            brandMark.Location = new Point(S(24, scale), S(20, scale));
            brandMark.Size = new Size(S(54, scale), S(54, scale));

            Label title = new Label();
            title.AutoSize = true;
            title.Text = "OpenSSH 服务开关";
            title.Font = new Font("Microsoft YaHei UI", 17F, FontStyle.Bold, GraphicsUnit.Point);
            title.ForeColor = Ink;
            title.BackColor = PageBack;
            title.Location = new Point(S(92, scale), S(15, scale));

            Label subtitle = new Label();
            subtitle.AutoSize = false;
            subtitle.Text = "管理本机 OpenSSH 服务，启停与开机自启独立控制";
            subtitle.Font = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Regular, GraphicsUnit.Point);
            subtitle.ForeColor = Muted;
            subtitle.BackColor = PageBack;
            subtitle.AutoEllipsis = true;
            subtitle.Location = new Point(S(93, scale), S(54, scale));
            subtitle.Size = new Size(S(339, scale), S(22, scale));
            subtitle.TextAlign = ContentAlignment.MiddleLeft;

            statusCard = new RoundedPanel();
            statusCard.BackColor = PageBack;
            statusCard.FillColor = White;
            statusCard.BorderColor = CardBorder;
            statusCard.Radius = S(16, scale);
            statusCard.Location = new Point(S(24, scale), S(94, scale));
            statusCard.Size = new Size(S(408, scale), S(104, scale));

            statusCaption = new Label();
            statusCaption.AutoSize = false;
            statusCaption.Text = "服务状态";
            statusCaption.Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold, GraphicsUnit.Point);
            statusCaption.ForeColor = Muted;
            statusCaption.BackColor = White;
            statusCaption.Location = new Point(S(20, scale), S(12, scale));
            statusCaption.Size = new Size(S(130, scale), S(24, scale));
            statusCaption.AutoEllipsis = true;
            statusCaption.TextAlign = ContentAlignment.MiddleLeft;

            serviceTag = new Label();
            serviceTag.AutoSize = false;
            serviceTag.Text = "Windows OpenSSH Server · sshd";
            serviceTag.Font = new Font("Microsoft YaHei UI", 8F, FontStyle.Regular, GraphicsUnit.Point);
            serviceTag.ForeColor = Silent;
            serviceTag.BackColor = White;
            serviceTag.Location = new Point(S(182, scale), S(12, scale));
            serviceTag.Size = new Size(S(206, scale), S(24, scale));
            serviceTag.TextAlign = ContentAlignment.MiddleRight;

            statusDot = new StatusDot();
            statusDot.BackColor = White;
            statusDot.DotColor = Silent;
            statusDot.Location = new Point(S(20, scale), S(51, scale));
            statusDot.Size = new Size(S(18, scale), S(26, scale));

            statusMain = new Label();
            statusMain.AutoSize = false;
            statusMain.Text = "读取中…";
            statusMain.Font = new Font("Microsoft YaHei UI", 16.5F, FontStyle.Bold, GraphicsUnit.Point);
            statusMain.ForeColor = Muted;
            statusMain.BackColor = White;
            statusMain.Location = new Point(S(40, scale), S(38, scale));
            statusMain.Size = new Size(S(348, scale), S(52, scale));
            statusMain.TextAlign = ContentAlignment.MiddleLeft;

            statusCard.Controls.Add(statusCaption);
            statusCard.Controls.Add(serviceTag);
            statusCard.Controls.Add(statusDot);
            statusCard.Controls.Add(statusMain);

            actionButton = new RoundedButton();
            actionButton.UseVisualStyleBackColor = false;
            actionButton.BackColor = DisabledBack;
            actionButton.ForeColor = Color.White;
            actionButton.Font = new Font("Microsoft YaHei UI", 11.5F, FontStyle.Bold, GraphicsUnit.Point);
            actionButton.CornerRadius = S(13, scale);
            actionButton.Location = new Point(S(24, scale), S(212, scale));
            actionButton.Size = new Size(S(408, scale), S(52, scale));
            actionButton.Text = "读取状态…";
            actionButton.Enabled = false;
            actionButton.Cursor = Cursors.Default;
            actionButton.TabStop = true;
            actionButton.AccessibleName = "开启或关闭 OpenSSH 服务";
            actionButton.Click += actionButton_Click;

            autoCard = new RoundedPanel();
            autoCard.BackColor = PageBack;
            autoCard.FillColor = White;
            autoCard.BorderColor = CardBorder;
            autoCard.Radius = S(16, scale);
            autoCard.Location = new Point(S(24, scale), S(280, scale));
            autoCard.Size = new Size(S(408, scale), S(74, scale));

            Label autoLabel = new Label();
            autoLabel.AutoSize = true;
            autoLabel.Text = "开机自启";
            autoLabel.Font = new Font("Microsoft YaHei UI", 10.5F, FontStyle.Bold, GraphicsUnit.Point);
            autoLabel.ForeColor = Ink;
            autoLabel.BackColor = White;
            autoLabel.Location = new Point(S(20, scale), S(10, scale));

            Label autoHint = new Label();
            autoHint.AutoSize = false;
            autoHint.Text = "开机时自动启动 OpenSSH 服务";
            autoHint.Font = new Font("Microsoft YaHei UI", 8.5F, FontStyle.Regular, GraphicsUnit.Point);
            autoHint.ForeColor = Muted;
            autoHint.BackColor = White;
            autoHint.AutoEllipsis = true;
            autoHint.Location = new Point(S(20, scale), S(38, scale));
            // Keep this left-hand hint clear of the right-aligned state label.
            // The hint needs ~168 design pixels at 150% DPI; 200 leaves room for
            // font fallback while ending at x=220, before the state label at 232.
            autoHint.Size = new Size(S(200, scale), S(22, scale));
            autoHint.TextAlign = ContentAlignment.MiddleLeft;

            autoStateLabel = new Label();
            autoStateLabel.AutoSize = false;
            autoStateLabel.Text = "读取中…";
            autoStateLabel.TextAlign = ContentAlignment.MiddleRight;
            autoStateLabel.Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold, GraphicsUnit.Point);
            autoStateLabel.ForeColor = Muted;
            autoStateLabel.BackColor = White;
            autoStateLabel.Location = new Point(S(232, scale), S(23, scale));
            autoStateLabel.Size = new Size(S(100, scale), S(28, scale));

            autoSwitch = new ToggleSwitch();
            autoSwitch.Text = "开机自启";
            autoSwitch.AccessibleName = "开机自启";
            autoSwitch.AccessibleDescription = "开启后，Windows 开机时会自动启动 OpenSSH 服务；不会立即启动服务。";
            autoSwitch.BackColor = White;
            autoSwitch.Location = new Point(S(344, scale), S(24, scale));
            autoSwitch.Size = new Size(S(46, scale), S(26, scale));
            autoSwitch.TabStop = true;
            autoSwitch.Enabled = false;
            autoSwitch.Click += autoSwitch_Click;

            autoCard.Controls.Add(autoLabel);
            autoCard.Controls.Add(autoHint);
            autoCard.Controls.Add(autoStateLabel);
            autoCard.Controls.Add(autoSwitch);

            Controls.Add(brandMark);
            Controls.Add(title);
            Controls.Add(subtitle);
            Controls.Add(statusCard);
            Controls.Add(actionButton);
            Controls.Add(autoCard);

            refreshTimer = new Timer();
            refreshTimer.Interval = 1500;
            refreshTimer.Tick += delegate { RefreshStatus(); };

            Shown += delegate
            {
                RefreshStatus();
                refreshTimer.Start();
                actionButton.Focus();
            };
        }

        private static int S(int designPixels, float scale)
        {
            return (int)Math.Round(designPixels * scale);
        }

        private static ServiceInfo ReadServiceInfo()
        {
            ServiceInfo info = new ServiceInfo();
            using (RegistryKey key = Registry.LocalMachine.OpenSubKey(ServiceRegistryPath, false))
            {
                if (key == null)
                {
                    info.Installed = false;
                    return info;
                }
                object raw = key.GetValue("Start");
                info.StartValue = raw == null ? 3 : Convert.ToInt32(raw);
            }
            try
            {
                using (ServiceController controller = new ServiceController(ServiceName))
                {
                    info.Status = controller.Status;
                }
                info.Installed = true;
            }
            catch (InvalidOperationException)
            {
                info.Installed = false;
            }
            return info;
        }

        private static bool IsAutoStart(int startValue)
        {
            // AUTO_START (and the rare boot/system start modes) start without a user.
            return startValue == 0 || startValue == 1 || startValue == 2;
        }

        private static string StatusLabel(ServiceControllerStatus status)
        {
            switch (status)
            {
                case ServiceControllerStatus.Running: return "运行中";
                case ServiceControllerStatus.Stopped: return "已停止";
                case ServiceControllerStatus.StartPending: return "正在启动…";
                case ServiceControllerStatus.StopPending: return "正在停止…";
                case ServiceControllerStatus.Paused: return "已暂停";
                case ServiceControllerStatus.PausePending: return "正在暂停…";
                case ServiceControllerStatus.ContinuePending: return "正在恢复…";
                default: return "未知状态";
            }
        }

        private void StyleActionButton(string text, bool enabled, Color backColor, Color hoverColor, Color pressedColor)
        {
            actionButton.Text = text;
            actionButton.Enabled = enabled;
            actionButton.BackColor = enabled ? backColor : DisabledBack;
            actionButton.FlatAppearance.MouseOverBackColor = enabled ? hoverColor : DisabledBack;
            actionButton.FlatAppearance.MouseDownBackColor = enabled ? pressedColor : DisabledBack;
            actionButton.Cursor = enabled ? Cursors.Hand : Cursors.Default;
            actionButton.Invalidate();
        }

        private void ApplyStatusAppearance(Color fill, Color border, Color ink, Color dot)
        {
            statusCard.FillColor = fill;
            statusCard.BorderColor = border;
            statusMain.ForeColor = ink;
            statusCaption.BackColor = fill;
            serviceTag.BackColor = fill;
            statusMain.BackColor = fill;
            statusDot.BackColor = fill;
            statusDot.DotColor = dot;
        }

        private void RefreshStatus()
        {
            if (busy)
            {
                return;
            }
            try
            {
                ServiceInfo info = ReadServiceInfo();
                current = info;

                if (!info.Installed)
                {
                    statusCaption.Text = "服务状态";
                    statusMain.Text = "未安装";
                    ApplyStatusAppearance(ErrorBack, ErrorBorder, ErrorInk, ErrorDot);
                    StyleActionButton("未安装 OpenSSH", false, Green, GreenHover, GreenPressed);
                    autoSwitch.Enabled = false;
                    autoSwitch.Checked = false;
                    autoStateLabel.Text = "不可用";
                    autoStateLabel.ForeColor = Muted;
                    return;
                }

                statusCaption.Text = "服务状态";
                bool autoOn = IsAutoStart(info.StartValue);
                autoSwitch.Enabled = true;
                autoSwitch.Checked = autoOn;
                autoStateLabel.Text = autoOn ? "已开启" : "已关闭";
                autoStateLabel.ForeColor = autoOn ? Green : Muted;

                if (info.Status == ServiceControllerStatus.Running)
                {
                    statusMain.Text = "运行中";
                    ApplyStatusAppearance(RunningBack, RunningBorder, RunningInk, RunningDot);
                    StyleActionButton("关闭服务", true, Red, RedHover, RedPressed);
                }
                else if (info.Status == ServiceControllerStatus.Stopped)
                {
                    statusMain.Text = "已停止";
                    ApplyStatusAppearance(White, CardBorder, Ink, Muted);
                    StyleActionButton("开启服务", true, Green, GreenHover, GreenPressed);
                }
                else
                {
                    statusMain.Text = StatusLabel(info.Status);
                    ApplyStatusAppearance(WaitingBack, WaitingBorder, Amber, WaitingDot);
                    StyleActionButton("正在切换…", false, Green, GreenHover, GreenPressed);
                }
            }
            catch (Exception)
            {
                current = null;
                statusCaption.Text = "服务状态";
                statusMain.Text = "读取失败";
                ApplyStatusAppearance(ErrorBack, ErrorBorder, ErrorInk, ErrorDot);
                StyleActionButton("需要管理员权限", false, Green, GreenHover, GreenPressed);
                autoSwitch.Enabled = false;
                autoSwitch.Checked = false;
                autoStateLabel.Text = "不可用";
                autoStateLabel.ForeColor = Muted;
            }
        }

        private async void actionButton_Click(object sender, EventArgs e)
        {
            if (busy || current == null || !current.Installed)
            {
                return;
            }

            bool turnOn;
            if (current.Status == ServiceControllerStatus.Stopped)
            {
                turnOn = true;
            }
            else if (current.Status == ServiceControllerStatus.Running)
            {
                turnOn = false;
            }
            else
            {
                return;
            }

            busy = true;
            refreshTimer.Stop();
            autoSwitch.Enabled = false;
            actionButton.Enabled = false;
            actionButton.BackColor = DisabledBack;
            actionButton.Cursor = Cursors.WaitCursor;
            actionButton.Text = turnOn ? "正在开启…" : "正在关闭…";
            statusMain.Text = turnOn ? "正在开启…" : "正在关闭…";
            ApplyStatusAppearance(WaitingBack, WaitingBorder, Amber, WaitingDot);
            actionButton.Invalidate();

            try
            {
                await Task.Run(delegate
                {
                    if (turnOn)
                    {
                        EnableService();
                    }
                    else
                    {
                        DisableService();
                    }
                });

                // The status card refreshes immediately; no confirmation dialog is needed.
            }
            catch (Exception ex)
            {
                busy = false;
                RefreshStatus();
                MessageBox.Show(this,
                    (turnOn ? "开启 OpenSSH 失败：" : "关闭 OpenSSH 失败：") + "\r\n" + ex.Message,
                    "OpenSSH 服务开关",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                busy = false;
                if (!IsDisposed)
                {
                    refreshTimer.Start();
                    RefreshStatus();
                }
            }
        }

        private async void autoSwitch_Click(object sender, EventArgs e)
        {
            if (busy)
            {
                return;
            }
            if (current == null || !current.Installed)
            {
                RefreshStatus();
                return;
            }

            bool turnOn = autoSwitch.Checked;
            if (turnOn == IsAutoStart(current.StartValue))
            {
                return;
            }

            busy = true;
            refreshTimer.Stop();
            autoSwitch.Enabled = false;
            actionButton.Enabled = false;
            actionButton.BackColor = DisabledBack;
            actionButton.Cursor = Cursors.Default;
            autoStateLabel.Text = turnOn ? "开启中…" : "关闭中…";
            autoStateLabel.ForeColor = Amber;

            try
            {
                await Task.Run(delegate { SetAutoStart(turnOn); });
            }
            catch (Exception ex)
            {
                busy = false;
                RefreshStatus();
                MessageBox.Show(this,
                    "设置开机自启失败：\r\n" + ex.Message,
                    "OpenSSH 服务开关",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                busy = false;
                if (!IsDisposed)
                {
                    refreshTimer.Start();
                    RefreshStatus();
                }
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (busy)
            {
                e.Cancel = true;
                return;
            }
            refreshTimer.Stop();
            base.OnFormClosing(e);
        }

        private static void EnableService()
        {
            // The main button only starts the service. It never changes the
            // independent boot auto-start setting. A service left Disabled by
            // an older build is first returned to Manual so it can be started.
            using (RegistryKey key = Registry.LocalMachine.OpenSubKey(ServiceRegistryPath, false))
            {
                if (key != null && Convert.ToInt32(key.GetValue("Start", 3)) == 4)
                {
                    RunSc("config sshd start= demand");
                }
            }
            using (ServiceController controller = new ServiceController(ServiceName))
            {
                ServiceControllerStatus status = controller.Status;
                if (status == ServiceControllerStatus.StopPending)
                {
                    controller.WaitForStatus(ServiceControllerStatus.Stopped, OperationTimeout);
                    status = controller.Status;
                }
                if (status == ServiceControllerStatus.StartPending)
                {
                    controller.WaitForStatus(ServiceControllerStatus.Running, OperationTimeout);
                }
                else if (status == ServiceControllerStatus.Paused)
                {
                    controller.Continue();
                    controller.WaitForStatus(ServiceControllerStatus.Running, OperationTimeout);
                }
                else if (status != ServiceControllerStatus.Running)
                {
                    controller.Start();
                    controller.WaitForStatus(ServiceControllerStatus.Running, OperationTimeout);
                }
                controller.Refresh();
                if (controller.Status != ServiceControllerStatus.Running)
                {
                    throw new InvalidOperationException("服务未能正常运行，当前状态：" + StatusLabel(controller.Status));
                }
            }
        }

        private static void DisableService()
        {
            // Stop only; the boot auto-start setting is controlled separately.
            using (ServiceController controller = new ServiceController(ServiceName))
            {
                ServiceControllerStatus status = controller.Status;
                if (status == ServiceControllerStatus.StartPending)
                {
                    controller.WaitForStatus(ServiceControllerStatus.Running, OperationTimeout);
                    status = controller.Status;
                }
                if (status != ServiceControllerStatus.Stopped && status != ServiceControllerStatus.StopPending)
                {
                    controller.Stop();
                }
                controller.WaitForStatus(ServiceControllerStatus.Stopped, OperationTimeout);
                controller.Refresh();
                if (controller.Status != ServiceControllerStatus.Stopped)
                {
                    throw new InvalidOperationException("服务未能停止，当前状态：" + StatusLabel(controller.Status));
                }
            }
        }

        private static void SetAutoStart(bool enabled)
        {
            RunSc("config sshd start= " + (enabled ? "auto" : "demand"));
            int expected = enabled ? 2 : 3;
            using (RegistryKey key = Registry.LocalMachine.OpenSubKey(ServiceRegistryPath, false))
            {
                int actual = key == null ? -1 : Convert.ToInt32(key.GetValue("Start", -1));
                if (actual != expected)
                {
                    throw new InvalidOperationException("开机自启设置未生效，当前启动类型值：" + actual);
                }
            }
        }

        private static void RunSc(string arguments)
        {
            string scPath = Path.Combine(Environment.SystemDirectory, "sc.exe");
            ProcessStartInfo startInfo = new ProcessStartInfo(scPath, arguments);
            startInfo.UseShellExecute = false;
            startInfo.CreateNoWindow = true;
            startInfo.WindowStyle = ProcessWindowStyle.Hidden;
            startInfo.RedirectStandardOutput = true;
            startInfo.RedirectStandardError = true;
            try
            {
                Encoding consoleEncoding = Encoding.GetEncoding(CultureInfo.CurrentCulture.TextInfo.OEMCodePage);
                startInfo.StandardOutputEncoding = consoleEncoding;
                startInfo.StandardErrorEncoding = consoleEncoding;
            }
            catch (NotSupportedException)
            {
                // Keep the defaults if the console code page cannot be selected.
            }

            using (Process process = Process.Start(startInfo))
            {
                if (process == null)
                {
                    throw new InvalidOperationException("无法启动 sc.exe 来修改服务启动类型。");
                }
                string output = process.StandardOutput.ReadToEnd();
                string error = process.StandardError.ReadToEnd();
                if (!process.WaitForExit(15000))
                {
                    try { process.Kill(); } catch { }
                    throw new System.TimeoutException("修改 sshd 启动类型超时。");
                }
                if (process.ExitCode != 0)
                {
                    string detail = (error + " " + output).Trim();
                    if (detail.Length > 300)
                    {
                        detail = detail.Substring(0, 300);
                    }
                    throw new InvalidOperationException("修改 sshd 启动类型失败（sc.exe 退出码 " + process.ExitCode + "）。" + (detail.Length > 0 ? "\r\n" + detail : ""));
                }
            }
        }
    }
}
