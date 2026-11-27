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
        private readonly NumericUpDown _msNumeric;
        private readonly Label _msLabel;
        private readonly TextBox _noteBox;

        public MacroStep ResultStep { get; private set; }

        public StepEditDialog(MacroStep source)
        {
            ResultStep = source.Clone();

            Text = "编辑步骤";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            Font = new Font("Microsoft YaHei UI", 9.5f);
            ClientSize = new Size(340, 210);
            BackColor = Color.FromArgb(248, 250, 252);

            Controls.Add(new Label { Text = "步骤类型：", Location = new Point(20, 20), AutoSize = true });
            _kindCombo = new ComboBox
            {
                Location = new Point(105, 16),
                Width = 210,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            _kindCombo.Items.Add("按键/组合键 (按下后松开)");
            _kindCombo.Items.Add("延时等待 (毫秒)");
            _kindCombo.Items.Add("仅按住 (KeyDown)");
            _kindCombo.Items.Add("仅松开 (KeyUp)");
            _kindCombo.Items.Add("鼠标点击 (左/右键)");

            if (ResultStep.Kind == MacroStepKind.Delay) _kindCombo.SelectedIndex = 1;
            else if (ResultStep.Kind == MacroStepKind.KeyDown) _kindCombo.SelectedIndex = 2;
            else if (ResultStep.Kind == MacroStepKind.KeyUp) _kindCombo.SelectedIndex = 3;
            else if (ResultStep.Kind == MacroStepKind.MouseClick) _kindCombo.SelectedIndex = 4;
            else _kindCombo.SelectedIndex = 0;

            Controls.Add(_kindCombo);

            _msLabel = new Label { Text = "按下时长 (ms)：", Location = new Point(20, 62), AutoSize = true };
            Controls.Add(_msLabel);

            _msNumeric = new NumericUpDown
            {
                Location = new Point(135, 58),
                Width = 180,
                Minimum = 1,
                Maximum = 3600000,
                Increment = 10
            };
            Controls.Add(_msNumeric);

            Controls.Add(new Label { Text = "步骤备注：", Location = new Point(20, 104), AutoSize = true });
            _noteBox = new TextBox
            {
                Location = new Point(105, 100),
                Width = 210,
                Text = ResultStep.Note ?? string.Empty
            };
            Controls.Add(_noteBox);

            var okBtn = new Button
            {
                Text = "确定保存",
                Location = new Point(135, 152),
                Size = new Size(85, 34),
                BackColor = Color.FromArgb(37, 99, 235),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                DialogResult = DialogResult.OK
            };
            okBtn.FlatAppearance.BorderSize = 0;

            var cancelBtn = new Button
            {
                Text = "取消",
                Location = new Point(230, 152),
                Size = new Size(85, 34),
                BackColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                DialogResult = DialogResult.Cancel
            };

            Controls.Add(okBtn);
            Controls.Add(cancelBtn);
            AcceptButton = okBtn;
            CancelButton = cancelBtn;

            _kindCombo.SelectedIndexChanged += delegate { SyncFields(); };
            SyncFields();

            okBtn.Click += delegate
            {
                if (_kindCombo.SelectedIndex == 1)
                {
                    ResultStep.Kind = MacroStepKind.Delay;
                    ResultStep.DelayMs = (int)_msNumeric.Value;
                }
                else if (_kindCombo.SelectedIndex == 2)
                {
                    ResultStep.Kind = MacroStepKind.KeyDown;
                }
                else if (_kindCombo.SelectedIndex == 3)
                {
                    ResultStep.Kind = MacroStepKind.KeyUp;
                }
                else if (_kindCombo.SelectedIndex == 4)
                {
                    ResultStep.Kind = MacroStepKind.MouseClick;
                    ResultStep.HoldMs = (int)_msNumeric.Value;
                }
                else
                {
                    ResultStep.Kind = MacroStepKind.KeyPress;
                    ResultStep.HoldMs = (int)_msNumeric.Value;
                }
                ResultStep.Note = _noteBox.Text.Trim();
            };
        }

        private void SyncFields()
        {
            if (_kindCombo.SelectedIndex == 1)
            {
                _msLabel.Text = "等待时长 (ms)：";
                _msNumeric.Enabled = true;
                _msNumeric.Minimum = 1;
                _msNumeric.Value = Math.Max(1, ResultStep.DelayMs > 0 ? ResultStep.DelayMs : 30);
            }
            else if (_kindCombo.SelectedIndex == 0 || _kindCombo.SelectedIndex == 4)
            {
                _msLabel.Text = "按下时长 (ms)：";
                _msNumeric.Enabled = true;
                _msNumeric.Minimum = 10;
                _msNumeric.Value = Math.Max(10, ResultStep.HoldMs > 0 ? ResultStep.HoldMs : 60);
            }
            else
            {
                _msLabel.Text = "时长 (无需设置)：";
                _msNumeric.Enabled = false;
            }
        }
    }
}
