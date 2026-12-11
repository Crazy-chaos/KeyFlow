using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using KeyFlow.Core;
using KeyFlow.Models;

namespace KeyFlow.UI
{
    public sealed class MainForm : Form
    {
        private const string GitHubRepoUrl = "https://github.com/Crazy-chaos/KeyFlow";

        private readonly AppConfig _config;
        private MacroProfile _activeProfile;
        private readonly HotkeyManager _hotkeys = new HotkeyManager();
        private readonly MacroRecorder _recorder = new MacroRecorder();
        private readonly MacroPlayer _player = new MacroPlayer();
        private readonly System.Windows.Forms.Timer _uiTimer;
        private readonly System.Windows.Forms.Timer _pickTimer;
        private int _pickCountdown;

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

        // Unified mouse action builder bar
        private ComboBox _mouseBtnCombo;
        private ComboBox _mouseClickTypeCombo;
        private ComboBox _mousePosModeCombo;
        private Label _mouseXLabel;
        private NumericUpDown _mouseXNumeric;
        private Label _mouseYLabel;
        private NumericUpDown _mouseYNumeric;
        private NumericUpDown _mouseMoveDurNumeric;
        private Button _pickPosBtn;

        // Workflow list & unified keyboard+mouse recorder controls
        private ListView _stepList;
        private Label _liveCursorLabel;
        private Button _recordBtn;
        private CheckBox _recKeyboardCheck;
        private CheckBox _recMouseClickCheck;
        private CheckBox _recMouseMoveCheck;
        private ComboBox _recMoveModeCombo;
        private CheckBox _keepDelayCheck;
        private CheckBox _appendRecordCheck;
        private NumericUpDown _recMinPxNumeric;
        private Label _recordStatusLabel;

        // Playback, jitter & timer/sleep panel
        private NumericUpDown _loopIntervalNumeric;
        private Label _loopIntervalHintLabel;
        private Label _flowDurationLabel;
        private NumericUpDown _jitterNumeric;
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

            Text = "KeyFlow v1.1 - Windows 开源可视化键鼠宏、连点器与流程工具";
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            Font = new Font("Microsoft YaHei UI", 9.0f);
            ClientSize = new Size(1060, 842);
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

            _pickTimer = new System.Windows.Forms.Timer { Interval = 1000 };
            _pickTimer.Tick += delegate { OnPickCoordinateTick(); };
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

            var applyHotkeyBtn = MakeAccentBtn("应用热键", 786, 40, 78, 26, Color.FromArgb(37, 99, 235));
            applyHotkeyBtn.Click += delegate { ApplyHotkeysFromUI(true); };
            topPanel.Controls.Add(applyHotkeyBtn);

            var resetHotkeyBtn = MakeSmallBtn("恢复默认", 868, 40, 72);
            resetHotkeyBtn.Click += delegate { ResetDefaultHotkeys(); };
            topPanel.Controls.Add(resetHotkeyBtn);

            var githubBtn = MakeAccentBtn("GitHub ↗", 944, 40, 82, 26, Color.FromArgb(30, 41, 59));
            githubBtn.Click += delegate { OpenGitHubRepo(); };
            topPanel.Controls.Add(githubBtn);

            Controls.Add(topPanel);

            // ========== 2. Unified Visual Keyboard + Mouse Action Builder ==========
            var builderGroup = new GroupBox
            {
                Text = "可视化虚拟键盘 && 鼠标连点/移动构建区（鼠标点选按键、多键组合、鼠标点击/相对移动距离/固定坐标/滚轮）",
                Location = new Point(12, 94),
                Size = new Size(1036, 362),
                BackColor = Color.White
            };

            _keyboard = new VirtualKeyboardControl
            {
                Location = new Point(10, 20),
                Size = new Size(1016, 252)
            };
            _keyboard.SelectionChanged += delegate { UpdateSelectedKeysPreview(); };
            builderGroup.Controls.Add(_keyboard);

            // Row A: Keyboard & Delay quick-add bar
            int kbRowY = 280;
            _multiSelectCheck = new CheckBox
            {
                Text = "多选组合键",
                Location = new Point(12, kbRowY + 4),
                AutoSize = true,
                Checked = true
            };
            _multiSelectCheck.CheckedChanged += delegate { _keyboard.MultiSelectMode = _multiSelectCheck.Checked; };
            builderGroup.Controls.Add(_multiSelectCheck);

            _selectedKeysLabel = new Label
            {
                Text = "已选：3",
                Location = new Point(108, kbRowY + 4),
                Size = new Size(206, 22),
                Font = new Font("Microsoft YaHei UI", 9f, FontStyle.Bold),
                ForeColor = Color.FromArgb(37, 99, 235),
                AutoEllipsis = true
            };
            builderGroup.Controls.Add(_selectedKeysLabel);

            var clearSelBtn = MakeSmallBtn("清空", 318, kbRowY, 48);
            clearSelBtn.Click += delegate { _keyboard.ClearSelection(); };
            builderGroup.Controls.Add(clearSelBtn);

