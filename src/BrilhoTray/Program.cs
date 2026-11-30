using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace BrilhoTray;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        using var instance = new Mutex(initiallyOwned: true, name: @"Local\BrilhoTray", out var createdNew);
        if (!createdNew)
            return;

        ApplicationConfiguration.Initialize();
        Application.Run(new TrayApplicationContext());
    }
}

internal sealed class TrayApplicationContext : ApplicationContext
{
    private readonly NotifyIcon _tray;
    private readonly ContextMenuStrip _menu;
    private readonly Form _popup;
    private readonly TrackBar _slider;
    private readonly Label _value;
    private readonly Label _status;
    private readonly System.Windows.Forms.Timer _applyTimer;
    private readonly ToolStripMenuItem _scanItem;
    private bool _closing;
    private bool _settingInitialValue;

    public TrayApplicationContext()
    {
        _popup = new Form
        {
            Text = "Brilho das telas",
            FormBorderStyle = FormBorderStyle.FixedToolWindow,
            StartPosition = FormStartPosition.Manual,
            ClientSize = new Size(340, 128),
            TopMost = true,
            ShowInTaskbar = false,
            Font = new Font("Segoe UI", 9f),
            MaximizeBox = false,
            MinimizeBox = false
        };
        _popup.Deactivate += (_, _) => _popup.Hide();

        var title = new Label
        {
            Text = "Brilho das telas",
            Location = new Point(14, 10),
            AutoSize = true,
            Font = new Font("Segoe UI", 11f, FontStyle.Bold)
        };
        _popup.Controls.Add(title);

        _value = new Label
        {
            Text = "--%",
            TextAlign = ContentAlignment.MiddleRight,
            Location = new Point(282, 10),
            Size = new Size(42, 24)
        };
        _popup.Controls.Add(_value);

        _slider = new TrackBar
        {
            Minimum = 0,
            Maximum = 100,
            TickStyle = TickStyle.None,
            SmallChange = 1,
            LargeChange = 5,
            Location = new Point(12, 38),
            Size = new Size(316, 42),
            Value = 50
        };
        _slider.ValueChanged += (_, _) =>
        {
            _value.Text = $"{_slider.Value}%";
            if (_settingInitialValue)
                return;
            _applyTimer.Stop();
            _applyTimer.Start();
        };
        _popup.Controls.Add(_slider);

        _status = new Label
        {
            Location = new Point(15, 87),
            Size = new Size(310, 30),
            Text = "Procurando monitores compatíveis..."
        };
        _popup.Controls.Add(_status);

        _applyTimer = new System.Windows.Forms.Timer { Interval = 250 };
        _applyTimer.Tick += (_, _) =>
        {
            _applyTimer.Stop();
            var result = MonitorBrightness.SetAll(_slider.Value);
            _status.Text = result > 0
                ? $"Brilho aplicado em {result} monitor(es)."
                : "Sem resposta. Verifique se DDC/CI está ativo nas telas.";
        };

        _menu = new ContextMenuStrip();
        var openItem = new ToolStripMenuItem("Ajustar brilho");
        openItem.Click += (_, _) => ShowPopup();
        _menu.Items.Add(openItem);
        _scanItem = new ToolStripMenuItem("Atualizar detecção");
        _scanItem.Click += (_, _) => RefreshMonitors(showPopup: true);
        _menu.Items.Add(_scanItem);
        _menu.Items.Add(new ToolStripSeparator());
        var exitItem = new ToolStripMenuItem("Sair");
        exitItem.Click += (_, _) => ExitThread();
        _menu.Items.Add(exitItem);

        _tray = new NotifyIcon
        {
            Icon = CreateSunIcon(),
            Text = "Brilho das telas",
            ContextMenuStrip = _menu,
            Visible = true
        };
        _tray.MouseClick += (_, e) =>
        {
            if (e.Button == MouseButtons.Left)
                ShowPopup();
        };

        RefreshMonitors(showPopup: false);
    }

    private void ShowPopup()
    {
        var screen = Screen.FromPoint(Cursor.Position);
        var area = screen.WorkingArea;
        _popup.Location = new Point(
            Math.Max(area.Left, area.Right - _popup.Width - 8),
            Math.Max(area.Top, area.Bottom - _popup.Height - 8));
        _popup.Show();
        _popup.Activate();
    }

    private void RefreshMonitors(bool showPopup)
    {
        var monitors = MonitorBrightness.ReadAll();
        if (monitors.Count == 0)
        {
            _status.Text = "Nenhum monitor compatível. Ative DDC/CI no menu das telas.";
            _tray.BalloonTipTitle = "Brilho das telas";
            _tray.BalloonTipText = "Não encontrei monitor com DDC/CI ativo.";
            _tray.BalloonTipIcon = ToolTipIcon.Info;
            if (showPopup)
                _tray.ShowBalloonTip(3500);
        }
        else
        {
            var levels = monitors
                .Where(m => m.Maximum > m.Minimum)
                .Select(m => 100d * (m.Current - m.Minimum) / (m.Maximum - m.Minimum))
                .ToArray();
            if (levels.Length > 0)
            {
                var average = (int)Math.Round(levels.Average());
                _settingInitialValue = true;
                try
                {
                    _slider.Value = Math.Clamp(average, _slider.Minimum, _slider.Maximum);
                }
                finally
                {
                    _settingInitialValue = false;
                }
            }
            _value.Text = $"{_slider.Value}%";
            _status.Text = $"{monitors.Count} monitor(es) compatível(is). Mova a barra para ajustar.";
        }

        if (showPopup)
            ShowPopup();
    }

