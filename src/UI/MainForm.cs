using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using KeyFlow.Core;
using KeyFlow.Models;

namespace KeyFlow.UI
{
    public sealed class MainForm : Form
    {
        private readonly AppConfig _config;
        private MacroProfile _activeProfile;
        private readonly HotkeyManager _hotkeys = new HotkeyManager();
        private readonly MacroRecorder _recorder = new MacroRecorder();
        private readonly MacroPlayer _player = new MacroPlayer();
        private readonly System.Windows.Forms.Timer _uiTimer;

        private TabControl _mainTabs;
        private MouseClickerPanel _mousePanel;

        // Profile & Hotkey bar
        private ComboBox _profileCombo;
        private HotkeyCaptureBox _toggleHotkeyBox;
        private HotkeyCaptureBox _stopHotkeyBox;
        private HotkeyCaptureBox _recordHotkeyBox;
        private CheckBox _topMostCheck;
        private CheckBox _autoStartCheck;
        private bool _suppressEvents;

        // Virtual keyboard & quick add bar
        private VirtualKeyboardControl _keyboard;
        private CheckBox _multiSelectCheck;
        private Label _selectedKeysLabel;
        private NumericUpDown _holdMsNumeric;
        private NumericUpDown _delayMsNumeric;

        // Workflow list & recorder controls
        private ListView _stepList;
        private Button _recordBtn;
        private CheckBox _keepDelayCheck;
        private CheckBox _appendRecordCheck;
        private Label _recordStatusLabel;

        // Playback & timer/sleep panel
        private NumericUpDown _loopIntervalNumeric;
        private Label _loopIntervalHintLabel;
        private Label _flowDurationLabel;
        private NumericUpDown _repeatCountNumeric;
        private ComboBox _inputModeCombo;
        private CheckBox _runImmediateCheck;
        private CheckBox _enableTimerCheck;
        private NumericUpDown _timerMinutesNumeric;
        private CheckBox _sleepOnEndCheck;
        private Button _startPauseBtn;
        private Button _stopBtn;

        // Status area
        private Label _statusBadgeLabel;
        private Label _nextLoopLabel;
        private Label _stopTimerLabel;
        private Label _loopCountLabel;
        private Label _adminBadgeLabel;

        public MainForm(AppConfig config)
        {
            _config = config ?? AppConfig.CreateDefault();
            _activeProfile = ResolveActiveProfile();

            Text = "KeyFlow - Windows 开源可视化按键、宏流程与鼠标连点工具";
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            Font = new Font("Microsoft YaHei UI", 9.0f);
            ClientSize = new Size(1060, 796);
            BackColor = Color.FromArgb(248, 250, 252);
            try
            {
                Icon associated = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (associated != null) Icon = associated;
            }
            catch
            {
            }

            BuildUI();
            WireEngineEvents();
            BindConfigToUI();
            BindProfileToUI();

            _uiTimer = new System.Windows.Forms.Timer { Interval = 100 };
            _uiTimer.Tick += delegate { RefreshLiveStatus(); };
            _uiTimer.Start();
        }

        private MacroProfile ResolveActiveProfile()
        {
            if (_config.Profiles != null)
            {
                for (int i = 0; i < _config.Profiles.Count; i++)
                {
                    if (_config.Profiles[i].Name == _config.ActiveProfileName)
                    {
                        return _config.Profiles[i];
                    }
                }
                if (_config.Profiles.Count > 0)
                {
                    _config.ActiveProfileName = _config.Profiles[0].Name;
                    return _config.Profiles[0];
                }
            }
            var fallback = AppConfig.CreateDefault();
            _config.Profiles = fallback.Profiles;
            _config.ActiveProfileName = fallback.ActiveProfileName;
            return _config.Profiles[0];
        }