            builderGroup.Controls.Add(new Label { Text = "按下(ms):", Location = new Point(374, kbRowY + 4), AutoSize = true });
            _holdMsNumeric = new NumericUpDown { Location = new Point(438, kbRowY + 1), Width = 62, Minimum = 5, Maximum = 10000, Increment = 10, Value = 60 };
            builderGroup.Controls.Add(_holdMsNumeric);

            var addKeyBtn = MakeAccentBtn("+ 添加按键", 506, kbRowY, 92, 26, Color.FromArgb(37, 99, 235));
            addKeyBtn.Click += delegate { AddSelectedKeysToSteps(MacroStepKind.KeyPress); };
            builderGroup.Controls.Add(addKeyBtn);

            var replaceKeyBtn = MakeSmallBtn("替换选中行", 604, kbRowY, 82);
            replaceKeyBtn.Click += delegate { ReplaceSelectedStepKeys(); };
            builderGroup.Controls.Add(replaceKeyBtn);

            var addDownBtn = MakeSmallBtn("按住", 690, kbRowY, 44);
            addDownBtn.Click += delegate { AddSelectedKeysToSteps(MacroStepKind.KeyDown); };
            var addUpBtn = MakeSmallBtn("松开", 738, kbRowY, 44);
            addUpBtn.Click += delegate { AddSelectedKeysToSteps(MacroStepKind.KeyUp); };
            builderGroup.Controls.Add(addDownBtn);
            builderGroup.Controls.Add(addUpBtn);

            builderGroup.Controls.Add(new Label { Text = "延时(ms):", Location = new Point(792, kbRowY + 4), AutoSize = true });
            _delayMsNumeric = new NumericUpDown { Location = new Point(856, kbRowY + 1), Width = 68, Minimum = 1, Maximum = 3600000, Increment = 10, Value = 30 };
            builderGroup.Controls.Add(_delayMsNumeric);

            var addDelayBtn = MakeAccentBtn("+ 添加延时", 930, kbRowY, 94, 26, Color.FromArgb(14, 116, 144));
            addDelayBtn.Click += delegate { AddDelayStep(); };
            builderGroup.Controls.Add(addDelayBtn);

            // Row B: Unified Mouse click / relative move / absolute move / wheel strip
            var mouseBar = new Panel
            {
                Location = new Point(10, 314),
                Size = new Size(1016, 38),
                BackColor = Color.FromArgb(245, 243, 255),
                BorderStyle = BorderStyle.FixedSingle
            };

            int my = 6;
            mouseBar.Controls.Add(new Label
            {
                Text = "鼠标：",
                Location = new Point(6, my + 4),
                AutoSize = true,
                Font = new Font("Microsoft YaHei UI", 8.8f, FontStyle.Bold),
                ForeColor = Color.FromArgb(79, 70, 229)
            });

            _mouseBtnCombo = new ComboBox { Location = new Point(50, my), Width = 70, DropDownStyle = ComboBoxStyle.DropDownList };
            _mouseBtnCombo.Items.Add("左键");
            _mouseBtnCombo.Items.Add("右键");
            _mouseBtnCombo.Items.Add("中键");
            _mouseBtnCombo.Items.Add("侧键1");
            _mouseBtnCombo.Items.Add("侧键2");
            _mouseBtnCombo.SelectedIndex = 0;
            mouseBar.Controls.Add(_mouseBtnCombo);

            _mouseClickTypeCombo = new ComboBox { Location = new Point(124, my), Width = 58, DropDownStyle = ComboBoxStyle.DropDownList };
            _mouseClickTypeCombo.Items.Add("单击");
            _mouseClickTypeCombo.Items.Add("双击");
            _mouseClickTypeCombo.SelectedIndex = 0;
            mouseBar.Controls.Add(_mouseClickTypeCombo);

            _mousePosModeCombo = new ComboBox { Location = new Point(186, my), Width = 84, DropDownStyle = ComboBoxStyle.DropDownList };
            _mousePosModeCombo.Items.Add("当前位置");
            _mousePosModeCombo.Items.Add("固定坐标");
            _mousePosModeCombo.Items.Add("相对移动");
            _mousePosModeCombo.SelectedIndex = 0;
            _mousePosModeCombo.SelectedIndexChanged += delegate { SyncMouseBuilderMode(); };
            mouseBar.Controls.Add(_mousePosModeCombo);

            _mouseXLabel = new Label { Text = "X:", Location = new Point(275, my + 4), Width = 24, TextAlign = ContentAlignment.MiddleRight };
            mouseBar.Controls.Add(_mouseXLabel);
            _mouseXNumeric = new NumericUpDown { Location = new Point(300, my + 1), Width = 58, Minimum = -20000, Maximum = 20000, Value = 0, Enabled = false };
            mouseBar.Controls.Add(_mouseXNumeric);

