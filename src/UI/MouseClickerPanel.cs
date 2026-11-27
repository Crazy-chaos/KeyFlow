using System;
using System.Drawing;
using System.Windows.Forms;
using KeyFlow.Core;
using KeyFlow.Models;

namespace KeyFlow.UI
{
    public sealed class MouseClickerPanel : UserControl
    {
        private readonly MouseClickerConfig _config;
        private readonly MouseClickerEngine _engine = new MouseClickerEngine();
        private readonly System.Windows.Forms.Timer _uiTimer;
        private readonly System.Windows.Forms.Timer _pickTimer;
        private int _pickCountdown;
        private bool _suppressEvents;
        private string _toggleKeyLabel = "F8";
        private string _stopKeyLabel = "F9";

        private ComboBox _buttonCombo;
        private RadioButton _singleRadio;
        private RadioButton _doubleRadio;
        private NumericUpDown _intervalNumeric;
        private Label _cpsLabel;
        private NumericUpDown _holdNumeric;
        private NumericUpDown _jitterNumeric;

        private RadioButton _followCursorRadio;
        private RadioButton _fixedPosRadio;
        private NumericUpDown _fixedXNumeric;
        private NumericUpDown _fixedYNumeric;
        private Button _pickPosBtn;
        private Label _liveCursorLabel;

        private NumericUpDown _maxClicksNumeric;
        private CheckBox _enableTimerCheck;
        private NumericUpDown _timerMinutesNumeric;
        private CheckBox _sleepOnEndCheck;

        private Button _startPauseBtn;
        private Button _stopBtn;
        private Label _statusLabel;
        private Label _clickCountBigLabel;
        private Label _summaryLabel;
        private Label _stopTimerLabel;

        public event Action ConfigChanged;

        public bool IsRunning
        {
            get { return _engine.IsRunning; }
        }

        public MouseClickerPanel(MouseClickerConfig config)
        {
            _config = config ?? new MouseClickerConfig();
            BackColor = Color.FromArgb(248, 250, 252);
            Font = new Font("Microsoft YaHei UI", 9.0f);

            BuildUI();
            WireEvents();
            BindConfigToUI();

            _uiTimer = new System.Windows.Forms.Timer { Interval = 100 };
            _uiTimer.Tick += delegate { RefreshLiveUI(); };
            _uiTimer.Start();

            _pickTimer = new System.Windows.Forms.Timer { Interval = 1000 };
            _pickTimer.Tick += delegate { OnPickTick(); };
        }

        public void UpdateHotkeyLabels(string toggleLabel, string stopLabel)
        {
            _toggleKeyLabel = toggleLabel;
            _stopKeyLabel = stopLabel;
            RefreshActionButtonText();
        }

        public void ToggleStartPause()
        {
            if (_engine.IsRunning)
            {
                Stop(false);
            }
            else
            {
                Start();
            }
        }

