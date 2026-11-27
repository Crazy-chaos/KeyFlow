using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using KeyFlow.Models;

namespace KeyFlow.UI
{
    public sealed class VirtualKeyboardControl : Control
    {
        private sealed class KeyCapRect
        {
            public ushort Vk;
            public string Label;
            public float Ux;
            public float Uy;
            public float Uw;
            public float Uh;
            public bool IsModifier;
            public RectangleF PixelRect;
        }

        private readonly List<KeyCapRect> _caps = new List<KeyCapRect>();
        private readonly HashSet<ushort> _selectedVks = new HashSet<ushort>();
        private KeyCapRect _hoverCap;
        private KeyCapRect _pressedCap;
        private bool _multiSelectMode = true;

        public event EventHandler SelectionChanged;

        public bool MultiSelectMode
        {
            get { return _multiSelectMode; }
            set { _multiSelectMode = value; }
        }

        public VirtualKeyboardControl()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.UserPaint |
                ControlStyles.ResizeRedraw,
                true);
            BackColor = Color.FromArgb(241, 245, 249);
            Cursor = Cursors.Hand;
            BuildLayout();
        }

        public List<ushort> GetSelectedKeys()
        {
            return KeyCatalog.SortChordKeys(_selectedVks);
        }

        public void SetSelectedKeys(IEnumerable<ushort> vks)
        {
            _selectedVks.Clear();
            if (vks != null)
            {
                foreach (ushort vk in vks)
                {
                    _selectedVks.Add(KeyCatalog.NormalizeVk(vk));
                }
            }
            Invalidate();
            RaiseSelectionChanged();
        }

        public void ClearSelection()
        {
            if (_selectedVks.Count == 0) return;
            _selectedVks.Clear();
            Invalidate();
            RaiseSelectionChanged();
        }

        private void AddCap(ushort vk, string label, float ux, float uy, float uw, float uh)
        {
            var cap = new KeyCapRect
            {
                Vk = KeyCatalog.NormalizeVk(vk),
                Label = label,
                Ux = ux,
                Uy = uy,
                Uw = uw,
                Uh = uh,
                IsModifier = KeyCatalog.IsModifier(vk)
            };
            _caps.Add(cap);
        }

        private void BuildLayout()
        {
            _caps.Clear();

            // Row 0: Function keys + System keys
            AddCap(0x1B, "Esc", 0f, 0f, 1f, 0.95f);
            AddCap(0x70, "F1", 2.0f, 0f, 1f, 0.95f);
            AddCap(0x71, "F2", 3.0f, 0f, 1f, 0.95f);
            AddCap(0x72, "F3", 4.0f, 0f, 1f, 0.95f);
            AddCap(0x73, "F4", 5.0f, 0f, 1f, 0.95f);

            AddCap(0x74, "F5", 6.5f, 0f, 1f, 0.95f);
            AddCap(0x75, "F6", 7.5f, 0f, 1f, 0.95f);
            AddCap(0x76, "F7", 8.5f, 0f, 1f, 0.95f);
            AddCap(0x77, "F8", 9.5f, 0f, 1f, 0.95f);

            AddCap(0x78, "F9", 11.0f, 0f, 1f, 0.95f);
            AddCap(0x79, "F10", 12.0f, 0f, 1f, 0.95f);
            AddCap(0x7A, "F11", 13.0f, 0f, 1f, 0.95f);
            AddCap(0x7B, "F12", 14.0f, 0f, 1f, 0.95f);

            AddCap(0x2C, "PrtSc", 15.4f, 0f, 1f, 0.95f);
            AddCap(0x91, "ScrLk", 16.4f, 0f, 1f, 0.95f);
            AddCap(0x13, "Pause", 17.4f, 0f, 1f, 0.95f);

            // Row 1: Number row
            float r1 = 1.2f;
            AddCap(0xC0, "`", 0f, r1, 1f, 1f);
            AddCap(0x31, "1", 1f, r1, 1f, 1f);
            AddCap(0x32, "2", 2f, r1, 1f, 1f);
            AddCap(0x33, "3", 3f, r1, 1f, 1f);
            AddCap(0x34, "4", 4f, r1, 1f, 1f);
            AddCap(0x35, "5", 5f, r1, 1f, 1f);
            AddCap(0x36, "6", 6f, r1, 1f, 1f);
            AddCap(0x37, "7", 7f, r1, 1f, 1f);
            AddCap(0x38, "8", 8f, r1, 1f, 1f);
            AddCap(0x39, "9", 9f, r1, 1f, 1f);
            AddCap(0x30, "0", 10f, r1, 1f, 1f);
            AddCap(0xBD, "-", 11f, r1, 1f, 1f);
            AddCap(0xBB, "=", 12f, r1, 1f, 1f);
            AddCap(0x08, "Back", 13f, r1, 2f, 1f);

            AddCap(0x2D, "Ins", 15.4f, r1, 1f, 1f);
            AddCap(0x24, "Home", 16.4f, r1, 1f, 1f);
            AddCap(0x21, "PgUp", 17.4f, r1, 1f, 1f);

            AddCap(0x90, "Num", 18.8f, r1, 1f, 1f);
            AddCap(0x6F, "/", 19.8f, r1, 1f, 1f);
            AddCap(0x6A, "*", 20.8f, r1, 1f, 1f);
            AddCap(0x6D, "-", 21.8f, r1, 1f, 1f);

            // Row 2: QWERTY
            float r2 = 2.2f;
            AddCap(0x09, "Tab", 0f, r2, 1.5f, 1f);
            AddCap(0x51, "Q", 1.5f, r2, 1f, 1f);
            AddCap(0x57, "W", 2.5f, r2, 1f, 1f);
            AddCap(0x45, "E", 3.5f, r2, 1f, 1f);
            AddCap(0x52, "R", 4.5f, r2, 1f, 1f);
            AddCap(0x54, "T", 5.5f, r2, 1f, 1f);
            AddCap(0x59, "Y", 6.5f, r2, 1f, 1f);
            AddCap(0x55, "U", 7.5f, r2, 1f, 1f);
            AddCap(0x49, "I", 8.5f, r2, 1f, 1f);
            AddCap(0x4F, "O", 9.5f, r2, 1f, 1f);
            AddCap(0x50, "P", 10.5f, r2, 1f, 1f);
            AddCap(0xDB, "[", 11.5f, r2, 1f, 1f);
            AddCap(0xDD, "]", 12.5f, r2, 1f, 1f);
            AddCap(0xDC, "\\", 13.5f, r2, 1.5f, 1f);

            AddCap(0x2E, "Del", 15.4f, r2, 1f, 1f);
            AddCap(0x23, "End", 16.4f, r2, 1f, 1f);
            AddCap(0x22, "PgDn", 17.4f, r2, 1f, 1f);

            AddCap(0x67, "7", 18.8f, r2, 1f, 1f);
            AddCap(0x68, "8", 19.8f, r2, 1f, 1f);
            AddCap(0x69, "9", 20.8f, r2, 1f, 1f);
            AddCap(0x6B, "+", 21.8f, r2, 1f, 2f);

            // Row 3: ASDF
            float r3 = 3.2f;
            AddCap(0x14, "Caps", 0f, r3, 1.75f, 1f);
            AddCap(0x41, "A", 1.75f, r3, 1f, 1f);
            AddCap(0x53, "S", 2.75f, r3, 1f, 1f);
            AddCap(0x44, "D", 3.75f, r3, 1f, 1f);
            AddCap(0x46, "F", 4.75f, r3, 1f, 1f);
            AddCap(0x47, "G", 5.75f, r3, 1f, 1f);
            AddCap(0x48, "H", 6.75f, r3, 1f, 1f);
            AddCap(0x4A, "J", 7.75f, r3, 1f, 1f);
            AddCap(0x4B, "K", 8.75f, r3, 1f, 1f);
            AddCap(0x4C, "L", 9.75f, r3, 1f, 1f);
            AddCap(0xBA, ";", 10.75f, r3, 1f, 1f);
            AddCap(0xDE, "'", 11.75f, r3, 1f, 1f);
            AddCap(0x0D, "Enter", 12.75f, r3, 2.25f, 1f);

            AddCap(0x64, "4", 18.8f, r3, 1f, 1f);
            AddCap(0x65, "5", 19.8f, r3, 1f, 1f);
            AddCap(0x66, "6", 20.8f, r3, 1f, 1f);

            // Row 4: ZXCV
            float r4 = 4.2f;
            AddCap(0xA0, "LShift", 0f, r4, 2.25f, 1f);
            AddCap(0x5A, "Z", 2.25f, r4, 1f, 1f);
            AddCap(0x58, "X", 3.25f, r4, 1f, 1f);
            AddCap(0x43, "C", 4.25f, r4, 1f, 1f);
            AddCap(0x56, "V", 5.25f, r4, 1f, 1f);
            AddCap(0x42, "B", 6.25f, r4, 1f, 1f);
            AddCap(0x4E, "N", 7.25f, r4, 1f, 1f);
            AddCap(0x4D, "M", 8.25f, r4, 1f, 1f);
            AddCap(0xBC, ",", 9.25f, r4, 1f, 1f);
            AddCap(0xBE, ".", 10.25f, r4, 1f, 1f);
            AddCap(0xBF, "/", 11.25f, r4, 1f, 1f);
            AddCap(0xA1, "RShift", 12.25f, r4, 2.75f, 1f);

            AddCap(0x26, "↑", 16.4f, r4, 1f, 1f);

            AddCap(0x61, "1", 18.8f, r4, 1f, 1f);
            AddCap(0x62, "2", 19.8f, r4, 1f, 1f);
            AddCap(0x63, "3", 20.8f, r4, 1f, 1f);
            AddCap(0x0D, "Ent", 21.8f, r4, 1f, 2f);

            // Row 5: Bottom modifiers & Space
            float r5 = 5.2f;
            AddCap(0xA2, "LCtrl", 0f, r5, 1.25f, 1f);
            AddCap(0x5B, "LWin", 1.25f, r5, 1.25f, 1f);
            AddCap(0xA4, "LAlt", 2.5f, r5, 1.25f, 1f);
            AddCap(0x20, "Space", 3.75f, r5, 6.25f, 1f);
            AddCap(0xA5, "RAlt", 10.0f, r5, 1.25f, 1f);
            AddCap(0x5C, "RWin", 11.25f, r5, 1.25f, 1f);
            AddCap(0x5D, "Menu", 12.5f, r5, 1.25f, 1f);
            AddCap(0xA3, "RCtrl", 13.75f, r5, 1.25f, 1f);

            AddCap(0x25, "←", 15.4f, r5, 1f, 1f);
            AddCap(0x28, "↓", 16.4f, r5, 1f, 1f);
            AddCap(0x27, "→", 17.4f, r5, 1f, 1f);

            AddCap(0x60, "0", 18.8f, r5, 2f, 1f);
            AddCap(0x6E, ".", 20.8f, r5, 1f, 1f);
        }

        private void RecalculateRects()
        {
            const float totalUnitsX = 22.8f;
            const float totalUnitsY = 6.2f;
            float pad = 8f;
            float availW = Math.Max(100f, Width - pad * 2f);
            float availH = Math.Max(60f, Height - pad * 2f);

            float unit = Math.Min(availW / totalUnitsX, availH / totalUnitsY);
            float originX = (Width - totalUnitsX * unit) * 0.5f;
            float originY = (Height - totalUnitsY * unit) * 0.5f;
            float gap = Math.Max(2f, unit * 0.08f);

            for (int i = 0; i < _caps.Count; i++)
            {
                var c = _caps[i];
                c.PixelRect = new RectangleF(
                    originX + c.Ux * unit + gap * 0.5f,
                    originY + c.Uy * unit + gap * 0.5f,
                    c.Uw * unit - gap,
                    c.Uh * unit - gap);
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            RecalculateRects();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            RecalculateRects();

            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            // Outer keyboard chassis
            using (var bgBrush = new SolidBrush(Color.FromArgb(226, 232, 240)))
            using (var borderPen = new Pen(Color.FromArgb(203, 213, 225), 1f))
            using (var chassisPath = CreateRoundedRect(new RectangleF(1, 1, Width - 3, Height - 3), 8f))
            {
                g.FillPath(bgBrush, chassisPath);
                g.DrawPath(borderPen, chassisPath);
            }

            float baseFontSize = Math.Max(7.5f, Math.Min(9.5f, Height / 25f));
            using (var normalFont = new Font("Microsoft YaHei UI", baseFontSize, FontStyle.Regular))
            using (var boldFont = new Font("Microsoft YaHei UI", baseFontSize, FontStyle.Bold))
            using (var smallFont = new Font("Microsoft YaHei UI", Math.Max(6.5f, baseFontSize - 1.6f), FontStyle.Regular))
            using (var tinyFont = new Font("Microsoft YaHei UI", Math.Max(6.0f, baseFontSize - 2.3f), FontStyle.Regular))
            using (var sf = new StringFormat(StringFormatFlags.NoWrap) { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.None })
            {
                for (int i = 0; i < _caps.Count; i++)
                {
                    var cap = _caps[i];
                    bool selected = _selectedVks.Contains(cap.Vk);
                    bool hovered = (cap == _hoverCap);
                    bool pressed = (cap == _pressedCap);

                    Color fill;
                    Color border;
                    Color textColor;

                    if (selected)
                    {
                        fill = cap.IsModifier ? Color.FromArgb(217, 119, 6) : Color.FromArgb(37, 99, 235);
                        border = cap.IsModifier ? Color.FromArgb(180, 83, 9) : Color.FromArgb(29, 78, 216);
                        textColor = Color.White;
                    }
                    else if (pressed)
                    {
                        fill = Color.FromArgb(191, 219, 254);
                        border = Color.FromArgb(59, 130, 246);
                        textColor = Color.FromArgb(15, 23, 42);
                    }
                    else if (hovered)
                    {
                        fill = Color.FromArgb(239, 246, 255);
                        border = Color.FromArgb(96, 165, 250);
                        textColor = Color.FromArgb(15, 23, 42);
                    }
                    else if (cap.IsModifier)
                    {
                        fill = Color.FromArgb(241, 245, 249);
                        border = Color.FromArgb(148, 163, 184);
                        textColor = Color.FromArgb(30, 41, 59);
                    }
                    else
                    {
                        fill = Color.White;
                        border = Color.FromArgb(186, 198, 212);
                        textColor = Color.FromArgb(15, 23, 42);
                    }

                    RectangleF r = cap.PixelRect;
                    if (pressed)
                    {
                        r.Offset(0f, 1f);
                    }

                    using (var path = CreateRoundedRect(r, 4.5f))
                    using (var brush = new SolidBrush(fill))
                    using (var pen = new Pen(border, selected ? 1.5f : 1f))
                    using (var textBrush = new SolidBrush(textColor))
                    {
                        g.FillPath(brush, path);
                        g.DrawPath(pen, path);

                        Font f;
                        if (cap.Uw <= 1.05f && cap.Label.Length >= 5) f = tinyFont;
                        else if (cap.Uw <= 1.05f && cap.Label.Length >= 3) f = smallFont;
                        else if (cap.Label.Length >= 5) f = smallFont;
                        else f = selected ? boldFont : normalFont;
                        g.DrawString(cap.Label, f, textBrush, r, sf);
                    }
                }
            }
        }

        private KeyCapRect HitTest(Point pt)
        {
            for (int i = 0; i < _caps.Count; i++)
            {
                if (_caps[i].PixelRect.Contains(pt))
                {
                    return _caps[i];
                }
            }
            return null;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            var hit = HitTest(e.Location);
            if (hit != _hoverCap)
            {
                _hoverCap = hit;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hoverCap = null;
            _pressedCap = null;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;

            var hit = HitTest(e.Location);
            _pressedCap = hit;
            if (hit != null)
            {
                if (_multiSelectMode)
                {
                    if (_selectedVks.Contains(hit.Vk))
                    {
                        _selectedVks.Remove(hit.Vk);
                    }
                    else
                    {
                        _selectedVks.Add(hit.Vk);
                    }
                }
                else
                {
                    _selectedVks.Clear();
                    _selectedVks.Add(hit.Vk);
                }

                Invalidate();
                RaiseSelectionChanged();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (_pressedCap != null)
            {
                _pressedCap = null;
                Invalidate();
            }
        }

        private void RaiseSelectionChanged()
        {
            var h = SelectionChanged;
            if (h != null) h(this, EventArgs.Empty);
        }

        private static GraphicsPath CreateRoundedRect(RectangleF bounds, float radius)
        {
            float d = radius * 2f;
            var path = new GraphicsPath();
            if (d > bounds.Width) d = bounds.Width;
            if (d > bounds.Height) d = bounds.Height;
            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