            _mouseYLabel = new Label { Text = "Y:", Location = new Point(360, my + 4), Width = 24, TextAlign = ContentAlignment.MiddleRight };
            mouseBar.Controls.Add(_mouseYLabel);
            _mouseYNumeric = new NumericUpDown { Location = new Point(385, my + 1), Width = 58, Minimum = -20000, Maximum = 20000, Value = 0, Enabled = false };
            mouseBar.Controls.Add(_mouseYNumeric);

            mouseBar.Controls.Add(new Label { Text = "移时:", Location = new Point(447, my + 4), AutoSize = true });
            _mouseMoveDurNumeric = new NumericUpDown { Location = new Point(482, my + 1), Width = 52, Minimum = 0, Maximum = 10000, Increment = 10, Value = 0, Enabled = false };
            mouseBar.Controls.Add(_mouseMoveDurNumeric);

            _pickPosBtn = MakeSmallBtn("◎ 拾取", 538, my, 64);
            _pickPosBtn.Click += delegate { StartCoordinatePick(); };
            mouseBar.Controls.Add(_pickPosBtn);

            var addMouseClickBtn = MakeAccentBtn("+ 鼠标点击", 606, my, 84, 25, Color.FromArgb(79, 70, 229));
            addMouseClickBtn.Click += delegate { AddMouseClickFromBuilder(); };
            mouseBar.Controls.Add(addMouseClickBtn);

            var addMouseMoveBtn = MakeAccentBtn("+ 鼠标移动", 694, my, 84, 25, Color.FromArgb(13, 148, 136));
            addMouseMoveBtn.Click += delegate { AddMouseMoveFromBuilder(); };
            mouseBar.Controls.Add(addMouseMoveBtn);

            var addMouseDownBtn = MakeSmallBtn("按住", 782, my, 46);
            addMouseDownBtn.Click += delegate { AddMouseStateFromBuilder(true); };
            var addMouseUpBtn = MakeSmallBtn("松开", 832, my, 46);
            addMouseUpBtn.Click += delegate { AddMouseStateFromBuilder(false); };
            mouseBar.Controls.Add(addMouseDownBtn);
            mouseBar.Controls.Add(addMouseUpBtn);

            var wheelUpBtn = MakeSmallBtn("滚轮↑", 884, my, 58);
            wheelUpBtn.Click += delegate { InsertOrAppendStep(MacroStep.CreateMouseWheel(120, "向上滚动")); };
            var wheelDownBtn = MakeSmallBtn("滚轮↓", 946, my, 58);
            wheelDownBtn.Click += delegate { InsertOrAppendStep(MacroStep.CreateMouseWheel(-120, "向下滚动")); };
            mouseBar.Controls.Add(wheelUpBtn);
            mouseBar.Controls.Add(wheelDownBtn);

            builderGroup.Controls.Add(mouseBar);
            Controls.Add(builderGroup);

            // ========== 3. Bottom Left: Unified Workflow List + Keyboard/Mouse Recorder ==========
            var flowGroup = new GroupBox
            {
                Text = "统一键鼠宏流程（按顺序执行，支持键盘 + 鼠标连点 + 移动距离混合编排，双击可编辑）",
                Location = new Point(12, 464),
                Size = new Size(640, 342),
                BackColor = Color.White
            };

            _stepList = new ListView
            {
                Location = new Point(12, 22),
                Size = new Size(616, 204),
                View = View.Details,
                FullRowSelect = true,
                GridLines = true,
                MultiSelect = false,
                HideSelection = false
            };
            _stepList.Columns.Add("#", 36);
            _stepList.Columns.Add("类型", 74);
            _stepList.Columns.Add("动作内容", 252);
            _stepList.Columns.Add("时长", 98);
            _stepList.Columns.Add("备注", 132);
            _stepList.DoubleClick += delegate { EditSelectedStep(); };
            _stepList.SelectedIndexChanged += delegate { OnStepSelected(); };
            flowGroup.Controls.Add(_stepList);

            int btnY = 234;
            var upBtn = MakeSmallBtn("↑ 上移", 12, btnY, 62);
            upBtn.Click += delegate { MoveSelectedStep(-1); };
            var downBtn = MakeSmallBtn("↓ 下移", 78, btnY, 62);
            downBtn.Click += delegate { MoveSelectedStep(1); };
            var editBtn = MakeSmallBtn("编辑", 144, btnY, 52);
            editBtn.Click += delegate { EditSelectedStep(); };
            var dupStepBtn = MakeSmallBtn("复制", 200, btnY, 52);
            dupStepBtn.Click += delegate { DuplicateSelectedStep(); };
            var delStepBtn = MakeSmallBtn("删除", 256, btnY, 52);
            delStepBtn.Click += delegate { DeleteSelectedStep(); };
            var clearStepsBtn = MakeSmallBtn("清空流程", 312, btnY, 72);
            clearStepsBtn.Click += delegate { ClearAllSteps(); };

            flowGroup.Controls.Add(upBtn);
            flowGroup.Controls.Add(downBtn);
            flowGroup.Controls.Add(editBtn);
            flowGroup.Controls.Add(dupStepBtn);
            flowGroup.Controls.Add(delStepBtn);
            flowGroup.Controls.Add(clearStepsBtn);

