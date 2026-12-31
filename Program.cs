using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Drawing;
using Microsoft.Win32;
using System.Reflection;

[assembly: AssemblyTitle("Custom Mute/Unmute Key")]
[assembly: AssemblyDescription("Customizable microphone mute and unmute shortcut")]
[assembly: AssemblyCompany("Rahul Sharma")]
[assembly: AssemblyProduct("Custom Mute/Unmute Key")]

namespace MicrophoneToggle
{
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            if (args.Length == 1 && args[0] == "--check")
            {
                try { Microphone.Read(); return 0; }
                catch { return 1; }
            }
            if (args.Length == 1 && args[0] == "--check-hotkey")
            {
                using (var check = new HotkeyWindow(delegate { })) return check.Register(Keys.F8) ? 0 : 1;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            using (var app = new TrayApp()) Application.Run(app);
            return 0;
        }
    }

    internal sealed class TrayApp : ApplicationContext
    {
        private readonly NotifyIcon tray;
        private readonly HotkeyWindow window;
        private readonly ToolStripMenuItem status;
        private readonly ToolStripMenuItem toggleItem;
        private readonly MainWindow main;
        private readonly Timer statusTimer;
        private readonly Icon liveIcon;
        private readonly Icon mutedIcon;
        private readonly Icon unavailableIcon;
        private Keys currentKey;

        internal TrayApp()
        {
            status = new ToolStripMenuItem("Checking microphone...");
            status.Enabled = false;
            var menu = new ContextMenuStrip();
            menu.Opening += delegate { RefreshStatus(); };
            menu.Items.Add(status);
            toggleItem = new ToolStripMenuItem("Toggle microphone", null, delegate { Toggle(); });
            menu.Items.Add(toggleItem);
            menu.Items.Add("Change shortcut...", null, delegate { ChangeShortcut(); });
            menu.Items.Add("Show window", null, delegate { main.Show(); main.Activate(); });
            menu.Items.Add("Exit", null, delegate { ExitThread(); });
            liveIcon = MicIcons.Create(Color.FromArgb(0, 143, 84), false);
            mutedIcon = MicIcons.Create(Color.FromArgb(205, 38, 45), true);
            unavailableIcon = MicIcons.Create(Color.FromArgb(104, 112, 121), false);
            tray = new NotifyIcon { Icon = unavailableIcon, Text = "Custom Mute/Unmute Key", ContextMenuStrip = menu, Visible = true };
            tray.DoubleClick += delegate { main.Show(); main.Activate(); };
            window = new HotkeyWindow(Toggle);
            main = new MainWindow(ChangeShortcut, Toggle, delegate { ExitThread(); });
            main.FormClosing += delegate(object sender, FormClosingEventArgs e)
            {
                if (e.CloseReason == CloseReason.UserClosing)
                {
                    e.Cancel = true;
                    main.Hide();
                }
            };
            currentKey = LoadKey();
            if (currentKey != Keys.None && !window.Register(currentKey))
            {
                currentKey = Keys.None;
            }
            RefreshStatus();
            main.Show();
            statusTimer = new Timer { Interval = 1000 };
            statusTimer.Tick += delegate { RefreshStatus(); };
            statusTimer.Start();
        }

        private static Keys LoadKey()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(@"Software\CustomMuteUnmuteKey"))
                {
                    if (key == null) return Keys.None;
                    int value = (int)key.GetValue("Shortcut", (int)Keys.None);
                    if (((Keys)value & Keys.KeyCode) == Keys.None) return Keys.None;
                    return (Keys)value;
                }
            }
            catch { return Keys.None; }
        }

        private void ChangeShortcut()
        {
            using (var form = new ShortcutForm())
            {
                if (form.ShowDialog() != DialogResult.OK) return;
                if (!window.Register(form.Shortcut))
                {
                    MessageBox.Show("This shortcut could not be registered. It may be reserved or used by another app. Choose another.", "Custom Mute/Unmute Key", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                currentKey = form.Shortcut;
                try
                {
                    using (var key = Registry.CurrentUser.CreateSubKey(@"Software\CustomMuteUnmuteKey"))
                        key.SetValue("Shortcut", (int)currentKey, RegistryValueKind.DWord);
                }
                catch
                {
                    MessageBox.Show("The shortcut works for this session, but could not be saved.", "Custom Mute/Unmute Key", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                RefreshStatus();
            }
        }

        private void RefreshStatus()
        {
            try
            {
                bool muted = Microphone.Read();
                string value = muted ? "Muted" : "Live";
                status.Text = "Default microphone: " + value;
                string shortcut = currentKey == Keys.None ? "Not selected" : ShortcutForm.Format(currentKey);
                tray.Text = "Mic: " + value;
                tray.Icon = muted ? mutedIcon : liveIcon;
                toggleItem.Text = "Toggle microphone";
                main.UpdateStatus(value, shortcut);
            }
            catch
            {
                status.Text = "Microphone unavailable";
                tray.Text = "Microphone unavailable";
                tray.Icon = unavailableIcon;
                main.UpdateStatus("Unavailable", currentKey == Keys.None ? "Not selected" : ShortcutForm.Format(currentKey));
            }
        }

        private void Toggle()
        {
            try
            {
                Microphone.Toggle();
                RefreshStatus();
            }
            catch
            {
                RefreshStatus();
                main.Show();
                MessageBox.Show("Could not change the microphone. Check Windows Sound settings.", "Custom Mute/Unmute Key", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        protected override void ExitThreadCore()
        {
            statusTimer.Stop();
            statusTimer.Dispose();
            window.Dispose();
            tray.Visible = false;
            tray.Dispose();
            main.Dispose();
            liveIcon.Dispose();
            mutedIcon.Dispose();
            unavailableIcon.Dispose();
            base.ExitThreadCore();
        }
    }

    internal static class MicIcons
    {
        [DllImport("user32.dll")]
        private static extern bool DestroyIcon(IntPtr icon);

        internal static Icon Create(Color background, bool muted)
        {
            using (var bitmap = new Bitmap(32, 32))
            using (var graphics = Graphics.FromImage(bitmap))
            using (var fill = new SolidBrush(background))
            using (var white = new SolidBrush(Color.White))
            using (var pen = new Pen(Color.White, 2.5f))
            {
                graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                graphics.FillEllipse(fill, 1, 1, 30, 30);
                graphics.FillEllipse(white, 12, 6, 8, 8);
                graphics.FillRectangle(white, 12, 10, 8, 7);
                graphics.FillEllipse(white, 12, 13, 8, 8);
                graphics.DrawArc(pen, 9, 10, 14, 13, 0, 180);
                graphics.DrawLine(pen, 16, 23, 16, 26);
                graphics.DrawLine(pen, 11, 26, 21, 26);
                if (muted)
                {
                    using (var cut = new Pen(background, 4.5f)) graphics.DrawLine(cut, 8, 7, 24, 25);
                    using (var slash = new Pen(Color.White, 2.2f)) graphics.DrawLine(slash, 8, 7, 24, 25);
                }
                IntPtr handle = bitmap.GetHicon();
                try { using (var borrowed = Icon.FromHandle(handle)) return (Icon)borrowed.Clone(); }
                finally { DestroyIcon(handle); }
            }
        }
    }

    internal sealed class MainWindow : Form
    {
        private readonly Label micStatus;
        private readonly Label keyStatus;
        internal MainWindow(Action change, Action toggle, Action exit)
        {
            Text = "Custom Mute/Unmute Key";
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(420, 260);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            var title = new Label { Left = 22, Top = 18, Width = 370, Height = 30,
                Font = new Font("Segoe UI", 13, FontStyle.Bold), Text = "Microphone control" };
            micStatus = new Label { Left = 24, Top = 58, Width = 360, Height = 24, Text = "Microphone: Checking..." };
            keyStatus = new Label { Left = 24, Top = 87, Width = 360, Height = 24, Text = "Shortcut: Not selected" };
            var choose = new Button { Left = 24, Top = 125, Width = 175, Height = 35, Text = "Choose shortcut" };
            var toggleButton = new Button { Left = 213, Top = 125, Width = 175, Height = 35, Text = "Mute / Unmute" };
            var hint = new Label { Left = 24, Top = 173, Width = 375, Height = 40,
                Text = "Red = muted, green = live. Closing this window keeps the app in the tray." };
            var exitButton = new Button { Left = 313, Top = 215, Width = 75, Height = 30, Text = "Exit" };
            choose.Click += delegate { change(); };
            toggleButton.Click += delegate { toggle(); };
            exitButton.Click += delegate { exit(); };
            Controls.AddRange(new Control[] { title, micStatus, keyStatus, choose, toggleButton, hint, exitButton });
        }
        internal void UpdateStatus(string status, string shortcut)
        {
            micStatus.Text = "Microphone: " + status;
            keyStatus.Text = "Shortcut: " + shortcut;
        }
    }

    internal sealed class HotkeyWindow : NativeWindow, IDisposable
    {
        private const int HotkeyId = 1;
        private readonly Action action;
        private bool registered;
        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint modifiers, uint key);
        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        internal HotkeyWindow(Action action)
        {
            this.action = action;
            CreateHandle(new CreateParams());
        }

        internal bool Register(Keys shortcut)
        {
            Keys previous = lastKey;
            if (registered) UnregisterHotKey(Handle, HotkeyId);
            registered = TryRegister(shortcut);
            if (registered) { lastKey = shortcut; return true; }
            if (previous != Keys.None) registered = TryRegister(previous);
            return false;
        }

        private bool TryRegister(Keys shortcut)
        {
            uint modifiers = 0x4000;
            if ((shortcut & Keys.Alt) != 0) modifiers |= 0x0001;
            if ((shortcut & Keys.Control) != 0) modifiers |= 0x0002;
            if ((shortcut & Keys.Shift) != 0) modifiers |= 0x0004;
            uint key = (uint)(shortcut & Keys.KeyCode);
            return RegisterHotKey(Handle, HotkeyId, modifiers, key);
        }

        private Keys lastKey = Keys.None;

        protected override void WndProc(ref Message message)
        {
            if (message.Msg == 0x0312 && message.WParam.ToInt32() == HotkeyId) action();
            base.WndProc(ref message);
        }

        public void Dispose()
        {
            if (registered) UnregisterHotKey(Handle, HotkeyId);
            DestroyHandle();
        }
    }

    internal sealed class ShortcutForm : Form
    {
        internal Keys Shortcut { get; private set; }
        internal static string Format(Keys key) { return new KeysConverter().ConvertToString(key); }

        internal ShortcutForm()
        {
            Text = "Choose microphone shortcut";
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(420, 135);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            KeyPreview = true;
            var instructions = new Label { Left = 20, Top = 15, Width = 380, Height = 70,
                Text = "Press the key or key combination you want to use.\n\nWindows-reserved keys may not be available. A single letter will be captured instead of typed while the app is running." };
            var cancel = new Button { Text = "Cancel", Left = 320, Top = 95, Width = 80, DialogResult = DialogResult.Cancel };
            Controls.Add(instructions);
            Controls.Add(cancel);
            KeyDown += CaptureShortcut;
        }

        private void CaptureShortcut(object sender, KeyEventArgs e)
        {
            Keys code = e.KeyCode;
            if (code == Keys.ControlKey || code == Keys.ShiftKey || code == Keys.Menu || code == Keys.LWin || code == Keys.RWin) return;
            Shortcut = code | e.Modifiers;
            e.SuppressKeyPress = true;
            DialogResult = DialogResult.OK;
            Close();
        }
    }

    internal static class Microphone
    {
        internal static bool Read() { return WithEndpoint(false); }
        internal static bool Toggle() { return WithEndpoint(true); }

        private static bool WithEndpoint(bool toggle)
        {
            object enumeratorObject = null;
            object deviceObject = null;
            object endpointObject = null;
            try
            {
                enumeratorObject = new MMDeviceEnumerator();
                var enumerator = (IMMDeviceEnumerator)enumeratorObject;
                IMMDevice device;
                Marshal.ThrowExceptionForHR(enumerator.GetDefaultAudioEndpoint(1, 0, out device));
                deviceObject = device;
                Guid endpointId = typeof(IAudioEndpointVolume).GUID;
                Marshal.ThrowExceptionForHR(device.Activate(ref endpointId, 23, IntPtr.Zero, out endpointObject));
                var endpoint = (IAudioEndpointVolume)endpointObject;
                bool muted;
                Marshal.ThrowExceptionForHR(endpoint.GetMute(out muted));
                if (toggle)
                {
                    Guid context = Guid.Empty;
                    Marshal.ThrowExceptionForHR(endpoint.SetMute(!muted, ref context));
                    Marshal.ThrowExceptionForHR(endpoint.GetMute(out muted));
                }
                return muted;
            }
            finally
            {
                if (endpointObject != null) Marshal.ReleaseComObject(endpointObject);
                if (deviceObject != null) Marshal.ReleaseComObject(deviceObject);
                if (enumeratorObject != null) Marshal.ReleaseComObject(enumeratorObject);
            }
        }
    }

    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    internal class MMDeviceEnumerator { }

    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IMMDeviceEnumerator
    {
        [PreserveSig] int EnumAudioEndpoints(int flow, uint stateMask, out IntPtr devices);
        [PreserveSig] int GetDefaultAudioEndpoint(int flow, int role, out IMMDevice device);
    }

    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IMMDevice
    {
        [PreserveSig] int Activate(ref Guid iid, uint context, IntPtr activationParameters, [MarshalAs(UnmanagedType.IUnknown)] out object instance);
    }

    [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IAudioEndpointVolume
    {
        int RegisterControlChangeNotify(IntPtr notify);
        int UnregisterControlChangeNotify(IntPtr notify);
        int GetChannelCount(out uint count);
        int SetMasterVolumeLevel(float level, ref Guid context);
        int SetMasterVolumeLevelScalar(float level, ref Guid context);
        int GetMasterVolumeLevel(out float level);
        int GetMasterVolumeLevelScalar(out float level);
        int SetChannelVolumeLevel(uint channel, float level, ref Guid context);
        int SetChannelVolumeLevelScalar(uint channel, float level, ref Guid context);
        int GetChannelVolumeLevel(uint channel, out float level);
        int GetChannelVolumeLevelScalar(uint channel, out float level);
        [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool mute, ref Guid context);
        [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool muted);
    }
}

