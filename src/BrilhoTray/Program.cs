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
    private readonly ComboBox _monitorSelector;
    private readonly TrackBar _slider;
    private readonly Label _value;
    private readonly Label _status;
    private readonly System.Windows.Forms.Timer _applyTimer;
    private readonly ToolStripMenuItem _scanItem;
    private List<MonitorBrightness.MonitorInfo> _monitors = [];
    private bool _closing;
    private bool _settingInitialValue;

    public TrayApplicationContext()
    {
        _popup = new Form
        {
            Text = "Brilho das telas",
            FormBorderStyle = FormBorderStyle.FixedToolWindow,
            StartPosition = FormStartPosition.Manual,
            ClientSize = new Size(340, 154),
            TopMost = true,
            ShowInTaskbar = false,
            Font = new Font("Segoe UI", 9f),
            MaximizeBox = false,
            MinimizeBox = false
        };
        _popup.Deactivate += (_, _) =>
        {
            if (!_closing && !_popup.IsDisposed)
                _popup.Hide();
        };
        _popup.FormClosing += (_, e) =>
        {
            if (!_closing && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                _popup.Hide();
            }
        };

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

        _monitorSelector = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Location = new Point(14, 38),
            Size = new Size(312, 27),
            IntegralHeight = false
        };
        _monitorSelector.SelectedIndexChanged += (_, _) => MonitorSelectionChanged();
        _popup.Controls.Add(_monitorSelector);

        _slider = new TrackBar
        {
            Minimum = 0,
            Maximum = 100,
            TickStyle = TickStyle.None,
            SmallChange = 1,
            LargeChange = 5,
            Location = new Point(12, 68),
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
            Location = new Point(15, 112),
            Size = new Size(310, 34),
            Text = "Procurando monitores compatíveis..."
        };
        _popup.Controls.Add(_status);

        _applyTimer = new System.Windows.Forms.Timer { Interval = 250 };
        _applyTimer.Tick += ApplyTimerTick;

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
        if (_closing || _popup.IsDisposed)
            return;

        var screen = Screen.FromPoint(Cursor.Position);
        var area = screen.WorkingArea;
        _popup.Location = new Point(
            Math.Max(area.Left, area.Right - _popup.Width - 8),
            Math.Max(area.Top, area.Bottom - _popup.Height - 8));
        if (!_popup.Visible)
            _popup.Show();
        _popup.Activate();
    }

    private void RefreshMonitors(bool showPopup)
    {
        if (_closing || _popup.IsDisposed)
            return;

        var previousIndex = (_monitorSelector.SelectedItem as MonitorChoice)?.PhysicalIndex;
        _monitors = MonitorBrightness.ReadAll();
        _settingInitialValue = true;
        _monitorSelector.BeginUpdate();
        try
        {
            _monitorSelector.Items.Clear();
            _monitorSelector.Items.Add(new MonitorChoice(null, "Todas as telas (igual)"));

            for (var i = 0; i < _monitors.Count; i++)
            {
                var monitor = _monitors[i];
                _monitorSelector.Items.Add(new MonitorChoice(
                    monitor.Index,
                    $"Tela {i + 1} — {monitor.Name}"));
            }

            var selectedItem = 0;
            if (previousIndex.HasValue)
            {
                for (var i = 1; i < _monitorSelector.Items.Count; i++)
                {
                    if (_monitorSelector.Items[i] is MonitorChoice choice && choice.PhysicalIndex == previousIndex)
                    {
                        selectedItem = i;
                        break;
                    }
                }
            }
            _monitorSelector.SelectedIndex = selectedItem;

            _monitorSelector.Enabled = _monitors.Count > 0;
            _slider.Enabled = _monitors.Count > 0;
            UpdateSliderFromSelection();
        }
        finally
        {
            _monitorSelector.EndUpdate();
            _settingInitialValue = false;
        }

        if (_monitors.Count == 0)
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
            UpdateSelectionStatus();
        }

        if (showPopup)
            ShowPopup();
    }

    private void MonitorSelectionChanged()
    {
        if (_settingInitialValue || _closing || _popup.IsDisposed)
            return;

        _settingInitialValue = true;
        try
        {
            UpdateSliderFromSelection();
        }
        finally
        {
            _settingInitialValue = false;
        }

        UpdateSelectionStatus();
    }

    private void ApplyTimerTick(object? sender, EventArgs e)
    {
        _applyTimer.Stop();
        if (_closing || _popup.IsDisposed)
            return;

        var selected = _monitorSelector.SelectedItem as MonitorChoice;
        var result = MonitorBrightness.SetBrightness(_slider.Value, selected?.PhysicalIndex);
        _status.Text = result > 0
            ? selected?.PhysicalIndex is null
                ? $"Brilho aplicado em {result} monitor(es)."
                : "Brilho aplicado à tela selecionada."
            : "Sem resposta. Verifique se DDC/CI está ativo na tela.";
    }

    private void UpdateSliderFromSelection()
    {
        var selected = _monitorSelector.SelectedItem as MonitorChoice;
        var targets = selected?.PhysicalIndex is int index
            ? _monitors.Where(monitor => monitor.Index == index).ToArray()
            : _monitors.ToArray();

        var levels = targets
            .Where(monitor => monitor.Maximum > monitor.Minimum)
            .Select(monitor => 100d * (monitor.Current - monitor.Minimum) / (monitor.Maximum - monitor.Minimum))
            .ToArray();

        if (levels.Length == 0)
        {
            _value.Text = "--%";
            return;
        }

        var average = (int)Math.Round(levels.Average());
        _slider.Value = Math.Clamp(average, _slider.Minimum, _slider.Maximum);
        _value.Text = $"{_slider.Value}%";
    }

    private void UpdateSelectionStatus()
    {
        if (_monitors.Count == 0)
        {
            _status.Text = "Nenhum monitor compatível. Ative DDC/CI no menu das telas.";
            return;
        }

        var selected = _monitorSelector.SelectedItem as MonitorChoice;
        _status.Text = selected?.PhysicalIndex is null
            ? $"{_monitors.Count} tela(s) compatível(is). Ajuste todas por igual."
            : "Ajustando somente a tela selecionada.";
    }

    private sealed record MonitorChoice(int? PhysicalIndex, string DisplayName)
    {
        public override string ToString() => DisplayName;
    }

    protected override void ExitThreadCore()
    {
        if (!_closing)
        {
            _closing = true;
            _applyTimer.Tick -= ApplyTimerTick;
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

    internal sealed record MonitorInfo(int Index, string Name, uint Minimum, uint Current, uint Maximum);

    internal static List<MonitorInfo> ReadAll()
    {
        var results = new List<MonitorInfo>();
        var physicalIndex = 0;
        MonitorEnumProc callback = (hMonitor, _, _, _) =>
        {
            if (!GetNumberOfPhysicalMonitorsFromHMONITOR(hMonitor, out var count) || count == 0)
                return true;

            var physical = new PhysicalMonitor[checked((int)count)];
            if (!GetPhysicalMonitorsFromHMONITOR(hMonitor, count, physical))
            {
                physicalIndex += checked((int)count);
                return true;
            }

            try
            {
                foreach (var monitor in physical)
                {
                    var index = physicalIndex++;
                    if (GetMonitorBrightness(monitor.Handle, out var minimum, out var current, out var maximum))
                        results.Add(new MonitorInfo(index, monitor.Description ?? "Monitor", minimum, current, maximum));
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

    internal static int SetBrightness(int percentage, int? targetIndex)
    {
        var changed = 0;
        var physicalIndex = 0;
        MonitorEnumProc callback = (hMonitor, _, _, _) =>
        {
            if (!GetNumberOfPhysicalMonitorsFromHMONITOR(hMonitor, out var count) || count == 0)
                return true;

            var physical = new PhysicalMonitor[checked((int)count)];
            if (!GetPhysicalMonitorsFromHMONITOR(hMonitor, count, physical))
            {
                physicalIndex += checked((int)count);
                return true;
            }

            try
            {
                foreach (var monitor in physical)
                {
                    var index = physicalIndex++;
                    if (targetIndex.HasValue && index != targetIndex.Value)
                        continue;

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