        private void BuildUI()
        {
            // ========== 1. Top Toolbar: Profiles + Custom Hotkeys + Window/Startup ==========
            var topPanel = new Panel
            {
                Location = new Point(12, 10),
                Size = new Size(1036, 76),
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };

            // Row 1 inside topPanel: Profile management
            topPanel.Controls.Add(new Label { Text = "当前方案：", Location = new Point(10, 11), AutoSize = true, Font = new Font("Microsoft YaHei UI", 9f, FontStyle.Bold) });
            _profileCombo = new ComboBox
            {
                Location = new Point(82, 7),
                Width = 240,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            _profileCombo.SelectedIndexChanged += delegate { OnProfileChanged(); };
            topPanel.Controls.Add(_profileCombo);

            var newProfBtn = MakeSmallBtn("新建", 328, 6, 52);
            newProfBtn.Click += delegate { CreateNewProfile(); };
            var dupProfBtn = MakeSmallBtn("复制", 384, 6, 52);
            dupProfBtn.Click += delegate { DuplicateProfile(); };
            var delProfBtn = MakeSmallBtn("删除", 440, 6, 52);
            delProfBtn.Click += delegate { DeleteProfile(); };
            var importBtn = MakeSmallBtn("导入JSON", 498, 6, 74);
            importBtn.Click += delegate { ImportProfileJson(); };
            var exportBtn = MakeSmallBtn("导出JSON", 576, 6, 74);
            exportBtn.Click += delegate { ExportProfileJson(); };

            topPanel.Controls.Add(newProfBtn);
            topPanel.Controls.Add(dupProfBtn);
            topPanel.Controls.Add(delProfBtn);
            topPanel.Controls.Add(importBtn);
            topPanel.Controls.Add(exportBtn);

            _topMostCheck = new CheckBox { Text = "窗口置顶", Location = new Point(675, 10), AutoSize = true };
            _topMostCheck.CheckedChanged += delegate
            {
                if (_suppressEvents) return;
                TopMost = _topMostCheck.Checked;
                _config.AlwaysOnTop = _topMostCheck.Checked;
                SaveConfigSilently();
            };
            topPanel.Controls.Add(_topMostCheck);

            _autoStartCheck = new CheckBox { Text = "开机管理员自启", Location = new Point(765, 10), AutoSize = true };
            _autoStartCheck.CheckedChanged += delegate { OnAutoStartToggled(); };
            topPanel.Controls.Add(_autoStartCheck);

            bool isAdmin = StartupManager.IsAdministrator();
            _adminBadgeLabel = new Label
            {
                Text = isAdmin ? "● 管理员权限" : "● 普通权限",
                Location = new Point(925, 11),
                AutoSize = true,
                Font = new Font("Microsoft YaHei UI", 8.5f, FontStyle.Bold),
                ForeColor = isAdmin ? Color.FromArgb(22, 163, 74) : Color.FromArgb(217, 119, 6)
            };
            topPanel.Controls.Add(_adminBadgeLabel);

            // Row 2 inside topPanel: Customizable global hotkeys
            topPanel.Controls.Add(new Label { Text = "全局热键（点击框后直接按键修改）：", Location = new Point(10, 45), AutoSize = true, ForeColor = Color.FromArgb(71, 85, 105) });

            topPanel.Controls.Add(new Label { Text = "开始/暂停：", Location = new Point(242, 45), AutoSize = true });
            _toggleHotkeyBox = new HotkeyCaptureBox { Location = new Point(312, 41), Width = 120 };
            topPanel.Controls.Add(_toggleHotkeyBox);

            topPanel.Controls.Add(new Label { Text = "停止：", Location = new Point(444, 45), AutoSize = true });
            _stopHotkeyBox = new HotkeyCaptureBox { Location = new Point(486, 41), Width = 120 };
            topPanel.Controls.Add(_stopHotkeyBox);

            topPanel.Controls.Add(new Label { Text = "录制：", Location = new Point(618, 45), AutoSize = true });
            _recordHotkeyBox = new HotkeyCaptureBox { Location = new Point(660, 41), Width = 120 };
            topPanel.Controls.Add(_recordHotkeyBox);

            var applyHotkeyBtn = MakeAccentBtn("应用热键", 792, 40, 82, 26, Color.FromArgb(37, 99, 235));
            applyHotkeyBtn.Click += delegate { ApplyHotkeysFromUI(true); };
            topPanel.Controls.Add(applyHotkeyBtn);

            var resetHotkeyBtn = MakeSmallBtn("恢复默认", 880, 40, 74);
            resetHotkeyBtn.Click += delegate { ResetDefaultHotkeys(); };
            topPanel.Controls.Add(resetHotkeyBtn);

            Controls.Add(topPanel);

            // ========== Main Tabs: Keyboard Macro Workflow + Mouse Auto-Clicker ==========
            _mainTabs = new TabControl
            {
                Location = new Point(12, 92),
                Size = new Size(1036, 694),
                Font = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Bold)
            };

            var kbTab = new TabPage("⌨ 键盘宏与流程编排")
            {
                BackColor = Color.FromArgb(248, 250, 252),
                Font = new Font("Microsoft YaHei UI", 9.0f)
            };

            var mouseTab = new TabPage("🖱 鼠标连点器")
            {
                BackColor = Color.FromArgb(248, 250, 252),
                Font = new Font("Microsoft YaHei UI", 9.0f)
            };

            _mousePanel = new MouseClickerPanel(_config.MouseClicker);
            _mousePanel.Dock = DockStyle.Fill;
            _mousePanel.ConfigChanged += delegate { SaveConfigSilently(); };
            mouseTab.Controls.Add(_mousePanel);

            _mainTabs.TabPages.Add(kbTab);
            _mainTabs.TabPages.Add(mouseTab);
            Controls.Add(_mainTabs);

            // ========== 2. Virtual Keyboard Panel (inside kbTab) ==========
            var kbGroup = new GroupBox
            {
                Text = "可视化虚拟键盘（鼠标点击选择目标按键，支持多键组合如 Ctrl + C）",
                Location = new Point(6, 6),
                Size = new Size(1016, 326),
                BackColor = Color.White
            };

            _keyboard = new VirtualKeyboardControl
            {
                Location = new Point(10, 20),
                Size = new Size(996, 256)
            };
            _keyboard.SelectionChanged += delegate { UpdateSelectedKeysPreview(); };
            kbGroup.Controls.Add(_keyboard);

            // Quick-add bar below virtual keyboard
            int qbY = 286;
            _multiSelectCheck = new CheckBox
            {
                Text = "多选组合键",
                Location = new Point(10, qbY + 4),
                AutoSize = true,
                Checked = true
            };
            _multiSelectCheck.CheckedChanged += delegate
            {
                _keyboard.MultiSelectMode = _multiSelectCheck.Checked;
            };
            kbGroup.Controls.Add(_multiSelectCheck);

            _selectedKeysLabel = new Label
            {
                Text = "已选：3",
                Location = new Point(104, qbY + 4),
                Size = new Size(195, 22),
                Font = new Font("Microsoft YaHei UI", 9f, FontStyle.Bold),
                ForeColor = Color.FromArgb(37, 99, 235),
                AutoEllipsis = true
            };
            kbGroup.Controls.Add(_selectedKeysLabel);

            var clearSelBtn = MakeSmallBtn("清空", 304, qbY, 46);
            clearSelBtn.Click += delegate { _keyboard.ClearSelection(); };
            kbGroup.Controls.Add(clearSelBtn);

            kbGroup.Controls.Add(new Label { Text = "按下(ms):", Location = new Point(358, qbY + 4), AutoSize = true });
            _holdMsNumeric = new NumericUpDown { Location = new Point(422, qbY + 1), Width = 62, Minimum = 10, Maximum = 10000, Increment = 10, Value = 60 };
            kbGroup.Controls.Add(_holdMsNumeric);

            var addKeyBtn = MakeAccentBtn("+ 添加按键", 490, qbY, 92, 26, Color.FromArgb(37, 99, 235));
            addKeyBtn.Click += delegate { AddSelectedKeysToSteps(MacroStepKind.KeyPress); };
            kbGroup.Controls.Add(addKeyBtn);

            var replaceKeyBtn = MakeSmallBtn("替换选中行", 588, qbY, 82);
            replaceKeyBtn.Click += delegate { ReplaceSelectedStepKeys(); };
            kbGroup.Controls.Add(replaceKeyBtn);

            var addDownBtn = MakeSmallBtn("按住", 674, qbY, 44);
            addDownBtn.Click += delegate { AddSelectedKeysToSteps(MacroStepKind.KeyDown); };
            var addUpBtn = MakeSmallBtn("松开", 722, qbY, 44);
            addUpBtn.Click += delegate { AddSelectedKeysToSteps(MacroStepKind.KeyUp); };
            kbGroup.Controls.Add(addDownBtn);
            kbGroup.Controls.Add(addUpBtn);

            kbGroup.Controls.Add(new Label { Text = "延时(ms):", Location = new Point(776, qbY + 4), AutoSize = true });
            _delayMsNumeric = new NumericUpDown { Location = new Point(840, qbY + 1), Width = 68, Minimum = 1, Maximum = 3600000, Increment = 10, Value = 30 };
            kbGroup.Controls.Add(_delayMsNumeric);

            var addDelayBtn = MakeAccentBtn("+ 添加延时", 914, qbY, 92, 26, Color.FromArgb(14, 116, 144));
            addDelayBtn.Click += delegate { AddDelayStep(); };
            kbGroup.Controls.Add(addDelayBtn);

            kbTab.Controls.Add(kbGroup);

            // ========== 3. Bottom Left: Workflow Steps + Recorder (inside kbTab) ==========
            var flowGroup = new GroupBox
            {
                Text = "按键流程编排（按顺序执行，双击步骤可编辑时长/类型）",
                Location = new Point(6, 338),
                Size = new Size(624, 316),
                BackColor = Color.White
            };

            _stepList = new ListView
            {
                Location = new Point(12, 24),
                Size = new Size(600, 208),
                View = View.Details,
                FullRowSelect = true,
                GridLines = true,
                MultiSelect = false,
                HideSelection = false
            };
            _stepList.Columns.Add("#", 38);
            _stepList.Columns.Add("类型", 66);
            _stepList.Columns.Add("动作内容", 220);
            _stepList.Columns.Add("时长", 94);
            _stepList.Columns.Add("备注", 158);
            _stepList.DoubleClick += delegate { EditSelectedStep(); };
            _stepList.SelectedIndexChanged += delegate { OnStepSelected(); };
            flowGroup.Controls.Add(_stepList);

            int btnY = 240;
            var upBtn = MakeSmallBtn("↑ 上移", 12, btnY, 60);
            upBtn.Click += delegate { MoveSelectedStep(-1); };
            var downBtn = MakeSmallBtn("↓ 下移", 76, btnY, 60);
            downBtn.Click += delegate { MoveSelectedStep(1); };
            var editBtn = MakeSmallBtn("编辑", 140, btnY, 50);
            editBtn.Click += delegate { EditSelectedStep(); };
            var dupStepBtn = MakeSmallBtn("复制", 194, btnY, 50);
            dupStepBtn.Click += delegate { DuplicateSelectedStep(); };
            var delStepBtn = MakeSmallBtn("删除", 248, btnY, 50);
            delStepBtn.Click += delegate { DeleteSelectedStep(); };
            var clearStepsBtn = MakeSmallBtn("清空", 302, btnY, 50);
            clearStepsBtn.Click += delegate { ClearAllSteps(); };
            var addLeftClickBtn = MakeSmallBtn("+ 鼠标左键", 362, btnY, 82);
            addLeftClickBtn.Click += delegate { AddMouseClickStep(MouseButtonKind.Left); };
            var addRightClickBtn = MakeSmallBtn("+ 鼠标右键", 448, btnY, 82);
            addRightClickBtn.Click += delegate { AddMouseClickStep(MouseButtonKind.Right); };

            flowGroup.Controls.Add(upBtn);
            flowGroup.Controls.Add(downBtn);
            flowGroup.Controls.Add(editBtn);
            flowGroup.Controls.Add(dupStepBtn);
            flowGroup.Controls.Add(delStepBtn);
            flowGroup.Controls.Add(clearStepsBtn);
            flowGroup.Controls.Add(addLeftClickBtn);
            flowGroup.Controls.Add(addRightClickBtn);

            // Recorder sub-bar
            int recY = 276;
            _recordBtn = MakeAccentBtn("● 开始录制 (F10)", 12, recY, 145, 28, Color.FromArgb(220, 38, 38));
            _recordBtn.Click += delegate { ToggleRecording(); };
            flowGroup.Controls.Add(_recordBtn);

            _keepDelayCheck = new CheckBox { Text = "保留真实延时", Location = new Point(168, recY + 5), AutoSize = true, Checked = true };
            _keepDelayCheck.CheckedChanged += delegate
            {
                if (_suppressEvents) return;
                _config.RecordKeepRealDelays = _keepDelayCheck.Checked;
                SaveConfigSilently();
            };
            flowGroup.Controls.Add(_keepDelayCheck);

            _appendRecordCheck = new CheckBox { Text = "追加到末尾", Location = new Point(275, recY + 5), AutoSize = true, Checked = true };
            flowGroup.Controls.Add(_appendRecordCheck);

            _recordStatusLabel = new Label
            {
                Text = "录制状态：就绪",
                Location = new Point(372, recY + 6),
                Size = new Size(240, 20),
                ForeColor = Color.FromArgb(100, 116, 139),
                AutoEllipsis = true
            };
            flowGroup.Controls.Add(_recordStatusLabel);

            kbTab.Controls.Add(flowGroup);

            // ========== 4. Bottom Right: Execution, Countdown, Sleep & Status (inside kbTab) ==========
            var runGroup = new GroupBox
            {
                Text = "运行控制、定时停止与睡眠",
                Location = new Point(636, 338),
                Size = new Size(386, 316),
                BackColor = Color.White
            };

            int ry = 20;
            runGroup.Controls.Add(new Label { Text = "每轮间隔 (ms):", Location = new Point(14, ry + 3), AutoSize = true });
            _loopIntervalNumeric = new NumericUpDown
            {
                Location = new Point(118, ry),
                Width = 110,
                Minimum = 1,
                Maximum = 86400000,
                Increment = 1000,
                Value = 20000
            };
            _loopIntervalNumeric.ValueChanged += delegate { OnProfileSettingsChanged(); };
            runGroup.Controls.Add(_loopIntervalNumeric);

            _loopIntervalHintLabel = new Label
            {
                Text = "= 20.0 秒",
                Location = new Point(236, ry + 3),
                AutoSize = true,
                ForeColor = Color.FromArgb(71, 85, 105)
            };
            runGroup.Controls.Add(_loopIntervalHintLabel);

            ry += 26;
            _flowDurationLabel = new Label
            {
                Text = "总流程耗时：60 ms（每轮间隔需大于总流程耗时）",
                Location = new Point(14, ry),
                Size = new Size(360, 18),
                Font = new Font("Microsoft YaHei UI", 8.2f),
                ForeColor = Color.FromArgb(14, 116, 144),
                AutoEllipsis = true
            };
            runGroup.Controls.Add(_flowDurationLabel);

            ry += 22;
            runGroup.Controls.Add(new Label { Text = "循环次数:", Location = new Point(14, ry + 3), AutoSize = true });
            _repeatCountNumeric = new NumericUpDown
            {
                Location = new Point(118, ry),
                Width = 110,
                Minimum = 0,
                Maximum = 1000000,
                Value = 0
            };
            _repeatCountNumeric.ValueChanged += delegate { OnProfileSettingsChanged(); };
            runGroup.Controls.Add(_repeatCountNumeric);
            runGroup.Controls.Add(new Label { Text = "(0 = 无限循环)", Location = new Point(236, ry + 3), AutoSize = true, ForeColor = Color.FromArgb(100, 116, 139) });

            ry += 28;
            runGroup.Controls.Add(new Label { Text = "模拟方式:", Location = new Point(14, ry + 3), AutoSize = true });
            _inputModeCombo = new ComboBox
            {
                Location = new Point(118, ry),
                Width = 252,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            _inputModeCombo.Items.Add("硬件扫描码 ScanCode (推荐 3D 游戏)");
            _inputModeCombo.Items.Add("标准虚拟键码 VirtualKey (普通窗口)");
            _inputModeCombo.SelectedIndexChanged += delegate { OnProfileSettingsChanged(); };
            runGroup.Controls.Add(_inputModeCombo);

            ry += 28;
            _runImmediateCheck = new CheckBox { Text = "启动后立即执行第 1 轮", Location = new Point(14, ry), AutoSize = true, Checked = true };
            _runImmediateCheck.CheckedChanged += delegate { OnProfileSettingsChanged(); };
            runGroup.Controls.Add(_runImmediateCheck);

            // Countdown & Sleep sub-box
            ry += 24;
            var sleepPanel = new Panel
            {
                Location = new Point(12, ry),
                Size = new Size(362, 60),
                BackColor = Color.FromArgb(248, 250, 252),
                BorderStyle = BorderStyle.FixedSingle
            };

            _enableTimerCheck = new CheckBox { Text = "定时停止，运行", Location = new Point(8, 7), AutoSize = true };
            _timerMinutesNumeric = new NumericUpDown
            {
                Location = new Point(126, 4),
                Width = 68,
                DecimalPlaces = 1,
                Increment = 10m,
                Minimum = 0.5m,
                Maximum = 1440m,
                Value = 60.0m,
                Enabled = false
            };
            var minUnitLabel = new Label { Text = "分钟后停止", Location = new Point(200, 8), AutoSize = true };

            _sleepOnEndCheck = new CheckBox
            {
                Text = "倒计时结束后电脑进入睡眠模式（10秒缓冲）",
                Location = new Point(8, 33),
                AutoSize = true,
                Enabled = false
            };

            _enableTimerCheck.CheckedChanged += delegate
            {
                bool on = _enableTimerCheck.Checked;
                _timerMinutesNumeric.Enabled = on && !_player.IsRunning;
                _sleepOnEndCheck.Enabled = on && !_player.IsRunning;
                if (!on) _sleepOnEndCheck.Checked = false;
                if (!_suppressEvents)
                {
                    _config.EnableStopTimer = on;
                    _config.SleepOnTimerEnd = _sleepOnEndCheck.Checked;
                    SaveConfigSilently();
                }
            };
            _timerMinutesNumeric.ValueChanged += delegate
            {
                if (_suppressEvents) return;
                _config.StopTimerMinutes = (double)_timerMinutesNumeric.Value;
                SaveConfigSilently();
            };
            _sleepOnEndCheck.CheckedChanged += delegate
            {
                if (_suppressEvents) return;
                _config.SleepOnTimerEnd = _sleepOnEndCheck.Checked;
                SaveConfigSilently();
            };

            sleepPanel.Controls.Add(_enableTimerCheck);
            sleepPanel.Controls.Add(_timerMinutesNumeric);
            sleepPanel.Controls.Add(minUnitLabel);
            sleepPanel.Controls.Add(_sleepOnEndCheck);
            runGroup.Controls.Add(sleepPanel);

            // Start & Stop big buttons
            ry += 66;
            _startPauseBtn = MakeAccentBtn("▶ 开始执行 (F8)", 12, ry, 232, 34, Color.FromArgb(37, 99, 235));
            _startPauseBtn.Font = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Bold);
            _startPauseBtn.Click += delegate { TogglePlayback(); };
            runGroup.Controls.Add(_startPauseBtn);

            _stopBtn = MakeSmallBtn("■ 停止 (F9)", 252, ry, 122);
            _stopBtn.Height = 34;
            _stopBtn.Click += delegate { StopPlayback(true); };
            runGroup.Controls.Add(_stopBtn);

            // Status summary
            ry += 40;
            _statusBadgeLabel = new Label
            {
                Text = "状态：已停止",
                Location = new Point(14, ry),
                Size = new Size(358, 19),
                Font = new Font("Microsoft YaHei UI", 9f, FontStyle.Bold),
                ForeColor = Color.FromArgb(71, 85, 105)
            };
            _nextLoopLabel = new Label
            {
                Text = "下轮倒计时：--",
                Location = new Point(14, ry + 19),
                Size = new Size(180, 18),
                ForeColor = Color.FromArgb(51, 65, 85)
            };
            _loopCountLabel = new Label
            {
                Text = "已完成轮数：0",
                Location = new Point(200, ry + 19),
                Size = new Size(172, 18),
                ForeColor = Color.FromArgb(51, 65, 85)
            };
            _stopTimerLabel = new Label
            {
                Text = "定时停止：未开启",
                Location = new Point(14, ry + 37),
                Size = new Size(358, 18),
                ForeColor = Color.FromArgb(51, 65, 85)
            };

            runGroup.Controls.Add(_statusBadgeLabel);
            runGroup.Controls.Add(_nextLoopLabel);
            runGroup.Controls.Add(_loopCountLabel);
            runGroup.Controls.Add(_stopTimerLabel);

            kbTab.Controls.Add(runGroup);
        }