            _liveCursorLabel = new Label
            {
                Text = "实时光标：(0, 0)",
                Location = new Point(450, btnY + 5),
                Size = new Size(178, 18),
                TextAlign = ContentAlignment.MiddleRight,
                ForeColor = Color.FromArgb(71, 85, 105)
            };
            flowGroup.Controls.Add(_liveCursorLabel);

            // Unified Keyboard + Mouse Recording Sub-panel
            var recPanel = new Panel
            {
                Location = new Point(12, 268),
                Size = new Size(616, 64),
                BackColor = Color.FromArgb(254, 242, 242),
                BorderStyle = BorderStyle.FixedSingle
            };

            _recordBtn = MakeAccentBtn("● 开始录制 (F10)", 6, 5, 134, 26, Color.FromArgb(220, 38, 38));
            _recordBtn.Click += delegate { ToggleRecording(); };
            recPanel.Controls.Add(_recordBtn);

            _recKeyboardCheck = new CheckBox { Text = "录制键盘", Location = new Point(148, 9), AutoSize = true, Checked = true };
            _recKeyboardCheck.CheckedChanged += delegate { OnRecordOptionChanged(); };
            recPanel.Controls.Add(_recKeyboardCheck);

            _recMouseClickCheck = new CheckBox { Text = "录制鼠标点击", Location = new Point(226, 9), AutoSize = true, Checked = true };
            _recMouseClickCheck.CheckedChanged += delegate { OnRecordOptionChanged(); };
            recPanel.Controls.Add(_recMouseClickCheck);

            _recMouseMoveCheck = new CheckBox { Text = "录制鼠标移动", Location = new Point(328, 9), AutoSize = true, Checked = false };
            _recMouseMoveCheck.CheckedChanged += delegate { OnRecordOptionChanged(); };
            recPanel.Controls.Add(_recMouseMoveCheck);

            _recMoveModeCombo = new ComboBox
            {
                Location = new Point(432, 6),
                Width = 174,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Enabled = false
            };
            _recMoveModeCombo.Items.Add("相对移动距离 (ΔX, ΔY)");
            _recMoveModeCombo.Items.Add("固定屏幕坐标 (X, Y)");
            _recMoveModeCombo.SelectedIndex = 0;
            _recMoveModeCombo.SelectedIndexChanged += delegate { OnRecordOptionChanged(); };
            recPanel.Controls.Add(_recMoveModeCombo);

            _keepDelayCheck = new CheckBox { Text = "保留真实延时", Location = new Point(8, 38), AutoSize = true, Checked = true };
            _keepDelayCheck.CheckedChanged += delegate { OnRecordOptionChanged(); };
            recPanel.Controls.Add(_keepDelayCheck);

            _appendRecordCheck = new CheckBox { Text = "追加末尾", Location = new Point(112, 38), AutoSize = true, Checked = true };
            recPanel.Controls.Add(_appendRecordCheck);

            recPanel.Controls.Add(new Label { Text = "移动阈值(px):", Location = new Point(194, 39), AutoSize = true, ForeColor = Color.FromArgb(71, 85, 105) });
            _recMinPxNumeric = new NumericUpDown
            {
                Location = new Point(282, 36),
                Width = 50,
                Minimum = 3,
                Maximum = 500,
                Value = 15,
                Enabled = false
            };
            _recMinPxNumeric.ValueChanged += delegate { OnRecordOptionChanged(); };
            recPanel.Controls.Add(_recMinPxNumeric);

            _recordStatusLabel = new Label
            {
                Text = "录制状态：就绪",
                Location = new Point(340, 39),
                Size = new Size(268, 18),
                ForeColor = Color.FromArgb(100, 116, 139),
                AutoEllipsis = true
            };
            recPanel.Controls.Add(_recordStatusLabel);

            flowGroup.Controls.Add(recPanel);
            Controls.Add(flowGroup);

            // ========== 4. Bottom Right: Execution, Quick Click Presets, Jitter, Timer & Sleep ==========
            var runGroup = new GroupBox
            {
                Text = "运行控制、连点频率、定时停止与睡眠",
                Location = new Point(662, 464),
                Size = new Size(386, 342),
                BackColor = Color.White
            };

            int ry = 20;
            runGroup.Controls.Add(new Label { Text = "每轮间隔 (ms):", Location = new Point(14, ry + 3), AutoSize = true });
            _loopIntervalNumeric = new NumericUpDown
            {
                Location = new Point(114, ry),
                Width = 108,
                Minimum = 5,
                Maximum = 86400000,
                Increment = 100,
                Value = 20000
            };
            _loopIntervalNumeric.ValueChanged += delegate { OnProfileSettingsChanged(); };
            runGroup.Controls.Add(_loopIntervalNumeric);

            _loopIntervalHintLabel = new Label
            {
                Text = "= 20 秒",
                Location = new Point(228, ry + 3),
                Size = new Size(146, 18),
                ForeColor = Color.FromArgb(71, 85, 105)
            };
            runGroup.Controls.Add(_loopIntervalHintLabel);

