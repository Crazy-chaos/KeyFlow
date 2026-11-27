using System;
using System.Drawing;
using System.Windows.Forms;
using KeyFlow.Core;
using KeyFlow.Models;

namespace KeyFlow.UI
{
    public sealed class HotkeyCaptureBox : TextBox
    {
        private HotkeyBinding _binding = new HotkeyBinding(0, 0x77);
        private bool _capturing;

        public event EventHandler BindingChanged;

        public HotkeyBinding Binding
        {
            get { return _binding.Clone(); }
            set
            {
                _binding = value != null ? value.Clone() : new HotkeyBinding(0, 0x77);
                _capturing = false;
                RefreshDisplay();
            }
        }

        public HotkeyCaptureBox()
        {
            ReadOnly = true;
            TextAlign = HorizontalAlignment.Center;
            BackColor = Color.White;
            ForeColor = Color.FromArgb(15, 23, 42);
            Cursor = Cursors.Hand;
            ShortcutsEnabled = false;
            RefreshDisplay();
        }

        protected override void OnEnter(EventArgs e)
        {
            base.OnEnter(e);
            _capturing = true;
            BackColor = Color.FromArgb(254, 249, 195);
            Text = "请按键...";
        }

        protected override void OnLeave(EventArgs e)
        {
            base.OnLeave(e);
            _capturing = false;
            BackColor = Color.White;
            RefreshDisplay();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (!_capturing)
            {
                return base.ProcessCmdKey(ref msg, keyData);
            }

            Keys keyCode = keyData & Keys.KeyCode;

            // Escape cancels capture without overwriting
            if (keyCode == Keys.Escape)
            {
                _capturing = false;
                BackColor = Color.White;
                RefreshDisplay();
                return true;
            }

            // Ignore bare modifier keys while waiting for trigger key
            if (keyCode == Keys.ControlKey || keyCode == Keys.ShiftKey || keyCode == Keys.Menu ||
                keyCode == Keys.LControlKey || keyCode == Keys.RControlKey ||
                keyCode == Keys.LShiftKey || keyCode == Keys.RShiftKey ||
                keyCode == Keys.LMenu || keyCode == Keys.RMenu ||
                keyCode == Keys.LWin || keyCode == Keys.RWin)
            {
                return true;
            }

            uint mods = 0;
            if ((keyData & Keys.Control) != 0) mods |= NativeInput.MOD_CONTROL;
            if ((keyData & Keys.Alt) != 0) mods |= NativeInput.MOD_ALT;
            if ((keyData & Keys.Shift) != 0) mods |= NativeInput.MOD_SHIFT;

            _binding = new HotkeyBinding(mods, (uint)keyCode);
            _capturing = false;
            BackColor = Color.White;
            RefreshDisplay();

            var h = BindingChanged;
            if (h != null) h(this, EventArgs.Empty);

            return true;
        }

        private void RefreshDisplay()
        {
            Text = _binding != null ? _binding.ToDisplayString() : "(未设置)";
        }
    }
}