        private void WireEngineEvents()
        {
            _recorder.LiveEventLogged += delegate(string msg)
            {
                if (IsDisposed || !IsHandleCreated) return;
                BeginInvoke(new Action(delegate
                {
                    _recordStatusLabel.Text = "录制中：" + msg;
                }));
            };

            _player.StepExecuting += delegate(int stepIdx)
            {
                if (IsDisposed || !IsHandleCreated) return;
                BeginInvoke(new Action(delegate
                {
                    HighlightExecutingStep(stepIdx);
                }));
            };

            _player.LoopCompleted += delegate(int loops)
            {
                if (IsDisposed || !IsHandleCreated) return;
                BeginInvoke(new Action(delegate
                {
                    _loopCountLabel.Text = "已完成轮数：" + loops;
                }));
            };

            _player.PlaybackStopped += delegate(PlayerStopReason reason, string error)
            {
                if (IsDisposed || !IsHandleCreated) return;
                BeginInvoke(new Action(delegate
                {
                    OnPlaybackStoppedUI(reason, error);
                }));
            };
        }

        private void BindConfigToUI()
        {
            _suppressEvents = true;
            try
            {
                _toggleHotkeyBox.Binding = _config.ToggleHotkey;
                _stopHotkeyBox.Binding = _config.StopHotkey;
                _recordHotkeyBox.Binding = _config.RecordHotkey;

                _topMostCheck.Checked = _config.AlwaysOnTop;
                TopMost = _config.AlwaysOnTop;
                _autoStartCheck.Checked = StartupManager.IsAutoStartEnabled();

                _keepDelayCheck.Checked = _config.RecordKeepRealDelays;
                _holdMsNumeric.Value = Math.Max(10, Math.Min(10000, _config.DefaultHoldMs));
                _delayMsNumeric.Value = Math.Max(1, Math.Min(3600000, _config.DefaultStepDelayMs));

                _enableTimerCheck.Checked = _config.EnableStopTimer;
                _timerMinutesNumeric.Value = (decimal)Math.Max(0.5, Math.Min(1440.0, _config.StopTimerMinutes));
                _timerMinutesNumeric.Enabled = _config.EnableStopTimer;
                _sleepOnEndCheck.Enabled = _config.EnableStopTimer;
                _sleepOnEndCheck.Checked = _config.EnableStopTimer && _config.SleepOnTimerEnd;

                RefreshProfileDropdown();
                UpdateHotkeyLabelsOnButtons();
                _keyboard.SetSelectedKeys(new ushort[] { 0x33 }); // Default highlight '3'
            }
            finally
            {
                _suppressEvents = false;
            }
        }