        public void Start()
        {
            if (_engine.IsRunning) return;
            try
            {
                _engine.Start(_config);
                SetControlsEnabled(false);
                _startPauseBtn.BackColor = Color.FromArgb(220, 38, 38);
                _statusLabel.Text = "状态：连点运行中...";
                _statusLabel.ForeColor = Color.FromArgb(22, 163, 74);
                RefreshActionButtonText();
            }
            catch (Exception ex)
            {
                MessageBox.Show("启动连点器失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        public void Stop(bool resetCount)
        {
            _engine.Stop(resetCount);
            if (resetCount)
            {
                _clickCountBigLabel.Text = "0";
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _engine.Stop(false);
                _uiTimer.Stop();
                _uiTimer.Dispose();
                _pickTimer.Stop();
                _pickTimer.Dispose();
            }
            base.Dispose(disposing);
        }

        private void BuildUI()
        {
            // ========== Left Column: Click settings & position ==========
            var leftGroup = new GroupBox
            {
                Text = "鼠标连点参数与位置设置",
                Location = new Point(10, 8),
                Size = new Size(536, 636),
                BackColor = Color.White
            };

            int y = 28;
            leftGroup.Controls.Add(new Label { Text = "触发按键：", Location = new Point(18, y + 3), AutoSize = true });
            _buttonCombo = new ComboBox
            {
                Location = new Point(116, y),
                Width = 210,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            _buttonCombo.Items.Add("鼠标左键 (Left)");
            _buttonCombo.Items.Add("鼠标右键 (Right)");
            _buttonCombo.Items.Add("鼠标中键 (Middle)");
            _buttonCombo.Items.Add("鼠标侧键1 - 后退 (X1)");
            _buttonCombo.Items.Add("鼠标侧键2 - 前进 (X2)");
            _buttonCombo.SelectedIndexChanged += delegate { SyncConfigFromUI(); };
            leftGroup.Controls.Add(_buttonCombo);

            y += 42;
            leftGroup.Controls.Add(new Label { Text = "点击方式：", Location = new Point(18, y + 2), AutoSize = true });
            _singleRadio = new RadioButton { Text = "单击", Location = new Point(116, y), AutoSize = true, Checked = true };
            _doubleRadio = new RadioButton { Text = "双击", Location = new Point(200, y), AutoSize = true };
            _singleRadio.CheckedChanged += delegate { SyncConfigFromUI(); };
            leftGroup.Controls.Add(_singleRadio);
            leftGroup.Controls.Add(_doubleRadio);

            y += 42;
            leftGroup.Controls.Add(new Label { Text = "点击间隔 (ms)：", Location = new Point(18, y + 3), AutoSize = true });
            _intervalNumeric = new NumericUpDown
            {
                Location = new Point(116, y),
                Width = 120,
                Minimum = 5,
                Maximum = 3600000,
                Increment = 10,
                Value = 100
            };
            _intervalNumeric.ValueChanged += delegate { SyncConfigFromUI(); };
            leftGroup.Controls.Add(_intervalNumeric);

            _cpsLabel = new Label
            {
                Text = "= 10.0 次/秒",
                Location = new Point(248, y + 3),
                AutoSize = true,
                Font = new Font("Microsoft YaHei UI", 9.0f, FontStyle.Bold),
                ForeColor = Color.FromArgb(37, 99, 235)
            };
            leftGroup.Controls.Add(_cpsLabel);

            y += 36;
            leftGroup.Controls.Add(new Label { Text = "快捷预设：", Location = new Point(18, y + 4), AutoSize = true, ForeColor = Color.FromArgb(100, 116, 139) });
            int[] presets = new int[] { 10, 25, 50, 100, 500, 1000 };
            int px = 116;
            for (int i = 0; i < presets.Length; i++)
            {
                int val = presets[i];
                var btn = MakeSmallBtn(val + "ms", px, y, 64);
                btn.Click += delegate
                {
                    if (_engine.IsRunning) return;
                    _intervalNumeric.Value = val;
                    if (_holdNumeric.Value >= val)
                    {
                        _holdNumeric.Value = Math.Max(5, val / 2);
                    }
                };
                leftGroup.Controls.Add(btn);
                px += 68;
            }

            y += 44;
            leftGroup.Controls.Add(new Label { Text = "按下时长 (ms)：", Location = new Point(18, y + 3), AutoSize = true });
            _holdNumeric = new NumericUpDown
            {
                Location = new Point(116, y),
                Width = 120,
                Minimum = 5,
                Maximum = 2000,
                Increment = 5,
                Value = 25
            };
            _holdNumeric.ValueChanged += delegate { SyncConfigFromUI(); };
            leftGroup.Controls.Add(_holdNumeric);
            leftGroup.Controls.Add(new Label { Text = "(3D 游戏建议 20~50 ms，避免吞点击)", Location = new Point(246, y + 3), AutoSize = true, ForeColor = Color.FromArgb(100, 116, 139) });

            y += 42;
            leftGroup.Controls.Add(new Label { Text = "随机抖动 (±ms)：", Location = new Point(18, y + 3), AutoSize = true });
            _jitterNumeric = new NumericUpDown
            {
                Location = new Point(116, y),
                Width = 120,
                Minimum = 0,
                Maximum = 5000,
                Increment = 5,
                Value = 0
            };
            _jitterNumeric.ValueChanged += delegate { SyncConfigFromUI(); };
            leftGroup.Controls.Add(_jitterNumeric);
            leftGroup.Controls.Add(new Label { Text = "(0 = 固定间隔；>0 为随机微调)", Location = new Point(246, y + 3), AutoSize = true, ForeColor = Color.FromArgb(100, 116, 139) });

            // Click position sub-box
            y += 48;
            var posGroup = new GroupBox
            {
                Text = "点击位置模式",
                Location = new Point(16, y),
                Size = new Size(504, 188),
                BackColor = Color.FromArgb(248, 250, 252)
            };

            _followCursorRadio = new RadioButton
            {
                Text = "跟随当前鼠标位置（推荐，鼠标移到哪就点哪）",
                Location = new Point(16, 28),
                AutoSize = true,
                Checked = true
            };
            _fixedPosRadio = new RadioButton
            {
                Text = "锁定固定屏幕坐标",
                Location = new Point(16, 62),
                AutoSize = true
            };
            _followCursorRadio.CheckedChanged += delegate { SyncConfigFromUI(); };

            posGroup.Controls.Add(_followCursorRadio);
            posGroup.Controls.Add(_fixedPosRadio);

            posGroup.Controls.Add(new Label { Text = "X 坐标：", Location = new Point(36, 98), AutoSize = true });
            _fixedXNumeric = new NumericUpDown { Location = new Point(92, 95), Width = 92, Minimum = -10000, Maximum = 10000, Enabled = false };
            _fixedXNumeric.ValueChanged += delegate { SyncConfigFromUI(); };
            posGroup.Controls.Add(_fixedXNumeric);

            posGroup.Controls.Add(new Label { Text = "Y 坐标：", Location = new Point(198, 98), AutoSize = true });
            _fixedYNumeric = new NumericUpDown { Location = new Point(254, 95), Width = 92, Minimum = -10000, Maximum = 10000, Enabled = false };
            _fixedYNumeric.ValueChanged += delegate { SyncConfigFromUI(); };
            posGroup.Controls.Add(_fixedYNumeric);

            _pickPosBtn = MakeAccentBtn("◎ 3秒后拾取鼠标坐标", 36, 132, 188, 32, Color.FromArgb(14, 116, 144));
            _pickPosBtn.Click += delegate { StartCoordinatePick(); };
            posGroup.Controls.Add(_pickPosBtn);

            _liveCursorLabel = new Label
            {
                Text = "当前光标：(0, 0)",
                Location = new Point(238, 139),
                Size = new Size(250, 20),
                ForeColor = Color.FromArgb(71, 85, 105)
            };
            posGroup.Controls.Add(_liveCursorLabel);

            leftGroup.Controls.Add(posGroup);

            var tipsLabel = new Label
            {
                Text = "提示：使用标准 Windows SendInput 鼠标接口，内置防卡键保护，停止时自动释放鼠标按键。\n在「鼠标连点器」页签下，直接按顶部设置的全局热键即可在游戏内随时开关连点。",
                Location = new Point(18, 578),
                Size = new Size(502, 42),
                Font = new Font("Microsoft YaHei UI", 8.5f),
                ForeColor = Color.FromArgb(100, 116, 139)
            };
            leftGroup.Controls.Add(tipsLabel);

            Controls.Add(leftGroup);

            // ========== Right Column: Limits, Timer/Sleep, Controls & Live Stats ==========
            var rightGroup = new GroupBox
            {
                Text = "运行控制、定时停止与实时统计",
                Location = new Point(558, 8),
                Size = new Size(458, 636),
                BackColor = Color.White
            };

            int ry = 28;
            rightGroup.Controls.Add(new Label { Text = "点击次数上限：", Location = new Point(18, ry + 3), AutoSize = true });
            _maxClicksNumeric = new NumericUpDown
            {
                Location = new Point(120, ry),
                Width = 120,
                Minimum = 0,
                Maximum = 10000000,
                Increment = 100,
                Value = 0
            };
            _maxClicksNumeric.ValueChanged += delegate { SyncConfigFromUI(); };
            rightGroup.Controls.Add(_maxClicksNumeric);
            rightGroup.Controls.Add(new Label { Text = "(0 = 无限连点)", Location = new Point(250, ry + 3), AutoSize = true, ForeColor = Color.FromArgb(100, 116, 139) });

            ry += 44;
            var timerGroup = new GroupBox
            {
                Text = "定时结束与睡眠模式",
                Location = new Point(16, ry),
                Size = new Size(424, 104),
                BackColor = Color.FromArgb(248, 250, 252)
            };

            _enableTimerCheck = new CheckBox { Text = "开启定时停止，运行", Location = new Point(14, 28), AutoSize = true };
            _timerMinutesNumeric = new NumericUpDown
            {
                Location = new Point(156, 25),
                Width = 76,
                DecimalPlaces = 1,
                Increment = 10m,
                Minimum = 0.5m,
                Maximum = 1440m,
                Value = 30.0m,
                Enabled = false
            };
            var minLbl = new Label { Text = "分钟后停止", Location = new Point(240, 29), AutoSize = true };
            _sleepOnEndCheck = new CheckBox
            {
                Text = "倒计时结束后电脑进入睡眠模式（10秒缓冲可取消）",
                Location = new Point(14, 64),
                AutoSize = true,
                Enabled = false
            };

            _enableTimerCheck.CheckedChanged += delegate
            {
                bool on = _enableTimerCheck.Checked;
                _timerMinutesNumeric.Enabled = on && !_engine.IsRunning;
                _sleepOnEndCheck.Enabled = on && !_engine.IsRunning;
                if (!on) _sleepOnEndCheck.Checked = false;
                SyncConfigFromUI();
            };
            _timerMinutesNumeric.ValueChanged += delegate { SyncConfigFromUI(); };
            _sleepOnEndCheck.CheckedChanged += delegate { SyncConfigFromUI(); };

            timerGroup.Controls.Add(_enableTimerCheck);
            timerGroup.Controls.Add(_timerMinutesNumeric);
            timerGroup.Controls.Add(minLbl);
            timerGroup.Controls.Add(_sleepOnEndCheck);
            rightGroup.Controls.Add(timerGroup);

            ry += 120;
            _startPauseBtn = MakeAccentBtn("▶ 开始连点 (F8)", 16, ry, 276, 44, Color.FromArgb(37, 99, 235));
            _startPauseBtn.Font = new Font("Microsoft YaHei UI", 10.5f, FontStyle.Bold);
            _startPauseBtn.Click += delegate { ToggleStartPause(); };
            rightGroup.Controls.Add(_startPauseBtn);

            _stopBtn = MakeSmallBtn("■ 停止 (F9)", 302, ry, 138);
            _stopBtn.Height = 44;
            _stopBtn.Font = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Bold);
            _stopBtn.Click += delegate { Stop(true); };
            rightGroup.Controls.Add(_stopBtn);

            // Live stats card
            ry += 62;
            var statsPanel = new Panel
            {
                Location = new Point(16, ry),
                Size = new Size(424, 210),
                BackColor = Color.FromArgb(248, 250, 252),
                BorderStyle = BorderStyle.FixedSingle
            };

            _statusLabel = new Label
            {
                Text = "状态：已停止（切回目标窗口按 F8 开始）",
                Location = new Point(16, 16),
                Size = new Size(392, 24),
                Font = new Font("Microsoft YaHei UI", 10.0f, FontStyle.Bold),
                ForeColor = Color.FromArgb(71, 85, 105)
            };
            statsPanel.Controls.Add(_statusLabel);

            statsPanel.Controls.Add(new Label
            {
                Text = "累计点击次数",
                Location = new Point(16, 52),
                AutoSize = true,
                ForeColor = Color.FromArgb(100, 116, 139)
            });

            _clickCountBigLabel = new Label
            {
                Text = "0",
                Location = new Point(16, 74),
                Size = new Size(392, 50),
                Font = new Font("Microsoft YaHei UI", 26.0f, FontStyle.Bold),
                ForeColor = Color.FromArgb(37, 99, 235)
            };
            statsPanel.Controls.Add(_clickCountBigLabel);

            _summaryLabel = new Label
            {
                Text = "当前配置：鼠标左键 · 单击 · 100 ms",
                Location = new Point(16, 136),
                Size = new Size(392, 22),
                ForeColor = Color.FromArgb(51, 65, 85),
                AutoEllipsis = true
            };
            statsPanel.Controls.Add(_summaryLabel);

            _stopTimerLabel = new Label
            {
                Text = "定时停止：未开启",
                Location = new Point(16, 166),
                Size = new Size(392, 22),
                ForeColor = Color.FromArgb(51, 65, 85)
            };
            statsPanel.Controls.Add(_stopTimerLabel);

            rightGroup.Controls.Add(statsPanel);
            Controls.Add(rightGroup);
        }

        private void WireEvents()
        {
            _engine.ClickCountChanged += delegate(long count)
            {
                if (IsDisposed || !IsHandleCreated) return;
                BeginInvoke(new Action(delegate
                {
                    _clickCountBigLabel.Text = count.ToString("N0");
                }));
            };

            _engine.ClickerStopped += delegate(PlayerStopReason reason, string err)
            {
                if (IsDisposed || !IsHandleCreated) return;
                BeginInvoke(new Action(delegate
                {
                    OnEngineStopped(reason, err);
                }));
            };
        }

        private void BindConfigToUI()
        {
            _suppressEvents = true;
            try
            {
                if (_config.Button == MouseButtonKind.Right) _buttonCombo.SelectedIndex = 1;
                else if (_config.Button == MouseButtonKind.Middle) _buttonCombo.SelectedIndex = 2;
                else if (_config.Button == MouseButtonKind.X1) _buttonCombo.SelectedIndex = 3;
                else if (_config.Button == MouseButtonKind.X2) _buttonCombo.SelectedIndex = 4;
                else _buttonCombo.SelectedIndex = 0;

                _doubleRadio.Checked = _config.DoubleClick;
                _singleRadio.Checked = !_config.DoubleClick;
                _intervalNumeric.Value = Math.Max(5, Math.Min(3600000, _config.IntervalMs));
                _holdNumeric.Value = Math.Max(5, Math.Min(2000, _config.HoldMs));
                _jitterNumeric.Value = Math.Max(0, Math.Min(5000, _config.JitterMs));
                _maxClicksNumeric.Value = Math.Max(0, Math.Min(10000000, _config.MaxClicks));

                _fixedPosRadio.Checked = _config.UseFixedPosition;
                _followCursorRadio.Checked = !_config.UseFixedPosition;
                _fixedXNumeric.Value = Math.Max(-10000, Math.Min(10000, _config.FixedX));
                _fixedYNumeric.Value = Math.Max(-10000, Math.Min(10000, _config.FixedY));
                _fixedXNumeric.Enabled = _config.UseFixedPosition;
                _fixedYNumeric.Enabled = _config.UseFixedPosition;

                _enableTimerCheck.Checked = _config.EnableStopTimer;
                _timerMinutesNumeric.Value = (decimal)Math.Max(0.5, Math.Min(1440.0, _config.StopTimerMinutes));
                _timerMinutesNumeric.Enabled = _config.EnableStopTimer;
                _sleepOnEndCheck.Enabled = _config.EnableStopTimer;
                _sleepOnEndCheck.Checked = _config.EnableStopTimer && _config.SleepOnTimerEnd;

                UpdateSummaryText();
            }
            finally
            {
                _suppressEvents = false;
            }
        }

        private void SyncConfigFromUI()
        {
            if (_suppressEvents) return;

            int idx = _buttonCombo.SelectedIndex;
            if (idx == 1) _config.Button = MouseButtonKind.Right;
            else if (idx == 2) _config.Button = MouseButtonKind.Middle;
            else if (idx == 3) _config.Button = MouseButtonKind.X1;
            else if (idx == 4) _config.Button = MouseButtonKind.X2;
            else _config.Button = MouseButtonKind.Left;

            _config.DoubleClick = _doubleRadio.Checked;
            _config.IntervalMs = (int)_intervalNumeric.Value;
            _config.HoldMs = (int)_holdNumeric.Value;
            _config.JitterMs = (int)_jitterNumeric.Value;
            _config.MaxClicks = (int)_maxClicksNumeric.Value;
            _config.UseFixedPosition = _fixedPosRadio.Checked;
            _config.FixedX = (int)_fixedXNumeric.Value;
            _config.FixedY = (int)_fixedYNumeric.Value;
            _config.EnableStopTimer = _enableTimerCheck.Checked;
            _config.StopTimerMinutes = (double)_timerMinutesNumeric.Value;
            _config.SleepOnTimerEnd = _enableTimerCheck.Checked && _sleepOnEndCheck.Checked;

            _fixedXNumeric.Enabled = _config.UseFixedPosition && !_engine.IsRunning;
            _fixedYNumeric.Enabled = _config.UseFixedPosition && !_engine.IsRunning;

            UpdateSummaryText();

            var h = ConfigChanged;
            if (h != null) h();
        }

        private void UpdateSummaryText()
        {
            double cps = 1000.0 / Math.Max(1, _config.IntervalMs);
            _cpsLabel.Text = string.Format("= {0:0.#} 次/秒", cps);

            string posText = _config.UseFixedPosition
                ? string.Format("固定 ({0}, {1})", _config.FixedX, _config.FixedY)
                : "跟随光标";
            string jitterText = _config.JitterMs > 0 ? (" ±" + _config.JitterMs + "ms") : "";
            _summaryLabel.Text = string.Format("当前配置：{0} · {1} · {2}ms{3} · {4}",
                MouseButtonKind.GetDisplayName(_config.Button),
                _config.DoubleClick ? "双击" : "单击",
                _config.IntervalMs,
                jitterText,
                posText);
        }

        private void StartCoordinatePick()
        {
            if (_engine.IsRunning) return;
            _pickCountdown = 3;
            _pickPosBtn.Enabled = false;
            _pickPosBtn.Text = "请移动鼠标... (3)";
            _pickTimer.Start();
        }

        private void OnPickTick()
        {
            _pickCountdown--;
            if (_pickCountdown > 0)
            {
                _pickPosBtn.Text = "请移动鼠标... (" + _pickCountdown + ")";
                return;
            }

            _pickTimer.Stop();
            Point p = Cursor.Position;
            _fixedPosRadio.Checked = true;
            _fixedXNumeric.Value = Math.Max(-10000, Math.Min(10000, p.X));
            _fixedYNumeric.Value = Math.Max(-10000, Math.Min(10000, p.Y));
            _pickPosBtn.Enabled = true;
            _pickPosBtn.Text = "◎ 3秒后拾取鼠标坐标";
            SyncConfigFromUI();
        }

        private void OnEngineStopped(PlayerStopReason reason, string err)
        {
            SetControlsEnabled(true);
            _startPauseBtn.BackColor = Color.FromArgb(37, 99, 235);
            RefreshActionButtonText();

            if (reason == PlayerStopReason.Error)
            {
                _statusLabel.Text = "状态：运行出错 — " + err;
                _statusLabel.ForeColor = Color.FromArgb(220, 38, 38);
            }
            else if (reason == PlayerStopReason.RepeatCompleted)
            {
                _statusLabel.Text = "状态：已达到设定点击次数，自动停止";
                _statusLabel.ForeColor = Color.FromArgb(37, 99, 235);
            }
            else if (reason == PlayerStopReason.TimerExpired)
            {
                _statusLabel.Text = "状态：倒计时已结束，已自动停止";
                _statusLabel.ForeColor = Color.FromArgb(37, 99, 235);

                if (_enableTimerCheck.Checked && _sleepOnEndCheck.Checked)
                {
                    using (var dlg = new SleepConfirmForm())
                    {
                        dlg.ShowDialog(FindForm());
                        if (dlg.ShouldSleep)
                        {
                            PowerManager.EnterSleepMode();
                        }
                    }
                }
            }
            else
            {
                _statusLabel.Text = "状态：已停止";
                _statusLabel.ForeColor = Color.FromArgb(71, 85, 105);
            }
        }

        private void RefreshLiveUI()
        {
            Point p = Cursor.Position;
            _liveCursorLabel.Text = string.Format("当前光标：({0}, {1})", p.X, p.Y);

            if (!_engine.IsRunning)
            {
                _stopTimerLabel.Text = _enableTimerCheck.Checked
                    ? string.Format("定时停止：待开始（{0:0.0} 分钟{1}）", _timerMinutesNumeric.Value, _sleepOnEndCheck.Checked ? "，结束后睡眠" : "")
                    : "定时停止：未开启";
                return;
            }

            if (_engine.HasStopTimer)
            {
                TimeSpan rem = _engine.StopAtUtc - DateTime.UtcNow;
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

        private void SetControlsEnabled(bool enabled)
        {
            _buttonCombo.Enabled = enabled;
            _singleRadio.Enabled = enabled;
            _doubleRadio.Enabled = enabled;
            _intervalNumeric.Enabled = enabled;
            _holdNumeric.Enabled = enabled;
            _jitterNumeric.Enabled = enabled;
            _followCursorRadio.Enabled = enabled;
            _fixedPosRadio.Enabled = enabled;
            _fixedXNumeric.Enabled = enabled && _fixedPosRadio.Checked;
            _fixedYNumeric.Enabled = enabled && _fixedPosRadio.Checked;
            _pickPosBtn.Enabled = enabled;
            _maxClicksNumeric.Enabled = enabled;
            _enableTimerCheck.Enabled = enabled;
            _timerMinutesNumeric.Enabled = enabled && _enableTimerCheck.Checked;
            _sleepOnEndCheck.Enabled = enabled && _enableTimerCheck.Checked;
        }

        private void RefreshActionButtonText()
        {
            _startPauseBtn.Text = _engine.IsRunning
                ? ("⏸ 暂停连点 (" + _toggleKeyLabel + ")")
                : ("▶ 开始连点 (" + _toggleKeyLabel + ")");
            _stopBtn.Text = "■ 停止 (" + _stopKeyLabel + ")";
        }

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
    }
}
