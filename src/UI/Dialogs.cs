using System;
using System.Drawing;
using System.Windows.Forms;
using KeyFlow.Models;

namespace KeyFlow.UI
{
    public sealed class SleepConfirmForm : Form
    {
        private int _secondsLeft = 10;
        private readonly Label _msgLabel;
        private readonly System.Windows.Forms.Timer _timer;

        public bool ShouldSleep { get; private set; }

        public SleepConfirmForm()
        {
            Text = "即将进入睡眠模式";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            TopMost = true;
            Font = new Font("Microsoft YaHei UI", 9.5f);
            ClientSize = new Size(350, 134);
            BackColor = Color.White;

            _msgLabel = new Label
            {
                Text = "定时任务已结束！\n电脑将在 10 秒后进入睡眠模式...",
                Location = new Point(20, 18),
                Size = new Size(310, 48),
                ForeColor = Color.FromArgb(30, 41, 59)
            };
            Controls.Add(_msgLabel);

            var cancelBtn = new Button
            {
                Text = "取消睡眠",
                Location = new Point(20, 80),
                Size = new Size(145, 34),
                BackColor = Color.FromArgb(241, 245, 249),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            cancelBtn.Click += delegate
            {
                ShouldSleep = false;
                Close();
            };

            var sleepNowBtn = new Button
            {
                Text = "立即睡眠",
                Location = new Point(185, 80),
                Size = new Size(145, 34),
                BackColor = Color.FromArgb(37, 99, 235),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            sleepNowBtn.FlatAppearance.BorderSize = 0;
            sleepNowBtn.Click += delegate
            {
                ShouldSleep = true;
                Close();
            };

            Controls.Add(cancelBtn);
            Controls.Add(sleepNowBtn);

            _timer = new System.Windows.Forms.Timer { Interval = 1000 };
            _timer.Tick += delegate
            {
                _secondsLeft--;
                if (_secondsLeft <= 0)
                {
                    _timer.Stop();
                    ShouldSleep = true;
                    Close();
                }
                else
                {
                    _msgLabel.Text = "定时任务已结束！\n电脑将在 " + _secondsLeft + " 秒后进入睡眠模式...";
                }
            };
            _timer.Start();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _timer.Stop();
            base.OnFormClosing(e);
        }
    }

    public sealed class StepEditDialog : Form
    {
        private readonly ComboBox _kindCombo;
        private readonly ComboBox _mouseBtnCombo;
        private readonly CheckBox _doubleClickCheck;
        private readonly ComboBox _moveModeCombo;
        private readonly Label _xLabel;
        private readonly NumericUpDown _xNumeric;
        private readonly Label _yLabel;
        private readonly NumericUpDown _yNumeric;
        private readonly Label _msLabel;
        private readonly NumericUpDown _msNumeric;
        private readonly Label _moveDurLabel;
        private readonly NumericUpDown _moveDurNumeric;
        private readonly NumericUpDown _wheelNumeric;
        private readonly TextBox _noteBox;

        public MacroStep ResultStep { get; private set; }

        public StepEditDialog(MacroStep source)
        {
            ResultStep = source.Clone();

            Text = "编辑流程步骤";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            Font = new Font("Microsoft YaHei UI", 9.0f);
            ClientSize = new Size(390, 368);
            BackColor = Color.FromArgb(248, 250, 252);

            int y = 16;
            Controls.Add(new Label { Text = "步骤类型：", Location = new Point(18, y + 3), AutoSize = true });
            _kindCombo = new ComboBox
            {
                Location = new Point(112, y),
                Width = 256,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            _kindCombo.Items.Add("按键/组合键 (按下并松开)");
            _kindCombo.Items.Add("延时等待 (毫秒)");
            _kindCombo.Items.Add("按键按住 (KeyDown)");
            _kindCombo.Items.Add("按键松开 (KeyUp)");
            _kindCombo.Items.Add("鼠标点击 (单击/双击)");
            _kindCombo.Items.Add("鼠标移动 (相对距离/固定坐标)");
            _kindCombo.Items.Add("鼠标按住 (MouseDown)");
            _kindCombo.Items.Add("鼠标松开 (MouseUp)");
            _kindCombo.Items.Add("鼠标滚轮 (向上/向下)");
            _kindCombo.SelectedIndex = KindToIndex(ResultStep.Kind);
            Controls.Add(_kindCombo);

            y += 36;
            Controls.Add(new Label { Text = "鼠标按键：", Location = new Point(18, y + 3), AutoSize = true });
            _mouseBtnCombo = new ComboBox
            {
                Location = new Point(112, y),
                Width = 156,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            _mouseBtnCombo.Items.Add("鼠标左键 (Left)");
            _mouseBtnCombo.Items.Add("鼠标右键 (Right)");
            _mouseBtnCombo.Items.Add("鼠标中键 (Middle)");
            _mouseBtnCombo.Items.Add("侧键1 - 后退 (X1)");
            _mouseBtnCombo.Items.Add("侧键2 - 前进 (X2)");
            _mouseBtnCombo.SelectedIndex = MouseBtnToIndex(ResultStep.MouseButton);
            Controls.Add(_mouseBtnCombo);

            _doubleClickCheck = new CheckBox
            {
                Text = "双击",
                Location = new Point(282, y + 2),
                AutoSize = true,
                Checked = ResultStep.DoubleClick
            };
            Controls.Add(_doubleClickCheck);

            y += 36;
            Controls.Add(new Label { Text = "移动方式：", Location = new Point(18, y + 3), AutoSize = true });
            _moveModeCombo = new ComboBox
            {
                Location = new Point(112, y),
                Width = 256,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            _moveModeCombo.Items.Add("当前位置 (不移动)");
            _moveModeCombo.Items.Add("固定屏幕坐标 (X, Y)");
            _moveModeCombo.Items.Add("相对移动距离 (ΔX, ΔY)");
            if (ResultStep.MoveMode == MouseMoveMode.Absolute) _moveModeCombo.SelectedIndex = 1;
            else if (ResultStep.MoveMode == MouseMoveMode.Relative) _moveModeCombo.SelectedIndex = 2;
            else _moveModeCombo.SelectedIndex = 0;
            Controls.Add(_moveModeCombo);

            y += 36;
            _xLabel = new Label { Text = "X / ΔX：", Location = new Point(18, y + 3), AutoSize = true };
            Controls.Add(_xLabel);
            _xNumeric = new NumericUpDown
            {
                Location = new Point(112, y),
                Width = 96,
                Minimum = -20000,
                Maximum = 20000,
                Value = Clamp(ResultStep.MouseX, -20000, 20000)
            };
            Controls.Add(_xNumeric);

            _yLabel = new Label { Text = "Y / ΔY：", Location = new Point(218, y + 3), AutoSize = true };
            Controls.Add(_yLabel);
            _yNumeric = new NumericUpDown
            {
                Location = new Point(272, y),
                Width = 96,
                Minimum = -20000,
                Maximum = 20000,
                Value = Clamp(ResultStep.MouseY, -20000, 20000)
            };
            Controls.Add(_yNumeric);

            y += 36;
            _msLabel = new Label { Text = "按下时长 (ms)：", Location = new Point(18, y + 3), AutoSize = true };
            Controls.Add(_msLabel);
            _msNumeric = new NumericUpDown
            {
                Location = new Point(132, y),
                Width = 96,
                Minimum = 1,
                Maximum = 3600000,
                Increment = 10,
                Value = 60
            };
            Controls.Add(_msNumeric);

            _moveDurLabel = new Label { Text = "移时(ms)：", Location = new Point(236, y + 3), AutoSize = true };
            Controls.Add(_moveDurLabel);
            _moveDurNumeric = new NumericUpDown
            {
                Location = new Point(304, y),
                Width = 64,
                Minimum = 0,
                Maximum = 10000,
                Increment = 10,
                Value = Clamp(ResultStep.MoveDurationMs, 0, 10000)
            };
            Controls.Add(_moveDurNumeric);

            y += 36;
            Controls.Add(new Label { Text = "滚轮格数：", Location = new Point(18, y + 3), AutoSize = true });
            _wheelNumeric = new NumericUpDown
            {
                Location = new Point(112, y),
                Width = 96,
                Minimum = -50,
                Maximum = 50,
                Value = Clamp(ResultStep.WheelDelta != 0 ? (ResultStep.WheelDelta / 120) : 1, -50, 50)
            };
            Controls.Add(_wheelNumeric);
            Controls.Add(new Label { Text = "(正数向上，负数向下)", Location = new Point(218, y + 3), AutoSize = true, ForeColor = Color.FromArgb(100, 116, 139) });

            y += 36;
            Controls.Add(new Label { Text = "步骤备注：", Location = new Point(18, y + 3), AutoSize = true });
            _noteBox = new TextBox
            {
                Location = new Point(112, y),
                Width = 256,
                Text = ResultStep.Note ?? string.Empty
            };
            Controls.Add(_noteBox);

            y += 44;
            var okBtn = new Button
            {
                Text = "确定保存",
                Location = new Point(188, y),
                Size = new Size(86, 34),
                BackColor = Color.FromArgb(37, 99, 235),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                DialogResult = DialogResult.OK
            };
            okBtn.FlatAppearance.BorderSize = 0;

            var cancelBtn = new Button
            {
                Text = "取消",
                Location = new Point(282, y),
                Size = new Size(86, 34),
                BackColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                DialogResult = DialogResult.Cancel
            };

            Controls.Add(okBtn);
            Controls.Add(cancelBtn);
            AcceptButton = okBtn;
            CancelButton = cancelBtn;

            _kindCombo.SelectedIndexChanged += delegate { SyncFields(); };
            _moveModeCombo.SelectedIndexChanged += delegate { SyncFields(); };
            SyncFields();

            okBtn.Click += delegate
            {
                ResultStep.Kind = IndexToKind(_kindCombo.SelectedIndex);
                ResultStep.MouseButton = IndexToMouseBtn(_mouseBtnCombo.SelectedIndex);
                ResultStep.DoubleClick = _doubleClickCheck.Checked;
                ResultStep.MoveMode = IndexToMoveMode(_moveModeCombo.SelectedIndex, ResultStep.Kind);
                ResultStep.MouseX = (int)_xNumeric.Value;
                ResultStep.MouseY = (int)_yNumeric.Value;
                ResultStep.MoveDurationMs = (int)_moveDurNumeric.Value;
                ResultStep.WheelDelta = ((int)_wheelNumeric.Value == 0 ? 1 : (int)_wheelNumeric.Value) * 120;

                if (ResultStep.Kind == MacroStepKind.Delay)
                {
                    ResultStep.DelayMs = (int)_msNumeric.Value;
                }
                else if (ResultStep.Kind == MacroStepKind.KeyPress || ResultStep.Kind == MacroStepKind.MouseClick)
                {
                    ResultStep.HoldMs = (int)_msNumeric.Value;
                }
                ResultStep.Note = _noteBox.Text.Trim();
            };
        }

        private void SyncFields()
        {
            string kind = IndexToKind(_kindCombo.SelectedIndex);
            bool isDelay = kind == MacroStepKind.Delay;
            bool isKeyPress = kind == MacroStepKind.KeyPress;
            bool isMouseClick = kind == MacroStepKind.MouseClick;
            bool isMouseMove = kind == MacroStepKind.MouseMove;
            bool isMouseBtn = isMouseClick || kind == MacroStepKind.MouseDown || kind == MacroStepKind.MouseUp;
            bool isWheel = kind == MacroStepKind.MouseWheel;

            _mouseBtnCombo.Enabled = isMouseBtn;
            _doubleClickCheck.Enabled = isMouseClick;
            _moveModeCombo.Enabled = isMouseBtn || isMouseMove;

            if (isMouseMove && _moveModeCombo.SelectedIndex == 0)
            {
                _moveModeCombo.SelectedIndex = 2; // Default relative move
            }

            bool hasCoords = (isMouseBtn || isMouseMove) && _moveModeCombo.SelectedIndex != 0;
            _xNumeric.Enabled = hasCoords;
            _yNumeric.Enabled = hasCoords;
            _moveDurNumeric.Enabled = hasCoords;
            _moveDurLabel.Enabled = hasCoords;
            _xLabel.Text = _moveModeCombo.SelectedIndex == 2 ? "ΔX 距离：" : "X 坐标：";
            _yLabel.Text = _moveModeCombo.SelectedIndex == 2 ? "ΔY 距离：" : "Y 坐标：";

            _wheelNumeric.Enabled = isWheel;

            if (isDelay)
            {
                _msLabel.Text = "等待时长 (ms)：";
                _msNumeric.Enabled = true;
                _msNumeric.Minimum = 1;
                _msNumeric.Value = Clamp(ResultStep.DelayMs > 0 ? ResultStep.DelayMs : 30, 1, 3600000);
            }
            else if (isKeyPress || isMouseClick)
            {
                _msLabel.Text = "按下时长 (ms)：";
                _msNumeric.Enabled = true;
                _msNumeric.Minimum = isMouseClick ? 5 : 10;
                int defHold = isMouseClick ? 25 : 60;
                _msNumeric.Value = Clamp(ResultStep.HoldMs > 0 ? ResultStep.HoldMs : defHold, (int)_msNumeric.Minimum, 3600000);
            }
            else
            {
                _msLabel.Text = "按下时长：";
                _msNumeric.Enabled = false;
            }
        }

        private static int Clamp(int v, int min, int max)
        {
            if (v < min) return min;
            if (v > max) return max;
            return v;
        }

        private static int KindToIndex(string kind)
        {
            if (kind == MacroStepKind.Delay) return 1;
            if (kind == MacroStepKind.KeyDown) return 2;
            if (kind == MacroStepKind.KeyUp) return 3;
            if (kind == MacroStepKind.MouseClick) return 4;
            if (kind == MacroStepKind.MouseMove) return 5;
            if (kind == MacroStepKind.MouseDown) return 6;
            if (kind == MacroStepKind.MouseUp) return 7;
            if (kind == MacroStepKind.MouseWheel) return 8;
            return 0;
        }

        private static string IndexToKind(int idx)
        {
            if (idx == 1) return MacroStepKind.Delay;
            if (idx == 2) return MacroStepKind.KeyDown;
            if (idx == 3) return MacroStepKind.KeyUp;
            if (idx == 4) return MacroStepKind.MouseClick;
            if (idx == 5) return MacroStepKind.MouseMove;
            if (idx == 6) return MacroStepKind.MouseDown;
            if (idx == 7) return MacroStepKind.MouseUp;
            if (idx == 8) return MacroStepKind.MouseWheel;
            return MacroStepKind.KeyPress;
        }

        private static int MouseBtnToIndex(string btn)
        {
            if (btn == MouseButtonKind.Right) return 1;
            if (btn == MouseButtonKind.Middle) return 2;
            if (btn == MouseButtonKind.X1) return 3;
            if (btn == MouseButtonKind.X2) return 4;
            return 0;
        }

        private static string IndexToMouseBtn(int idx)
        {
            if (idx == 1) return MouseButtonKind.Right;
            if (idx == 2) return MouseButtonKind.Middle;
            if (idx == 3) return MouseButtonKind.X1;
            if (idx == 4) return MouseButtonKind.X2;
            return MouseButtonKind.Left;
        }

        private static string IndexToMoveMode(int idx, string kind)
        {
            if (idx == 1) return MouseMoveMode.Absolute;
            if (idx == 2) return MouseMoveMode.Relative;
            return kind == MacroStepKind.MouseMove ? MouseMoveMode.Relative : MouseMoveMode.Current;
        }
    }
}