        private void BindProfileToUI()
        {
            _suppressEvents = true;
            try
            {
                if (_activeProfile == null) return;
                _loopIntervalNumeric.Value = Math.Max(1, Math.Min(86400000, _activeProfile.LoopIntervalMs));
                _loopIntervalHintLabel.Text = string.Format("= {0:0.##} 秒", _activeProfile.LoopIntervalMs / 1000.0);
                _repeatCountNumeric.Value = Math.Max(0, Math.Min(1000000, _activeProfile.RepeatCount));
                _inputModeCombo.SelectedIndex = _activeProfile.UseScanCode ? 0 : 1;
                _runImmediateCheck.Checked = _activeProfile.RunImmediately;
                RefreshStepListView(-1);
                UpdateFlowDurationHint();
            }
            finally
            {
                _suppressEvents = false;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            _hotkeys.Attach(Handle);
            ApplyHotkeysFromUI(false);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _player.Stop(false);
            if (_mousePanel != null) _mousePanel.Stop(false);
            _recorder.Dispose();
            _hotkeys.Dispose();
            _uiTimer.Stop();
            SaveConfigSilently();
            base.OnFormClosing(e);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == NativeInput.WM_HOTKEY)
            {
                HotkeyAction action;
                if (_hotkeys.TryResolveMessage(m.WParam.ToInt32(), out action))
                {
                    if (action == HotkeyAction.ToggleRun)
                    {
                        if (_recorder.IsRecording)
                        {
                            // Ignore while recording
                        }
                        else if (_player.IsRunning)
                        {
                            StopPlayback(false);
                        }
                        else if (_mousePanel != null && _mousePanel.IsRunning)
                        {
                            _mousePanel.Stop(false);
                        }
                        else if (_mainTabs != null && _mainTabs.SelectedIndex == 1 && _mousePanel != null)
                        {
                            _mousePanel.ToggleStartPause();
                        }
                        else
                        {
                            TogglePlayback();
                        }
                    }
                    else if (action == HotkeyAction.StopRun)
                    {
                        if (_recorder.IsRecording) ToggleRecording();
                        else
                        {
                            if (_player.IsRunning) StopPlayback(true);
                            if (_mousePanel != null && _mousePanel.IsRunning) _mousePanel.Stop(true);
                        }
                    }
                    else if (action == HotkeyAction.ToggleRecord)
                    {
                        if (!_player.IsRunning && (_mousePanel == null || !_mousePanel.IsRunning))
                        {
                            if (_mainTabs != null && _mainTabs.SelectedIndex != 0) _mainTabs.SelectedIndex = 0;
                            ToggleRecording();
                        }
                    }
                }
            }
            base.WndProc(ref m);
        }

