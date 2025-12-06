using System.ComponentModel;

namespace TibiaWASD;

public class MainForm : Form
{
    private NotifyIcon _trayIcon = null!;
    private ContextMenuStrip _trayMenu = null!;
    private Label _statusLabel = null!;
    private Button _toggleChatModeBtn = null!;
    private Button _minimizeBtn = null!;
    private TableLayoutPanel _numpadGrid = null!;
    private TableLayoutPanel _fKeyGrid = null!;
    private Dictionary<Keys, Button> _buttons = new();
    
    private KeyboardHook? _hook;
    private KeyMapper _keyMapper;
    private bool _chatMode = false;
    private bool _isBinding = false;
    private Keys? _bindingTarget = null;

    public MainForm()
    {
        _keyMapper = new KeyMapper();
        InitializeComponent();
        InitializeHook();
        UpdateStatus();
    }

    private void InitializeComponent()
    {
        this.Text = "Tibia WASD Remapper";
        this.Size = new Size(500, 600);
        this.FormBorderStyle = FormBorderStyle.FixedSingle;
        this.MaximizeBox = false;

        // Icon
        if (File.Exists("tibia_wasd_icon.ico"))
        {
            try
            {
                this.Icon = new Icon("tibia_wasd_icon.ico");
            }
            catch { /* Ignore if icon fails load */ }
        }

        // Tray Icon
        _trayMenu = new ContextMenuStrip();
        _trayMenu.Items.Add("Open", null, (s, e) => ShowWindow());
        _trayMenu.Items.Add("Exit", null, (s, e) => Application.Exit());

        _trayIcon = new NotifyIcon();
        _trayIcon.Text = "Tibia WASD Remapper";
        _trayIcon.Icon = this.Icon ?? SystemIcons.Application;
        _trayIcon.ContextMenuStrip = _trayMenu;
        _trayIcon.Visible = true;
        _trayIcon.DoubleClick += (s, e) => ShowWindow();

        // UI Controls
        _statusLabel = new Label
        {
            Text = "Status: Active",
            Location = new Point(10, 10),
            AutoSize = true,
            Font = new Font(this.Font, FontStyle.Bold)
        };
        this.Controls.Add(_statusLabel);

        _toggleChatModeBtn = new Button
        {
            Text = "Toggle Chat Mode (Enter)",
            Location = new Point(10, 40),
            Size = new Size(180, 30)
        };
        _toggleChatModeBtn.Click += (s, e) => ToggleChatMode();
        this.Controls.Add(_toggleChatModeBtn);

        _minimizeBtn = new Button
        {
            Text = "Minimize to Tray",
            Location = new Point(200, 40),
            Size = new Size(160, 30)
        };
        _minimizeBtn.Click += (s, e) => this.Hide();
        this.Controls.Add(_minimizeBtn);

        Label instructionLabel = new Label
        {
            Text = "Click a button below, then press a key to bind it.",
            Location = new Point(10, 80),
            AutoSize = true
        };
        this.Controls.Add(instructionLabel);

        // F-Keys Grid (Moved Up)
        Label fKeyLabel = new Label
        {
            Text = "Hotkeys (F1-F12)",
            Location = new Point(10, 110),
            AutoSize = true,
            Font = new Font(this.Font, FontStyle.Bold)
        };
        this.Controls.Add(fKeyLabel);

        _fKeyGrid = new TableLayoutPanel
        {
            Location = new Point(40, 140),
            Size = new Size(360, 100),
            RowCount = 2,
            ColumnCount = 6
        };
        // Ensure equal column widths for F-keys
        for (int i = 0; i < 6; i++)
        {
            _fKeyGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 16.66f));
        }

        AddButton(_fKeyGrid, Keys.F1, "F1", 0, 0);
        AddButton(_fKeyGrid, Keys.F2, "F2", 0, 1);
        AddButton(_fKeyGrid, Keys.F3, "F3", 0, 2);
        AddButton(_fKeyGrid, Keys.F4, "F4", 0, 3);
        AddButton(_fKeyGrid, Keys.F5, "F5", 0, 4);
        AddButton(_fKeyGrid, Keys.F6, "F6", 0, 5);
        
        AddButton(_fKeyGrid, Keys.F7, "F7", 1, 0);
        AddButton(_fKeyGrid, Keys.F8, "F8", 1, 1);
        AddButton(_fKeyGrid, Keys.F9, "F9", 1, 2);
        AddButton(_fKeyGrid, Keys.F10, "F10", 1, 3);
        AddButton(_fKeyGrid, Keys.F11, "F11", 1, 4);
        AddButton(_fKeyGrid, Keys.F12, "F12", 1, 5);

        this.Controls.Add(_fKeyGrid);

        // Numpad Grid (Moved Down)
        _numpadGrid = new TableLayoutPanel
        {
            Location = new Point(50, 260),
            Size = new Size(300, 150),
            RowCount = 3,
            ColumnCount = 3
        };
        // Ensure equal row heights
        _numpadGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 33.33f));
        _numpadGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 33.33f));
        _numpadGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 33.33f));
        // Ensure equal column widths
        _numpadGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
        _numpadGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
        _numpadGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
        
        // Row 1
        AddButton(_numpadGrid, Keys.Home, "7 (Home)", 0, 0);
        AddButton(_numpadGrid, Keys.Up, "8 (Up)", 0, 1);
        AddButton(_numpadGrid, Keys.PageUp, "9 (PgUp)", 0, 2);
        
        // Row 2
        AddButton(_numpadGrid, Keys.Left, "4 (Left)", 1, 0);
        // Empty center
        AddButton(_numpadGrid, Keys.Right, "6 (Right)", 1, 2);
        
        // Row 3
        AddButton(_numpadGrid, Keys.End, "1 (End)", 2, 0);
        AddButton(_numpadGrid, Keys.Down, "2 (Down)", 2, 1);
        AddButton(_numpadGrid, Keys.PageDown, "3 (PgDn)", 2, 2);

        this.Controls.Add(_numpadGrid);
        
        UpdateButtonLabels();

        // Process Monitor Timer
        System.Windows.Forms.Timer processTimer = new System.Windows.Forms.Timer();
        processTimer.Interval = 2000; // Check every 2 seconds
        processTimer.Tick += (s, e) =>
        {
            if (WindowHelper.AttachedProcessId != -1 && !WindowHelper.IsAttachedProcessRunning())
            {
                Application.Exit();
            }
        };
        processTimer.Start();
    }

    private void AddButton(TableLayoutPanel panel, Keys targetKey, string label, int row, int col)
    {
        Button btn = new Button
        {
            Text = label,
            Dock = DockStyle.Fill,
            Tag = targetKey,
            Margin = new Padding(3)
        };
        btn.Click += (s, e) => StartBinding(targetKey, btn);
        panel.Controls.Add(btn, col, row);
        _buttons[targetKey] = btn;
    }

    private void StartBinding(Keys targetKey, Button btn)
    {
        _isBinding = true;
        _bindingTarget = targetKey;
        btn.Text = "Press Key...";
        btn.BackColor = Color.Yellow;
        _statusLabel.Text = $"Binding {targetKey}... Press any key.";
    }

    private void FinishBinding(Keys inputKey)
    {
        if (_bindingTarget.HasValue)
        {
            _keyMapper.UpdateMapping(inputKey, _bindingTarget.Value);
            _isBinding = false;
            _bindingTarget = null;
            UpdateButtonLabels();
            UpdateStatus();
        }
    }

    private void UpdateButtonLabels()
    {
        foreach (var kvp in _buttons)
        {
            Keys target = kvp.Key;
            Button btn = kvp.Value;
            
            var mappedKey = _keyMapper.Mappings.FirstOrDefault(x => x.Value == target).Key;
            
            string baseLabel = GetBaseLabel(target);
            if (mappedKey != Keys.None)
            {
                btn.Text = $"{baseLabel}\n[{mappedKey}]";
                btn.BackColor = Color.LightGreen;
            }
            else
            {
                btn.Text = baseLabel;
                btn.BackColor = SystemColors.Control;
            }
        }
    }

    private string GetBaseLabel(Keys key)
    {
        switch (key)
        {
            case Keys.Home: return "7 (Home)";
            case Keys.Up: return "8 (Up)";
            case Keys.PageUp: return "9 (PgUp)";
            case Keys.Left: return "4 (Left)";
            case Keys.Right: return "6 (Right)";
            case Keys.End: return "1 (End)";
            case Keys.Down: return "2 (Down)";
            case Keys.PageDown: return "3 (PgDn)";
            default: return key.ToString();
        }
    }

    private void InitializeHook()
    {
        _hook = new KeyboardHook();
        _hook.OnKeyDown += Hook_OnKeyDown;
        _hook.OnKeyUp += Hook_OnKeyUp;
    }

    private void Hook_OnKeyDown(object? sender, KeyboardEventArgs e)
    {
        if (_isBinding)
        {
            e.Handled = true;
            this.Invoke(() => FinishBinding(e.Key));
            return;
        }

        if (!WindowHelper.IsTibiaActive()) return;

        // Check if login window is open (memory check)
        if (WindowHelper.IsLoginWindowOpen()) return;

        if (e.Key == Keys.Enter)
        {
            ToggleChatMode();
            return;
        }

        if (_chatMode) return;

        Keys? target = _keyMapper.GetTargetKey(e.Key);
        if (target.HasValue)
        {
            e.Handled = true;
            InputSender.SendKeyDown((ushort)target.Value);
        }
    }

    private void Hook_OnKeyUp(object? sender, KeyboardEventArgs e)
    {
        if (_isBinding) return;
        if (!WindowHelper.IsTibiaActive()) return;
        if (WindowHelper.IsLoginWindowOpen()) return;
        if (_chatMode) return;

        Keys? target = _keyMapper.GetTargetKey(e.Key);
        if (target.HasValue)
        {
            e.Handled = true;
            InputSender.SendKeyUp((ushort)target.Value);
        }
    }

    private void ToggleChatMode()
    {
        _chatMode = !_chatMode;
        UpdateStatus();
    }

    private void UpdateStatus()
    {
        if (this.InvokeRequired)
        {
            this.Invoke(UpdateStatus);
            return;
        }
        _statusLabel.Text = _chatMode ? "Status: Chat Mode (Typing)" : "Status: Movement Mode (Remapped)";
        _statusLabel.ForeColor = _chatMode ? Color.Red : Color.Green;
        
        if (_trayIcon != null)
        {
            _trayIcon.Text = $"Tibia WASD - {(_chatMode ? "Chat Mode" : "Movement Mode")}";
        }
    }

    private void ShowWindow()
    {
        this.Show();
        this.WindowState = FormWindowState.Normal;
        this.Activate();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (this.WindowState == FormWindowState.Minimized)
        {
            this.Hide();
        }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            this.Hide();
        }
        else
        {
            _trayIcon.Visible = false;
            _hook?.Dispose();
        }
        base.OnFormClosing(e);
    }
}
