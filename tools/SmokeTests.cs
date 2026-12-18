using System;
using System.Diagnostics;
using System.Drawing;
using System.Reflection;
using System.ServiceProcess;
using System.Windows.Forms;

namespace OpenSshToggle
{
    /// <summary>
    /// Safe regression checks. They never call EnableService, DisableService,
    /// SetAutoStart or RunSc and therefore do not change Windows services.
    /// </summary>
    internal static class SmokeTests
    {
        private static int passed;
        private static int failed;

        [STAThread]
        private static int Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            try
            {
                CheckMetadata();
                CheckPureServiceRules();
                CheckWindowDefaults();
            }
            catch (Exception ex)
            {
                failed++;
                Console.WriteLine("FAIL unexpected exception: " + ex);
            }
            Console.WriteLine();
            Console.WriteLine("RESULT passed=" + passed + " failed=" + failed);
            return failed == 0 ? 0 : 1;
        }

        private static void CheckMetadata()
        {
            Assembly assembly = typeof(ToggleForm).Assembly;
            Check(assembly.GetName().Version == new Version(1, 4, 2, 0), "assembly version is 1.4.2.0");
            FileVersionInfo info = FileVersionInfo.GetVersionInfo(assembly.Location);
            Check(info.FileVersion == "1.4.2.0", "file version is 1.4.2.0");
            Check(info.ProductName == "OpenSSH 服务开关", "product name is present");
            Check(info.CompanyName == "RainyNight", "developer company is RainyNight");
            Check(info.LegalCopyright == "Copyright © 2026 RainyNight", "copyright metadata is present");
            object[] attributes = assembly.GetCustomAttributes(typeof(AssemblyInformationalVersionAttribute), false);
            Check(attributes.Length == 1
                && ((AssemblyInformationalVersionAttribute)attributes[0]).InformationalVersion == "1.4.2",
                "informational version is 1.4.2");
        }

        private static void CheckPureServiceRules()
        {
            MethodInfo isAuto = typeof(ToggleForm).GetMethod("IsAutoStart", BindingFlags.NonPublic | BindingFlags.Static);
            MethodInfo statusLabel = typeof(ToggleForm).GetMethod("StatusLabel", BindingFlags.NonPublic | BindingFlags.Static);
            Check(isAuto != null, "IsAutoStart rule exists");
            Check(statusLabel != null, "StatusLabel rule exists");
            if (isAuto == null || statusLabel == null)
            {
                return;
            }

            Check((bool)isAuto.Invoke(null, new object[] { 0 }), "boot start counts as auto-start");
            Check((bool)isAuto.Invoke(null, new object[] { 1 }), "system start counts as auto-start");
            Check((bool)isAuto.Invoke(null, new object[] { 2 }), "automatic start is auto-start");
            Check(!(bool)isAuto.Invoke(null, new object[] { 3 }), "manual start is not auto-start");
            Check(!(bool)isAuto.Invoke(null, new object[] { 4 }), "disabled start is not auto-start");

            Check((string)statusLabel.Invoke(null, new object[] { ServiceControllerStatus.Running }) == "运行中", "running label");
            Check((string)statusLabel.Invoke(null, new object[] { ServiceControllerStatus.Stopped }) == "已停止", "stopped label");
            Check((string)statusLabel.Invoke(null, new object[] { ServiceControllerStatus.StartPending }) == "正在启动…", "start-pending label");
            Check((string)statusLabel.Invoke(null, new object[] { ServiceControllerStatus.StopPending }) == "正在停止…", "stop-pending label");
            Check((string)statusLabel.Invoke(null, new object[] { ServiceControllerStatus.Paused }) == "已暂停", "paused label");
            Check((string)statusLabel.Invoke(null, new object[] { ServiceControllerStatus.PausePending }) == "正在暂停…", "pause-pending label");
            Check((string)statusLabel.Invoke(null, new object[] { ServiceControllerStatus.ContinuePending }) == "正在恢复…", "continue-pending label");
            Check((string)statusLabel.Invoke(null, new object[] { (ServiceControllerStatus)99 }) == "未知状态", "unknown label");

            BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Static;
            Check(typeof(ToggleForm).GetMethod("EnableService", flags) != null, "EnableService entry point exists");
            Check(typeof(ToggleForm).GetMethod("DisableService", flags) != null, "DisableService entry point exists");
            Check(typeof(ToggleForm).GetMethod("SetAutoStart", flags) != null, "SetAutoStart entry point exists");
        }

        private static void CheckWindowDefaults()
        {
            using (ToggleForm form = new ToggleForm())
            {
                float scale;
                using (Graphics screen = Graphics.FromHwnd(IntPtr.Zero))
                {
                    scale = Math.Max(1F, screen.DpiX / 96F);
                }
                Check(form.Text == "OpenSSH 服务开关", "window title is correct");
                Check(form.ClientSize.Width == Scale(456, scale), "window width matches designed layout");
                Check(form.ClientSize.Height == Scale(374, scale), "window height matches designed layout");
                Check(form.MinimizeBox == false && form.MaximizeBox == false, "window keeps fixed utility size");
                Check(form.Controls.Count == 6, "six top-level controls are present");

                Label main = Field<Label>(form, "statusMain");
                Label caption = Field<Label>(form, "statusCaption");
                Label autoState = Field<Label>(form, "autoStateLabel");
                ToggleSwitch auto = Field<ToggleSwitch>(form, "autoSwitch");
                RoundedButton action = Field<RoundedButton>(form, "actionButton");
                Timer timer = Field<Timer>(form, "refreshTimer");

                Check(caption.Text == "服务状态", "status caption defaults correctly");
                Check(main.Text == "读取中…", "status starts in loading state");
                Check(autoState.Text == "读取中…", "auto-start starts in loading state");
                Check(!auto.Checked && !auto.Enabled, "auto-start switch is unavailable before status read");
                Check(!action.Enabled && action.Text == "读取状态…", "main action waits for status");
                Check(timer.Interval == 1500, "status polling interval is 1.5 seconds");
                Check(!timer.Enabled, "polling does not start before the form is shown");
                Check(Field<RoundedPanel>(form, "statusCard").Controls.Count == 4, "status card layout is intact");
                Check(Field<RoundedPanel>(form, "autoCard").Controls.Count == 4, "auto-start card layout is intact");
            }
        }

        private static int Scale(int pixels, float scale)
        {
            return (int)Math.Round(pixels * scale);
        }

        private static T Field<T>(object instance, string name) where T : class
        {
            FieldInfo field = instance.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            if (field == null)
            {
                throw new InvalidOperationException("Missing field: " + name);
            }
            T value = field.GetValue(instance) as T;
            if (value == null)
            {
                throw new InvalidOperationException("Field is not a " + typeof(T).Name + ": " + name);
            }
            return value;
        }

        private static void Check(bool condition, string name)
        {
            if (condition)
            {
                passed++;
                Console.WriteLine("PASS " + name);
            }
            else
            {
                failed++;
                Console.WriteLine("FAIL " + name);
            }
        }
    }
}