        // ==================== Hotkey Handling ====================

        private void ApplyHotkeysFromUI(bool showSuccessToast)
        {
            string err;
            bool ok = _hotkeys.ApplyAll(_toggleHotkeyBox.Binding, _stopHotkeyBox.Binding, _recordHotkeyBox.Binding, out err);
            if (!ok)
            {
                if (showSuccessToast)
                {
                    MessageBox.Show(err, "快捷键设置失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                else
                {
                    _statusBadgeLabel.Text = "提示：" + err;
                    _statusBadgeLabel.ForeColor = Color.FromArgb(217, 119, 6);
                }
                return;
            }

            _config.ToggleHotkey = _toggleHotkeyBox.Binding;
            _config.StopHotkey = _stopHotkeyBox.Binding;
            _config.RecordHotkey = _recordHotkeyBox.Binding;
            _recorder.SetIgnoredHotkeys(_config.ToggleHotkey, _config.StopHotkey, _config.RecordHotkey);
            UpdateHotkeyLabelsOnButtons();
            SaveConfigSilently();

            if (showSuccessToast)
            {
                _statusBadgeLabel.Text = "状态：全局快捷键已生效并保存";
                _statusBadgeLabel.ForeColor = Color.FromArgb(22, 163, 74);
            }
        }

        private void ResetDefaultHotkeys()
        {
            _toggleHotkeyBox.Binding = new HotkeyBinding(0, 0x77); // F8
            _stopHotkeyBox.Binding = new HotkeyBinding(0, 0x78);   // F9
            _recordHotkeyBox.Binding = new HotkeyBinding(0, 0x79); // F10
            ApplyHotkeysFromUI(true);
        }

        private void UpdateHotkeyLabelsOnButtons()
        {
            string t = _config.ToggleHotkey.ToDisplayString();
            string s = _config.StopHotkey.ToDisplayString();
            string r = _config.RecordHotkey.ToDisplayString();

            _startPauseBtn.Text = _player.IsRunning ? ("⏸ 暂停 (" + t + ")") : ("▶ 开始执行 (" + t + ")");
            _stopBtn.Text = "■ 停止 (" + s + ")";
            _recordBtn.Text = _recorder.IsRecording ? ("■ 停止录制 (" + r + ")") : ("● 开始录制 (" + r + ")");
            if (_mousePanel != null)
            {
                _mousePanel.UpdateHotkeyLabels(t, s);
            }
        }

        // ==================== Profile Management ====================

        private void RefreshProfileDropdown()
        {
            _suppressEvents = true;
            try
            {
                _profileCombo.Items.Clear();
                int activeIdx = 0;
                for (int i = 0; i < _config.Profiles.Count; i++)
                {
                    _profileCombo.Items.Add(_config.Profiles[i].Name);
                    if (_config.Profiles[i] == _activeProfile) activeIdx = i;
                }
                if (_profileCombo.Items.Count > 0)
                {
                    _profileCombo.SelectedIndex = activeIdx;
                }
            }
            finally
            {
                _suppressEvents = false;
            }
        }

        private void OnProfileChanged()
        {
            if (_suppressEvents || _player.IsRunning) return;
            int idx = _profileCombo.SelectedIndex;
            if (idx >= 0 && idx < _config.Profiles.Count)
            {
                _activeProfile = _config.Profiles[idx];
                _config.ActiveProfileName = _activeProfile.Name;
                BindProfileToUI();
                SaveConfigSilently();
            }
        }

        private void CreateNewProfile()
        {
            if (_player.IsRunning) return;
            string name = PromptInput("新建方案", "请输入新方案名称：", "自定义方案 " + (_config.Profiles.Count + 1));
            if (string.IsNullOrEmpty(name)) return;

            var p = new MacroProfile { Name = EnsureUniqueProfileName(name) };
            _config.Profiles.Add(p);
            _activeProfile = p;
            _config.ActiveProfileName = p.Name;
            RefreshProfileDropdown();
            BindProfileToUI();
            SaveConfigSilently();
        }

        private void DuplicateProfile()
        {
            if (_player.IsRunning || _activeProfile == null) return;
            string name = PromptInput("复制方案", "请输入副本名称：", _activeProfile.Name + " 副本");
            if (string.IsNullOrEmpty(name)) return;

            var copy = _activeProfile.Clone(EnsureUniqueProfileName(name));
            _config.Profiles.Add(copy);
            _activeProfile = copy;
            _config.ActiveProfileName = copy.Name;
            RefreshProfileDropdown();
            BindProfileToUI();
            SaveConfigSilently();
        }

        private void DeleteProfile()
        {
            if (_player.IsRunning || _config.Profiles.Count <= 1)
            {
                MessageBox.Show("至少需要保留一个方案。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (MessageBox.Show("确定要删除方案「" + _activeProfile.Name + "」吗？", "确认删除", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            {
                return;
            }

            _config.Profiles.Remove(_activeProfile);
            _activeProfile = _config.Profiles[0];
            _config.ActiveProfileName = _activeProfile.Name;
            RefreshProfileDropdown();
            BindProfileToUI();
            SaveConfigSilently();
        }

        private void ExportProfileJson()
        {
            if (_activeProfile == null) return;
            using (var dlg = new SaveFileDialog())
            {
                dlg.Filter = "KeyFlow 方案文件 (*.json)|*.json";
                dlg.FileName = SanitizeFileName(_activeProfile.Name) + ".json";
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    try
                    {
                        ConfigStore.ExportProfile(_activeProfile, dlg.FileName);
                        MessageBox.Show("导出成功：" + dlg.FileName, "导出方案", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("导出失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void ImportProfileJson()
        {
            if (_player.IsRunning) return;
            using (var dlg = new OpenFileDialog())
            {
                dlg.Filter = "KeyFlow 方案文件 (*.json)|*.json";
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    try
                    {
                        var imported = ConfigStore.ImportProfile(dlg.FileName);
                        imported.Name = EnsureUniqueProfileName(imported.Name);
                        _config.Profiles.Add(imported);
                        _activeProfile = imported;
                        _config.ActiveProfileName = imported.Name;
                        RefreshProfileDropdown();
                        BindProfileToUI();
                        SaveConfigSilently();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("导入失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private string EnsureUniqueProfileName(string desired)
        {
            string baseName = desired.Trim();
            string candidate = baseName;
            int n = 2;
            while (ProfileNameExists(candidate))
            {
                candidate = baseName + " (" + n + ")";
                n++;
            }
            return candidate;
        }

        private bool ProfileNameExists(string name)
        {
            for (int i = 0; i < _config.Profiles.Count; i++)
            {
                if (string.Equals(_config.Profiles[i].Name, name, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        // ==================== Step Editing & Virtual Keyboard ====================

        private void UpdateSelectedKeysPreview()
        {
            var keys = _keyboard.GetSelectedKeys();
            _selectedKeysLabel.Text = "已选：" + KeyCatalog.FormatChord(keys);
        }

        private void AddSelectedKeysToSteps(string kind)
        {
            if (_player.IsRunning) return;
            var keys = _keyboard.GetSelectedKeys();
            if (keys.Count == 0)
            {
                MessageBox.Show("请先在上方虚拟键盘点击至少一个按键。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            MacroStep step;
            if (kind == MacroStepKind.KeyDown) step = MacroStep.CreateKeyState(true, keys, string.Empty);
            else if (kind == MacroStepKind.KeyUp) step = MacroStep.CreateKeyState(false, keys, string.Empty);
            else step = MacroStep.CreateKeyPress(keys, (int)_holdMsNumeric.Value, string.Empty);

            _config.DefaultHoldMs = (int)_holdMsNumeric.Value;
            InsertOrAppendStep(step);
        }

        private void ReplaceSelectedStepKeys()
        {
            if (_player.IsRunning) return;
            int idx = GetSelectedStepIndex();
            if (idx < 0)
            {
                MessageBox.Show("请先在下方流程列表中选中要替换的步骤。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var keys = _keyboard.GetSelectedKeys();
            if (keys.Count == 0)
            {
                MessageBox.Show("请先在上方虚拟键盘点击至少一个按键。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var step = _activeProfile.Steps[idx];
            if (step.Kind == MacroStepKind.Delay) step.Kind = MacroStepKind.KeyPress;
            step.Keys = keys;
            step.HoldMs = (int)_holdMsNumeric.Value;
            RefreshStepListView(idx);
            SaveConfigSilently();
        }

        private void AddDelayStep()
        {
            if (_player.IsRunning) return;
            int ms = (int)_delayMsNumeric.Value;
            _config.DefaultStepDelayMs = ms;
            InsertOrAppendStep(MacroStep.CreateDelay(ms, string.Empty));
        }

        private void AddMouseClickStep(string mouseButton)
        {
            if (_player.IsRunning) return;
            int hold = (int)_holdMsNumeric.Value;
            InsertOrAppendStep(MacroStep.CreateMouseClick(mouseButton, hold, string.Empty));
        }

        private void InsertOrAppendStep(MacroStep step)
        {
            int idx = GetSelectedStepIndex();
            int insertAt = (idx >= 0 && idx < _activeProfile.Steps.Count) ? (idx + 1) : _activeProfile.Steps.Count;
            _activeProfile.Steps.Insert(insertAt, step);
            RefreshStepListView(insertAt);
            SaveConfigSilently();
        }

        private void OnStepSelected()
        {
            int idx = GetSelectedStepIndex();
            if (idx >= 0 && idx < _activeProfile.Steps.Count)
            {
                var step = _activeProfile.Steps[idx];
                if (step.Kind != MacroStepKind.Delay && step.Keys != null && step.Keys.Count > 0)
                {
                    _keyboard.SetSelectedKeys(step.Keys);
                }
            }
        }

        private void EditSelectedStep()
        {
            if (_player.IsRunning) return;
            int idx = GetSelectedStepIndex();
            if (idx < 0) return;

            using (var dlg = new StepEditDialog(_activeProfile.Steps[idx]))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    _activeProfile.Steps[idx] = dlg.ResultStep;
                    RefreshStepListView(idx);
                    SaveConfigSilently();
                }
            }
        }

        private void MoveSelectedStep(int delta)
        {
            if (_player.IsRunning) return;
            int idx = GetSelectedStepIndex();
            if (idx < 0) return;

            int target = idx + delta;
            if (target < 0 || target >= _activeProfile.Steps.Count) return;

            var item = _activeProfile.Steps[idx];
            _activeProfile.Steps.RemoveAt(idx);
            _activeProfile.Steps.Insert(target, item);
            RefreshStepListView(target);
            SaveConfigSilently();
        }

        private void DuplicateSelectedStep()
        {
            if (_player.IsRunning) return;
            int idx = GetSelectedStepIndex();
            if (idx < 0) return;

            var copy = _activeProfile.Steps[idx].Clone();
            _activeProfile.Steps.Insert(idx + 1, copy);
            RefreshStepListView(idx + 1);
            SaveConfigSilently();
        }

        private void DeleteSelectedStep()
        {
            if (_player.IsRunning) return;
            int idx = GetSelectedStepIndex();
            if (idx < 0) return;

            _activeProfile.Steps.RemoveAt(idx);
            int nextSel = Math.Min(idx, _activeProfile.Steps.Count - 1);
            RefreshStepListView(nextSel);
            SaveConfigSilently();
        }

        private void ClearAllSteps()
        {
            if (_player.IsRunning || _activeProfile.Steps.Count == 0) return;
            if (MessageBox.Show("确定要清空当前方案中的所有步骤吗？", "确认清空", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                _activeProfile.Steps.Clear();
                RefreshStepListView(-1);
                SaveConfigSilently();
            }
        }

        private int GetSelectedStepIndex()
        {
            if (_stepList.SelectedIndices.Count == 0) return -1;
            return _stepList.SelectedIndices[0];
        }

        private void RefreshStepListView(int selectIndex)
        {
            _stepList.BeginUpdate();
            try
            {
                _stepList.Items.Clear();
                for (int i = 0; i < _activeProfile.Steps.Count; i++)
                {
                    var s = _activeProfile.Steps[i];
                    var item = new ListViewItem((i + 1).ToString());
                    item.SubItems.Add(s.GetTypeLabel());
                    item.SubItems.Add(s.GetContentSummary());
                    item.SubItems.Add(s.GetTimingSummary());
                    item.SubItems.Add(s.Note ?? string.Empty);

                    if (s.Kind == MacroStepKind.Delay)
                    {
                        item.ForeColor = Color.FromArgb(14, 116, 144);
                    }
                    else if (s.Keys != null && s.Keys.Count > 1)
                    {
                        item.ForeColor = Color.FromArgb(180, 83, 9);
                    }
                    _stepList.Items.Add(item);
                }

                if (selectIndex >= 0 && selectIndex < _stepList.Items.Count)
                {
                    _stepList.Items[selectIndex].Selected = true;
                    _stepList.EnsureVisible(selectIndex);
                }
            }
            finally
            {
                _stepList.EndUpdate();
                UpdateFlowDurationHint();
            }
        }

        private void UpdateFlowDurationHint()
        {
            if (_flowDurationLabel == null || _activeProfile == null) return;
            int totalMs = _activeProfile.EstimateDurationMs();
            int loopMs = _activeProfile.LoopIntervalMs;
            if (totalMs > 0 && loopMs <= totalMs)
            {
                _flowDurationLabel.Text = string.Format("⚠ 总流程耗时 {0} ms，每轮间隔必须大于总流程时间！", totalMs);
                _flowDurationLabel.ForeColor = Color.FromArgb(220, 38, 38);
            }
            else
            {
                _flowDurationLabel.Text = string.Format("总流程耗时：{0} ms（{1:0.##} 秒）| 间隔合规 ✓", totalMs, totalMs / 1000.0);
                _flowDurationLabel.ForeColor = Color.FromArgb(14, 116, 144);
            }
        }

        private void HighlightExecutingStep(int stepIdx)
        {
            for (int i = 0; i < _stepList.Items.Count; i++)
            {
                _stepList.Items[i].BackColor = (i == stepIdx) ? Color.FromArgb(219, 234, 254) : Color.White;
            }
        }

        // ==================== Macro Recording ====================

        private void ToggleRecording()
        {
            if (_player.IsRunning) return;

            if (!_recorder.IsRecording)
            {
                _recorder.SetIgnoredHotkeys(_config.ToggleHotkey, _config.StopHotkey, _config.RecordHotkey);
                if (!_recorder.Start())
                {
                    MessageBox.Show("无法启动键盘录制钩子，请确认程序具有管理员权限。", "录制失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                SetEditingEnabled(false);
                _recordBtn.Enabled = true;
                _recordBtn.BackColor = Color.FromArgb(185, 28, 28);
                _recordStatusLabel.Text = "录制中... 请在任意窗口按键，按 " + _config.RecordHotkey.ToDisplayString() + " 结束";
                _recordStatusLabel.ForeColor = Color.FromArgb(220, 38, 38);
                UpdateHotkeyLabelsOnButtons();
            }
            else
            {
                var recorded = _recorder.Stop(_keepDelayCheck.Checked, (int)_delayMsNumeric.Value, (int)_holdMsNumeric.Value);
                SetEditingEnabled(true);
                _recordBtn.BackColor = Color.FromArgb(220, 38, 38);
                UpdateHotkeyLabelsOnButtons();

                if (recorded.Count > 0)
                {
                    if (!_appendRecordCheck.Checked)
                    {
                        _activeProfile.Steps.Clear();
                    }
                    _activeProfile.Steps.AddRange(recorded);
                    RefreshStepListView(_activeProfile.Steps.Count - 1);
                    SaveConfigSilently();
                    _recordStatusLabel.Text = "录制完成：已写入 " + recorded.Count + " 个步骤";
                    _recordStatusLabel.ForeColor = Color.FromArgb(22, 163, 74);
                }
                else
                {
                    _recordStatusLabel.Text = "录制已结束（未捕获到有效按键）";
                    _recordStatusLabel.ForeColor = Color.FromArgb(100, 116, 139);
                }
            }
        }

        // ==================== Playback & Power ====================

        private void OnProfileSettingsChanged()
        {
            if (_suppressEvents || _activeProfile == null) return;
            _activeProfile.LoopIntervalMs = (int)_loopIntervalNumeric.Value;
            _loopIntervalHintLabel.Text = string.Format("= {0:0.##} 秒", _activeProfile.LoopIntervalMs / 1000.0);
            _activeProfile.RepeatCount = (int)_repeatCountNumeric.Value;
            _activeProfile.UseScanCode = (_inputModeCombo.SelectedIndex == 0);
            _activeProfile.RunImmediately = _runImmediateCheck.Checked;
            UpdateFlowDurationHint();
            SaveConfigSilently();
        }

        private void TogglePlayback()
        {
            if (_recorder.IsRecording) return;

            if (_player.IsRunning)
            {
                StopPlayback(false);
            }
            else
            {
                StartPlayback();
            }
        }

        private void StartPlayback()
        {
            if (_mousePanel != null && _mousePanel.IsRunning)
            {
                _mousePanel.Stop(false);
            }
            if (_activeProfile == null || _activeProfile.Steps == null || _activeProfile.Steps.Count == 0)
            {
                MessageBox.Show("当前流程没有任何步骤，请先通过虚拟键盘添加或录制按键。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            int totalMs = _activeProfile.EstimateDurationMs();
            if (_activeProfile.LoopIntervalMs <= totalMs)
            {
                int suggestedMs = totalMs + 100;
                var ans = MessageBox.Show(
                    string.Format("每轮间隔（{0} ms）必须大于总流程耗时（{1} ms）！\n\n是否自动将每轮间隔调整为 {2} ms 并立即开始执行？",
                        _activeProfile.LoopIntervalMs, totalMs, suggestedMs),
                    "每轮间隔过小",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning);

                if (ans == DialogResult.Yes)
                {
                    _loopIntervalNumeric.Value = Math.Min(86400000, suggestedMs);
                }
                else
                {
                    return;
                }
            }

            try
            {
                _player.Start(_activeProfile, _enableTimerCheck.Checked, (double)_timerMinutesNumeric.Value);
                SetEditingEnabled(false);
                _startPauseBtn.BackColor = Color.FromArgb(220, 38, 38);
                _statusBadgeLabel.Text = "状态：运行中 — " + _activeProfile.Name;
                _statusBadgeLabel.ForeColor = Color.FromArgb(22, 163, 74);
                UpdateHotkeyLabelsOnButtons();
            }
            catch (Exception ex)
            {
                MessageBox.Show("启动失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void StopPlayback(bool resetCount)
        {
            _player.Stop(resetCount);
            if (resetCount)
            {
                _loopCountLabel.Text = "已完成轮数：0";
            }
        }

        private void OnPlaybackStoppedUI(PlayerStopReason reason, string error)
        {
            HighlightExecutingStep(-1);
            SetEditingEnabled(true);
            _startPauseBtn.BackColor = Color.FromArgb(37, 99, 235);
            UpdateHotkeyLabelsOnButtons();
            _nextLoopLabel.Text = "下轮倒计时：--";

            if (reason == PlayerStopReason.Error)
            {
                _statusBadgeLabel.Text = "状态：运行出错 — " + error;
                _statusBadgeLabel.ForeColor = Color.FromArgb(220, 38, 38);
            }
            else if (reason == PlayerStopReason.RepeatCompleted)
            {
                _statusBadgeLabel.Text = "状态：已完成指定循环次数";
                _statusBadgeLabel.ForeColor = Color.FromArgb(37, 99, 235);
            }
            else if (reason == PlayerStopReason.TimerExpired)
            {
                _statusBadgeLabel.Text = "状态：倒计时已结束，已自动停止";
                _statusBadgeLabel.ForeColor = Color.FromArgb(37, 99, 235);

                if (_enableTimerCheck.Checked && _sleepOnEndCheck.Checked)
                {
                    using (var dlg = new SleepConfirmForm())
                    {
                        dlg.ShowDialog(this);
                        if (dlg.ShouldSleep)
                        {
                            PowerManager.EnterSleepMode();
                        }
                    }
                }
            }
            else
            {
                _statusBadgeLabel.Text = "状态：已停止";
                _statusBadgeLabel.ForeColor = Color.FromArgb(71, 85, 105);
            }
        }

        private void RefreshLiveStatus()
        {
            if (!_player.IsRunning)
            {
                _stopTimerLabel.Text = _enableTimerCheck.Checked
                    ? string.Format("定时停止：待开始（{0:0.0} 分钟{1}）", _timerMinutesNumeric.Value, _sleepOnEndCheck.Checked ? "，结束后睡眠" : "")
                    : "定时停止：未开启";
                return;
            }

            double remLoop = (_player.NextLoopAtUtc - DateTime.UtcNow).TotalSeconds;
            if (remLoop < 0) remLoop = 0;
            _nextLoopLabel.Text = string.Format("下轮倒计时：{0:0.0} 秒", remLoop);

            if (_player.HasStopTimer)
            {
                TimeSpan rem = _player.StopAtUtc - DateTime.UtcNow;
                if (rem.TotalSeconds < 0) rem = TimeSpan.Zero;
                string suffix = _sleepOnEndCheck.Checked ? "（结束后睡眠）" : "（仅停止）";
                if (rem.TotalHours >= 1)
                {
                    _stopTimerLabel.Text = string.Format("定时剩余：{0} 小时 {1:D2} 分 {2:D2} 秒{3}",
                        (int)rem.TotalHours, rem.Minutes, rem.Seconds, suffix);
                }
                else
                {
                    _stopTimerLabel.Text = string.Format("定时剩余：{0} 分 {1:D2} 秒{2}",
                        (int)rem.TotalMinutes, rem.Seconds, suffix);
                }
            }
            else
            {
                _stopTimerLabel.Text = "定时停止：未开启";
            }
        }

        private void SetEditingEnabled(bool enabled)
        {
            _profileCombo.Enabled = enabled;
            _keyboard.Enabled = enabled;
            _stepList.Enabled = enabled;
            _loopIntervalNumeric.Enabled = enabled;
            _repeatCountNumeric.Enabled = enabled;
            _inputModeCombo.Enabled = enabled;
            _runImmediateCheck.Enabled = enabled;
            _enableTimerCheck.Enabled = enabled;
            _timerMinutesNumeric.Enabled = enabled && _enableTimerCheck.Checked;
            _sleepOnEndCheck.Enabled = enabled && _enableTimerCheck.Checked;
            _recordBtn.Enabled = enabled || _recorder.IsRecording;
        }

        private void OnAutoStartToggled()
        {
            if (_suppressEvents) return;
            string err;
            bool desired = _autoStartCheck.Checked;
            if (!StartupManager.SetAutoStart(desired, Application.ExecutablePath, out err))
            {
                _suppressEvents = true;
                _autoStartCheck.Checked = !desired;
                _suppressEvents = false;
                MessageBox.Show("设置开机管理员自启失败：\n" + err, "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void SaveConfigSilently()
        {
            try
            {
                ConfigStore.Save(_config, ConfigStore.DefaultConfigPath);
            }
            catch
            {
                // Non-fatal in read-only directories
            }
        }

        // ==================== UI Helpers ====================

        private static Button MakeSmallBtn(string text, int x, int y, int width)
        {
            var btn = new Button
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(width, 26),
                BackColor = Color.FromArgb(241, 245, 249),
                ForeColor = Color.FromArgb(15, 23, 42),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
            return btn;
        }

        private static Button MakeAccentBtn(string text, int x, int y, int width, int height, Color bg)
        {
            var btn = new Button
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(width, height),
                BackColor = bg,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            return btn;
        }

        private static string PromptInput(string title, string prompt, string defaultValue)
        {
            using (var form = new Form())
            {
                form.Text = title;
                form.FormBorderStyle = FormBorderStyle.FixedDialog;
                form.StartPosition = FormStartPosition.CenterParent;
                form.MaximizeBox = false;
                form.MinimizeBox = false;
                form.ClientSize = new Size(340, 128);
                form.Font = new Font("Microsoft YaHei UI", 9.0f);

                var lbl = new Label { Text = prompt, Location = new Point(16, 14), AutoSize = true };
                var tb = new TextBox { Text = defaultValue, Location = new Point(16, 40), Width = 308 };
                var ok = new Button { Text = "确定", Location = new Point(156, 80), Size = new Size(80, 30), DialogResult = DialogResult.OK };
                var cancel = new Button { Text = "取消", Location = new Point(244, 80), Size = new Size(80, 30), DialogResult = DialogResult.Cancel };

                form.Controls.Add(lbl);
                form.Controls.Add(tb);
                form.Controls.Add(ok);
                form.Controls.Add(cancel);
                form.AcceptButton = ok;
                form.CancelButton = cancel;

                if (form.ShowDialog() == DialogResult.OK)
                {
                    return tb.Text.Trim();
                }
                return null;
            }
        }

        private static string SanitizeFileName(string name)
        {
            char[] invalid = Path.GetInvalidFileNameChars();
            string s = name;
            for (int i = 0; i < invalid.Length; i++)
            {
                s = s.Replace(invalid[i], '_');
            }
            return string.IsNullOrEmpty(s) ? "profile" : s;
        }
    }
}