            // Quick loop-interval presets (great for switching between rapid auto-clicker & AFK macros!)
            ry += 28;
            runGroup.Controls.Add(new Label { Text = "快捷频率:", Location = new Point(14, ry + 4), AutoSize = true, ForeColor = Color.FromArgb(100, 116, 139) });
            int[] quickMs = new int[] { 50, 100, 500, 1000, 20000 };
            string[] quickLabels = new string[] { "50ms", "100ms", "500ms", "1秒", "20秒" };
            int qx = 80;
            for (int i = 0; i < quickMs.Length; i++)
            {
                int msVal = quickMs[i];
                var qbtn = MakeSmallBtn(quickLabels[i], qx, ry, 54);
                qbtn.Height = 23;
                qbtn.Click += delegate
                {
                    if (_player.IsRunning) return;
                    _loopIntervalNumeric.Value = msVal;
                };
                runGroup.Controls.Add(qbtn);
                qx += 58;
            }

            ry += 27;
            _flowDurationLabel = new Label
            {
                Text = "总流程耗时：60 ms（0.06 秒）| 间隔合规 ✓",
                Location = new Point(14, ry),
                Size = new Size(360, 18),
                Font = new Font("Microsoft YaHei UI", 8.2f),
                ForeColor = Color.FromArgb(14, 116, 144),
                AutoEllipsis = true
            };
            runGroup.Controls.Add(_flowDurationLabel);

            ry += 23;
            runGroup.Controls.Add(new Label { Text = "随机抖动(±ms):", Location = new Point(14, ry + 3), AutoSize = true });
            _jitterNumeric = new NumericUpDown
            {
                Location = new Point(114, ry),
                Width = 70,
                Minimum = 0,
                Maximum = 60000,
                Increment = 5,
                Value = 0
            };
            _jitterNumeric.ValueChanged += delegate { OnProfileSettingsChanged(); };
            runGroup.Controls.Add(_jitterNumeric);

            runGroup.Controls.Add(new Label { Text = "次数(0=无限):", Location = new Point(194, ry + 3), AutoSize = true });
            _repeatCountNumeric = new NumericUpDown
            {
                Location = new Point(286, ry),
                Width = 84,
                Minimum = 0,
                Maximum = 10000000,
                Value = 0
            };
            _repeatCountNumeric.ValueChanged += delegate { OnProfileSettingsChanged(); };
            runGroup.Controls.Add(_repeatCountNumeric);

            ry += 30;
            runGroup.Controls.Add(new Label { Text = "键盘模拟:", Location = new Point(14, ry + 3), AutoSize = true });
            _inputModeCombo = new ComboBox
            {
                Location = new Point(84, ry),
                Width = 286,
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
                Size = new Size(362, 58),
                BackColor = Color.FromArgb(248, 250, 252),
                BorderStyle = BorderStyle.FixedSingle
            };

            _enableTimerCheck = new CheckBox { Text = "定时停止，运行", Location = new Point(8, 6), AutoSize = true };
            _timerMinutesNumeric = new NumericUpDown
            {
                Location = new Point(126, 3),
                Width = 68,
                DecimalPlaces = 1,
                Increment = 10m,
                Minimum = 0.5m,
                Maximum = 1440m,
                Value = 60.0m,
                Enabled = false
            };
            var minUnitLabel = new Label { Text = "分钟后停止", Location = new Point(200, 7), AutoSize = true };

            _sleepOnEndCheck = new CheckBox
            {
                Text = "倒计时结束后电脑进入睡眠模式（10秒缓冲）",
                Location = new Point(8, 32),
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
            ry += 64;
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

            Controls.Add(runGroup);

            // ========== 5. Bottom Footer: Open-source GitHub Repo Link ==========
            var footerPanel = new Panel
            {
                Location = new Point(12, 812),
                Size = new Size(1036, 24),
                BackColor = Color.Transparent
            };

            var footerPrefix = new Label
            {
                Text = "KeyFlow v1.1.1 (MIT 开源)  |  GitHub 仓库：",
                Location = new Point(2, 3),
                AutoSize = true,
                Font = new Font("Microsoft YaHei UI", 8.5f),
                ForeColor = Color.FromArgb(100, 116, 139)
            };
            footerPanel.Controls.Add(footerPrefix);

            var repoLink = new LinkLabel
            {
                Text = GitHubRepoUrl,
                Location = new Point(256, 3),
                AutoSize = true,
                Font = new Font("Microsoft YaHei UI", 8.5f),
                LinkColor = Color.FromArgb(37, 99, 235),
                ActiveLinkColor = Color.FromArgb(29, 78, 216),
                VisitedLinkColor = Color.FromArgb(37, 99, 235),
                LinkBehavior = LinkBehavior.HoverUnderline
            };
            repoLink.LinkClicked += delegate { OpenGitHubRepo(); };
            footerPanel.Controls.Add(repoLink);

            var footerRight = new Label
            {
                Text = "欢迎 Star / Issue 反馈",
                Location = new Point(896, 3),
                Size = new Size(138, 18),
                TextAlign = ContentAlignment.MiddleRight,
                Font = new Font("Microsoft YaHei UI", 8.5f),
                ForeColor = Color.FromArgb(148, 163, 184)
            };
            footerPanel.Controls.Add(footerRight);

            Controls.Add(footerPanel);
        }