    protected override void ExitThreadCore()
    {
        if (!_closing)
        {
            _closing = true;
            _applyTimer.Stop();
            _tray.Visible = false;
            _tray.Dispose();
            _menu.Dispose();
            _popup.Dispose();
            _applyTimer.Dispose();
        }
        base.ExitThreadCore();
    }

    private static Icon CreateSunIcon()
    {
        using var bitmap = new Bitmap(32, 32);
        using (var graphics = Graphics.FromImage(bitmap))
        using (var background = new SolidBrush(Color.FromArgb(35, 54, 78)))
        using (var sun = new SolidBrush(Color.FromArgb(255, 210, 80)))
        using (var pen = new Pen(Color.FromArgb(255, 224, 137), 2))
        {
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var path = new GraphicsPath();
            path.AddArc(1, 1, 8, 8, 180, 90);
            path.AddArc(23, 1, 8, 8, 270, 90);
            path.AddArc(23, 23, 8, 8, 0, 90);
            path.AddArc(1, 23, 8, 8, 90, 90);
            path.CloseFigure();
            graphics.FillPath(background, path);
            graphics.FillEllipse(sun, 11, 11, 10, 10);
            graphics.DrawLine(pen, 16, 2, 16, 7);
            graphics.DrawLine(pen, 16, 25, 16, 30);
            graphics.DrawLine(pen, 2, 16, 7, 16);
            graphics.DrawLine(pen, 25, 16, 30, 16);
            graphics.DrawLine(pen, 6, 6, 9, 9);
            graphics.DrawLine(pen, 23, 23, 26, 26);
            graphics.DrawLine(pen, 6, 26, 9, 23);
            graphics.DrawLine(pen, 23, 9, 26, 6);
        }

        var handle = bitmap.GetHicon();
        try
        {
            using var icon = Icon.FromHandle(handle);
            return (Icon)icon.Clone();
        }
        finally
        {
            DestroyIcon(handle);
        }
    }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyIcon(IntPtr handle);
}

internal static class MonitorBrightness
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct PhysicalMonitor
    {
        public IntPtr Handle;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string Description;
    }

    private delegate bool MonitorEnumProc(IntPtr hMonitor, IntPtr hdc, IntPtr rect, IntPtr data);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumDisplayMonitors(IntPtr hdc, IntPtr clip, MonitorEnumProc callback, IntPtr data);

    [DllImport("dxva2.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetNumberOfPhysicalMonitorsFromHMONITOR(IntPtr hMonitor, out uint count);

    [DllImport("dxva2.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetPhysicalMonitorsFromHMONITOR(IntPtr hMonitor, uint count, [Out] PhysicalMonitor[] monitors);

    [DllImport("dxva2.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetMonitorBrightness(IntPtr monitor, out uint minimum, out uint current, out uint maximum);

    [DllImport("dxva2.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetMonitorBrightness(IntPtr monitor, uint brightness);

    [DllImport("dxva2.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyPhysicalMonitors(uint count, [In] PhysicalMonitor[] monitors);

    internal sealed record MonitorInfo(string Name, uint Minimum, uint Current, uint Maximum);

    internal static List<MonitorInfo> ReadAll()
    {
        var results = new List<MonitorInfo>();
        MonitorEnumProc callback = (hMonitor, _, _, _) =>
        {
            if (!GetNumberOfPhysicalMonitorsFromHMONITOR(hMonitor, out var count) || count == 0)
                return true;

            var physical = new PhysicalMonitor[checked((int)count)];
            if (!GetPhysicalMonitorsFromHMONITOR(hMonitor, count, physical))
                return true;

            try
            {
                foreach (var monitor in physical)
                {
                    if (GetMonitorBrightness(monitor.Handle, out var minimum, out var current, out var maximum))
                        results.Add(new MonitorInfo(monitor.Description ?? "Monitor", minimum, current, maximum));
                }
            }
            finally
            {
                DestroyPhysicalMonitors(count, physical);
            }
            return true;
        };

        EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, callback, IntPtr.Zero);
        GC.KeepAlive(callback);
        return results;
    }

    internal static int SetAll(int percentage)
    {
        var changed = 0;
        MonitorEnumProc callback = (hMonitor, _, _, _) =>
        {
            if (!GetNumberOfPhysicalMonitorsFromHMONITOR(hMonitor, out var count) || count == 0)
                return true;

            var physical = new PhysicalMonitor[checked((int)count)];
            if (!GetPhysicalMonitorsFromHMONITOR(hMonitor, count, physical))
                return true;

            try
            {
                foreach (var monitor in physical)
                {
                    if (!GetMonitorBrightness(monitor.Handle, out var minimum, out _, out var maximum))
                        continue;

                    var target = minimum + (uint)Math.Round((maximum - minimum) * percentage / 100d);
                    if (SetMonitorBrightness(monitor.Handle, target))
                        changed++;
                }
            }
            finally
            {
                DestroyPhysicalMonitors(count, physical);
            }
            return true;
        };

        EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, callback, IntPtr.Zero);
        GC.KeepAlive(callback);
        return changed;
    }
}