        private void OpenGitHubRepo()
        {
            try
            {
                Process.Start(new ProcessStartInfo(GitHubRepoUrl) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                MessageBox.Show("无法打开浏览器，请手动访问：\n" + GitHubRepoUrl + "\n\n" + ex.Message,
                    "GitHub 仓库", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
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

                _recKeyboardCheck.Checked = _config.RecordKeyboard;
                _recMouseClickCheck.Checked = _config.RecordMouseClicks;
                _recMouseMoveCheck.Checked = _config.RecordMouseMove;
                _recMoveModeCombo.SelectedIndex = _config.RecordMouseMoveMode == MouseMoveMode.Absolute ? 1 : 0;
                _recMoveModeCombo.Enabled = _config.RecordMouseMove;
                _recMinPxNumeric.Value = Math.Max(3, Math.Min(500, _config.RecordMoveMinPixels));
                _recMinPxNumeric.Enabled = _config.RecordMouseMove;
                _keepDelayCheck.Checked = _config.RecordKeepRealDelays;

                _holdMsNumeric.Value = Math.Max(5, Math.Min(10000, _config.DefaultHoldMs));
                _delayMsNumeric.Value = Math.Max(1, Math.Min(3600000, _config.DefaultStepDelayMs));

                _enableTimerCheck.Checked = _config.EnableStopTimer;
                _timerMinutesNumeric.Value = (decimal)Math.Max(0.5, Math.Min(1440.0, _config.StopTimerMinutes));
                _timerMinutesNumeric.Enabled = _config.EnableStopTimer;
                _sleepOnEndCheck.Enabled = _config.EnableStopTimer;
                _sleepOnEndCheck.Checked = _config.EnableStopTimer && _config.SleepOnTimerEnd;

                RefreshProfileDropdown();
                UpdateHotkeyLabelsOnButtons();
                _keyboard.SetSelectedKeys(new ushort[] { 0x33 });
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
                _loopIntervalNumeric.Value = Math.Max(5, Math.Min(86400000, _activeProfile.LoopIntervalMs));
                UpdateLoopIntervalHint();
                _jitterNumeric.Value = Math.Max(0, Math.Min(60000, _activeProfile.LoopJitterMs));
                _repeatCountNumeric.Value = Math.Max(0, Math.Min(10000000, _activeProfile.RepeatCount));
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
            _recorder.Dispose();
            _hotkeys.Dispose();
            _uiTimer.Stop();
            _pickTimer.Stop();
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
                        if (!_recorder.IsRecording) TogglePlayback();
                    }
                    else if (action == HotkeyAction.StopRun)
                    {
                        if (_recorder.IsRecording) ToggleRecording();
                        else StopPlayback(true);
                    }
                    else if (action == HotkeyAction.ToggleRecord)
                    {
                        if (!_player.IsRunning) ToggleRecording();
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
                if (_profileCombo.Items.Count > 0) _profileCombo.SelectedIndex = activeIdx;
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

        // ==================== Keyboard & Mouse Action Builders ====================

        private void UpdateSelectedKeysPreview()
        {
            var keys = _keyboard.GetSelectedKeys();
            _selectedKeysLabel.Text = "已选：" + KeyCatalog.FormatChord(keys);
        }

        private void SyncMouseBuilderMode()
        {
            int idx = _mousePosModeCombo.SelectedIndex;
            bool needCoords = idx == 1 || idx == 2;
            _mouseXNumeric.Enabled = needCoords && !_player.IsRunning;
            _mouseYNumeric.Enabled = needCoords && !_player.IsRunning;
            _mouseMoveDurNumeric.Enabled = needCoords && !_player.IsRunning;
            _mouseXLabel.Text = idx == 2 ? "ΔX:" : "X:";
            _mouseYLabel.Text = idx == 2 ? "ΔY:" : "Y:";
        }

        private string GetSelectedMouseButton()
        {
            int idx = _mouseBtnCombo.SelectedIndex;
            if (idx == 1) return MouseButtonKind.Right;
            if (idx == 2) return MouseButtonKind.Middle;
            if (idx == 3) return MouseButtonKind.X1;
            if (idx == 4) return MouseButtonKind.X2;
            return MouseButtonKind.Left;
        }

        private string GetSelectedMouseMoveMode()
        {
            if (_mousePosModeCombo.SelectedIndex == 1) return MouseMoveMode.Absolute;
            if (_mousePosModeCombo.SelectedIndex == 2) return MouseMoveMode.Relative;
            return MouseMoveMode.Current;
        }

        private void StartCoordinatePick()
        {
            if (_player.IsRunning) return;
            _pickCountdown = 3;
            _pickPosBtn.Enabled = false;
            _pickPosBtn.Text = "3秒...";
            _pickTimer.Start();
        }

        private void OnPickCoordinateTick()
        {
            _pickCountdown--;
            if (_pickCountdown > 0)
            {
                _pickPosBtn.Text = _pickCountdown + "秒...";
                return;
            }

            _pickTimer.Stop();
            Point p = Cursor.Position;
            _mousePosModeCombo.SelectedIndex = 1; // Switch to Absolute fixed coordinates
            _mouseXNumeric.Value = Math.Max(-20000, Math.Min(20000, p.X));
            _mouseYNumeric.Value = Math.Max(-20000, Math.Min(20000, p.Y));
            _pickPosBtn.Enabled = true;
            _pickPosBtn.Text = "◎ 拾取";
        }

        private void AddMouseClickFromBuilder()
        {
            if (_player.IsRunning) return;
            string btn = GetSelectedMouseButton();
            bool dbl = _mouseClickTypeCombo.SelectedIndex == 1;
            string mode = GetSelectedMouseMoveMode();
            int x = (int)_mouseXNumeric.Value;
            int y = (int)_mouseYNumeric.Value;
            int moveDur = (int)_mouseMoveDurNumeric.Value;
            int hold = Math.Max(5, Math.Min(2000, (int)_holdMsNumeric.Value));

            InsertOrAppendStep(MacroStep.CreateMouseClick(btn, hold, dbl, mode, x, y, moveDur, string.Empty));
        }

        private void AddMouseMoveFromBuilder()
        {
            if (_player.IsRunning) return;
            string mode = GetSelectedMouseMoveMode();
            if (mode == MouseMoveMode.Current)
            {
                _mousePosModeCombo.SelectedIndex = 2; // Switch to Relative distance mode
                mode = MouseMoveMode.Relative;
                if (_mouseXNumeric.Value == 0 && _mouseYNumeric.Value == 0)
                {
                    MessageBox.Show("已切换为「相对移动」模式，请填写 ΔX / ΔY 移动像素距离（或切到「固定坐标」拾取坐标）后再点添加。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
            }
            int x = (int)_mouseXNumeric.Value;
            int y = (int)_mouseYNumeric.Value;
            int dur = (int)_mouseMoveDurNumeric.Value;
            InsertOrAppendStep(MacroStep.CreateMouseMove(mode, x, y, dur, string.Empty));
        }

        private void AddMouseStateFromBuilder(bool isDown)
        {
            if (_player.IsRunning) return;
            string btn = GetSelectedMouseButton();
            string mode = GetSelectedMouseMoveMode();
            InsertOrAppendStep(MacroStep.CreateMouseState(isDown, btn, mode, (int)_mouseXNumeric.Value, (int)_mouseYNumeric.Value, string.Empty));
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
            else step = MacroStep.CreateKeyPress(keys, Math.Max(10, (int)_holdMsNumeric.Value), string.Empty);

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
            step.Kind = MacroStepKind.KeyPress;
            step.Keys = keys;
            step.HoldMs = Math.Max(10, (int)_holdMsNumeric.Value);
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
                if (!step.IsMouseStep() && step.Kind != MacroStepKind.Delay && step.Keys != null && step.Keys.Count > 0)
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
                    else if (s.IsMouseStep())
                    {
                        item.ForeColor = Color.FromArgb(79, 70, 229);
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

        private void UpdateLoopIntervalHint()
        {
            if (_activeProfile == null) return;
            int ms = _activeProfile.LoopIntervalMs;
            if (ms < 1000)
            {
                _loopIntervalHintLabel.Text = string.Format("= {0:0.#} 次/秒", 1000.0 / Math.Max(1, ms));
            }
            else
            {
                _loopIntervalHintLabel.Text = string.Format("= {0:0.##} 秒", ms / 1000.0);
            }
        }

        private void HighlightExecutingStep(int stepIdx)
        {
            for (int i = 0; i < _stepList.Items.Count; i++)
            {
                _stepList.Items[i].BackColor = (i == stepIdx) ? Color.FromArgb(219, 234, 254) : Color.White;
            }
        }

        // ==================== Unified Keyboard + Mouse Recording ====================

        private void OnRecordOptionChanged()
        {
            if (_suppressEvents) return;
            _config.RecordKeyboard = _recKeyboardCheck.Checked;
            _config.RecordMouseClicks = _recMouseClickCheck.Checked;
            _config.RecordMouseMove = _recMouseMoveCheck.Checked;
            _config.RecordMouseMoveMode = _recMoveModeCombo.SelectedIndex == 1 ? MouseMoveMode.Absolute : MouseMoveMode.Relative;
            _config.RecordMoveMinPixels = (int)_recMinPxNumeric.Value;
            _config.RecordKeepRealDelays = _keepDelayCheck.Checked;

            _recMoveModeCombo.Enabled = _config.RecordMouseMove && !_recorder.IsRecording;
            _recMinPxNumeric.Enabled = _config.RecordMouseMove && !_recorder.IsRecording;
            SaveConfigSilently();
        }

        private void ToggleRecording()
        {
            if (_player.IsRunning) return;

            if (!_recorder.IsRecording)
            {
                if (!_recKeyboardCheck.Checked && !_recMouseClickCheck.Checked && !_recMouseMoveCheck.Checked)
                {
                    MessageBox.Show("请至少勾选「录制键盘」「录制鼠标点击」或「录制鼠标移动」中的一项。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                var opt = new RecordOptions
                {
                    RecordKeyboard = _recKeyboardCheck.Checked,
                    RecordMouseClicks = _recMouseClickCheck.Checked,
                    RecordMouseMove = _recMouseMoveCheck.Checked,
                    MouseMoveMode = _recMoveModeCombo.SelectedIndex == 1 ? MouseMoveMode.Absolute : MouseMoveMode.Relative,
                    MinMovePixels = (int)_recMinPxNumeric.Value,
                    KeepRealDelays = _keepDelayCheck.Checked,
                    DefaultDelayMs = (int)_delayMsNumeric.Value,
                    DefaultHoldMs = (int)_holdMsNumeric.Value
                };

                _recorder.SetIgnoredHotkeys(_config.ToggleHotkey, _config.StopHotkey, _config.RecordHotkey);
                if (!_recorder.Start(opt))
                {
                    MessageBox.Show("无法启动录制钩子，请确认程序以管理员权限运行。", "录制失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                SetEditingEnabled(false);
                _recordBtn.Enabled = true;
                _recordBtn.BackColor = Color.FromArgb(185, 28, 28);
                _recordStatusLabel.Text = "录制中... 按 " + _config.RecordHotkey.ToDisplayString() + " 结束（自动忽略本窗口点击）";
                _recordStatusLabel.ForeColor = Color.FromArgb(220, 38, 38);
                UpdateHotkeyLabelsOnButtons();
            }
            else
            {
                var recorded = _recorder.Stop();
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
                    _recordStatusLabel.Text = "录制完成：写入 " + recorded.Count + " 个步骤";
                    _recordStatusLabel.ForeColor = Color.FromArgb(22, 163, 74);
                }
                else
                {
                    _recordStatusLabel.Text = "录制结束（未捕获到有效动作）";
                    _recordStatusLabel.ForeColor = Color.FromArgb(100, 116, 139);
                }
            }
        }

        // ==================== Playback & Power ====================

        private void OnProfileSettingsChanged()
        {
            if (_suppressEvents || _activeProfile == null) return;
            _activeProfile.LoopIntervalMs = (int)_loopIntervalNumeric.Value;
            UpdateLoopIntervalHint();
            _activeProfile.LoopJitterMs = (int)_jitterNumeric.Value;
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
            if (_activeProfile == null || _activeProfile.Steps == null || _activeProfile.Steps.Count == 0)
            {
                MessageBox.Show("当前流程没有任何步骤，请先通过虚拟键盘/鼠标区添加或录制动作。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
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
            Point pt = Cursor.Position;
            _liveCursorLabel.Text = string.Format("实时光标：({0}, {1})", pt.X, pt.Y);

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
            _mouseBtnCombo.Enabled = enabled;
            _mouseClickTypeCombo.Enabled = enabled;
            _mousePosModeCombo.Enabled = enabled;
            SyncMouseBuilderMode();
            _pickPosBtn.Enabled = enabled;

            _recKeyboardCheck.Enabled = enabled;
            _recMouseClickCheck.Enabled = enabled;
            _recMouseMoveCheck.Enabled = enabled;
            _recMoveModeCombo.Enabled = enabled && _recMouseMoveCheck.Checked;
            _recMinPxNumeric.Enabled = enabled && _recMouseMoveCheck.Checked;
            _keepDelayCheck.Enabled = enabled;
            _appendRecordCheck.Enabled = enabled;
            _recordBtn.Enabled = enabled || _recorder.IsRecording;

            _loopIntervalNumeric.Enabled = enabled;
            _jitterNumeric.Enabled = enabled;
            _repeatCountNumeric.Enabled = enabled;
            _inputModeCombo.Enabled = enabled;
            _runImmediateCheck.Enabled = enabled;
            _enableTimerCheck.Enabled = enabled;
            _timerMinutesNumeric.Enabled = enabled && _enableTimerCheck.Checked;
            _sleepOnEndCheck.Enabled = enabled && _enableTimerCheck.Checked;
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
            }
        }

        // ==================== UI Helpers ====================

        private static Button MakeSmallBtn(string text, int x, int y, int width)
        {
            var btn = new Button
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(width, 25),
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

                if (form.ShowDialog() == DialogResult.OK) return tb.Text.Trim();
                return null;
            }
        }

        private static string SanitizeFileName(string name)
        {
            char[] invalid = Path.GetInvalidFileNameChars();
            string s = name;
            for (int i = 0; i < invalid.Length; i++) s = s.Replace(invalid[i], '_');
            return string.IsNullOrEmpty(s) ? "profile" : s;
        }
    }
}
