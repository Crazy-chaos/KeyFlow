using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using KeyFlow.Models;

namespace KeyFlow.Core
{
    public enum RecordedEventKind
    {
        KeyDown,
        KeyUp,
        MouseDown,
        MouseUp,
        MouseMove,
        MouseWheel
    }

    public sealed class RecordedRawEvent
    {
        public RecordedEventKind EventKind { get; set; }
        public ushort Vk { get; set; }
        public string MouseButton { get; set; }
        public int X { get; set; }
        public int Y { get; set; }
        public int WheelDelta { get; set; }
        public long ElapsedMs { get; set; }
    }

    public sealed class RecordOptions
    {
        public bool RecordKeyboard { get; set; }
        public bool RecordMouseClicks { get; set; }
        public bool RecordMouseMove { get; set; }
        public string MouseMoveMode { get; set; }
        public int MinMovePixels { get; set; }
        public bool KeepRealDelays { get; set; }
        public int DefaultDelayMs { get; set; }
        public int DefaultHoldMs { get; set; }

        public RecordOptions()
        {
            RecordKeyboard = true;
            RecordMouseClicks = true;
            RecordMouseMove = false;
            MouseMoveMode = Models.MouseMoveMode.Relative;
            MinMovePixels = 15;
            KeepRealDelays = true;
            DefaultDelayMs = 30;
            DefaultHoldMs = 60;
        }
    }

    public sealed class MacroRecorder : IDisposable
    {
        private IntPtr _kbHookId = IntPtr.Zero;
        private IntPtr _mouseHookId = IntPtr.Zero;
        private NativeInput.LowLevelHookProc _kbProc;
        private NativeInput.LowLevelHookProc _mouseProc;
        private readonly Stopwatch _sw = new Stopwatch();
        private readonly HashSet<ushort> _heldKeys = new HashSet<ushort>();
        private readonly HashSet<string> _heldMouseButtons = new HashSet<string>();
        private readonly List<RecordedRawEvent> _rawEvents = new List<RecordedRawEvent>();
        private readonly HashSet<uint> _ignoredSingleVks = new HashSet<uint>();
        private RecordOptions _activeOptions = new RecordOptions();
        private uint _currentPid;
        private bool _hasAnchor;
        private int _anchorX;
        private int _anchorY;
        private long _lastMoveLogMs;
        private bool _isRecording;

        public event Action<string> LiveEventLogged;

        public bool IsRecording
        {
            get { return _isRecording; }
        }

        public void SetIgnoredHotkeys(params HotkeyBinding[] bindings)
        {
            _ignoredSingleVks.Clear();
            if (bindings == null) return;
            for (int i = 0; i < bindings.Length; i++)
            {
                if (bindings[i] != null && bindings[i].Modifiers == 0 && bindings[i].Vk != 0)
                {
                    _ignoredSingleVks.Add(bindings[i].Vk);
                }
            }
        }

        public bool Start(RecordOptions options)
        {
            if (_isRecording) return true;
            _activeOptions = options ?? new RecordOptions();
            if (!_activeOptions.RecordKeyboard && !_activeOptions.RecordMouseClicks && !_activeOptions.RecordMouseMove)
            {
                return false;
            }

            _heldKeys.Clear();
            _heldMouseButtons.Clear();
            _rawEvents.Clear();
            _lastMoveLogMs = 0;

            NativeInput.POINT startPt;
            if (NativeInput.GetCursorPos(out startPt))
            {
                _hasAnchor = true;
                _anchorX = startPt.x;
                _anchorY = startPt.y;
            }
            else
            {
                _hasAnchor = false;
            }

            _sw.Reset();
            _sw.Start();

            using (Process curProcess = Process.GetCurrentProcess())
            using (ProcessModule curModule = curProcess.MainModule)
            {
                _currentPid = (uint)curProcess.Id;
                IntPtr hMod = NativeInput.GetModuleHandle(curModule.ModuleName);

                if (_activeOptions.RecordKeyboard)
                {
                    _kbProc = KeyboardHookCallback;
                    _kbHookId = NativeInput.SetWindowsHookEx(NativeInput.WH_KEYBOARD_LL, _kbProc, hMod, 0);
                    if (_kbHookId == IntPtr.Zero)
                    {
                        UnhookAll();
                        return false;
                    }
                }

                if (_activeOptions.RecordMouseClicks || _activeOptions.RecordMouseMove)
                {
                    _mouseProc = MouseHookCallback;
                    _mouseHookId = NativeInput.SetWindowsHookEx(NativeInput.WH_MOUSE_LL, _mouseProc, hMod, 0);
                    if (_mouseHookId == IntPtr.Zero)
                    {
                        UnhookAll();
                        return false;
                    }
                }
            }

            _isRecording = true;
            return true;
        }

        public List<MacroStep> Stop()
        {
            if (!_isRecording)
            {
                return new List<MacroStep>();
            }

            _isRecording = false;
            _sw.Stop();
            UnhookAll();

            var snapshot = new List<RecordedRawEvent>(_rawEvents);
            _rawEvents.Clear();
            _heldKeys.Clear();
            _heldMouseButtons.Clear();

            return BuildStepsFromRawEvents(snapshot, _activeOptions, _hasAnchor, _anchorX, _anchorY);
        }

        private void UnhookAll()
        {
            if (_kbHookId != IntPtr.Zero)
            {
                NativeInput.UnhookWindowsHookEx(_kbHookId);
                _kbHookId = IntPtr.Zero;
            }
            if (_mouseHookId != IntPtr.Zero)
            {
                NativeInput.UnhookWindowsHookEx(_mouseHookId);
                _mouseHookId = IntPtr.Zero;
            }
        }

        private IntPtr KeyboardHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && _isRecording && _activeOptions.RecordKeyboard)
            {
                int msg = wParam.ToInt32();
                bool isDown = (msg == NativeInput.WM_KEYDOWN || msg == NativeInput.WM_SYSKEYDOWN);
                bool isUp = (msg == NativeInput.WM_KEYUP || msg == NativeInput.WM_SYSKEYUP);

                if (isDown || isUp)
                {
                    var data = (NativeInput.KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(NativeInput.KBDLLHOOKSTRUCT));
                    if ((data.flags & NativeInput.LLKHF_INJECTED) == 0 && !_ignoredSingleVks.Contains(data.vkCode))
                    {
                        ushort vk = KeyCatalog.NormalizeVk((ushort)data.vkCode);
                        long nowMs = _sw.ElapsedMilliseconds;

                        if (isDown)
                        {
                            if (_heldKeys.Add(vk))
                            {
                                _rawEvents.Add(new RecordedRawEvent
                                {
                                    EventKind = RecordedEventKind.KeyDown,
                                    Vk = vk,
                                    ElapsedMs = nowMs
                                });
                                RaiseLog("键盘 ↓ " + KeyCatalog.GetDisplayName(vk));
                            }
                        }
                        else if (isUp)
                        {
                            if (_heldKeys.Remove(vk))
                            {
                                _rawEvents.Add(new RecordedRawEvent
                                {
                                    EventKind = RecordedEventKind.KeyUp,
                                    Vk = vk,
                                    ElapsedMs = nowMs
                                });
                            }
                        }
                    }
                }
            }
            return NativeInput.CallNextHookEx(_kbHookId, nCode, wParam, lParam);
        }

        private IntPtr MouseHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && _isRecording)
            {
                int msg = wParam.ToInt32();
                var data = (NativeInput.MSLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(NativeInput.MSLLHOOKSTRUCT));

                if ((data.flags & NativeInput.LLMHF_INJECTED) == 0)
                {
                    // Ignore clicks & movements over KeyFlow's own window (e.g. clicking "Stop Recording")
                    if (!NativeInput.IsPointOnCurrentProcessWindow(data.pt, _currentPid))
                    {
                        long nowMs = _sw.ElapsedMilliseconds;

                        if (msg == NativeInput.WM_MOUSEMOVE)
                        {
                            if (_activeOptions.RecordMouseMove)
                            {
                                _rawEvents.Add(new RecordedRawEvent
                                {
                                    EventKind = RecordedEventKind.MouseMove,
                                    X = data.pt.x,
                                    Y = data.pt.y,
                                    ElapsedMs = nowMs
                                });
                                if (nowMs - _lastMoveLogMs >= 200)
                                {
                                    _lastMoveLogMs = nowMs;
                                    RaiseLog(string.Format("鼠标移动 ({0}, {1})", data.pt.x, data.pt.y));
                                }
                            }
                        }
                        else if (_activeOptions.RecordMouseClicks)
                        {
                            HandleMouseAction(msg, data, nowMs);
                        }
                    }
                }
            }
            return NativeInput.CallNextHookEx(_mouseHookId, nCode, wParam, lParam);
        }

        private void HandleMouseAction(int msg, NativeInput.MSLLHOOKSTRUCT data, long nowMs)
        {
            if (msg == NativeInput.WM_MOUSEWHEEL)
            {
                short delta = unchecked((short)((data.mouseData >> 16) & 0xFFFF));
                if (delta != 0)
                {
                    _rawEvents.Add(new RecordedRawEvent
                    {
                        EventKind = RecordedEventKind.MouseWheel,
                        WheelDelta = delta,
                        X = data.pt.x,
                        Y = data.pt.y,
                        ElapsedMs = nowMs
                    });
                    RaiseLog(delta > 0 ? "滚轮 ↑" : "滚轮 ↓");
                }
                return;
            }

            string btn = null;
            bool isDown = false;
            bool isUp = false;

            if (msg == NativeInput.WM_LBUTTONDOWN) { btn = MouseButtonKind.Left; isDown = true; }
            else if (msg == NativeInput.WM_LBUTTONUP) { btn = MouseButtonKind.Left; isUp = true; }
            else if (msg == NativeInput.WM_RBUTTONDOWN) { btn = MouseButtonKind.Right; isDown = true; }
            else if (msg == NativeInput.WM_RBUTTONUP) { btn = MouseButtonKind.Right; isUp = true; }
            else if (msg == NativeInput.WM_MBUTTONDOWN) { btn = MouseButtonKind.Middle; isDown = true; }
            else if (msg == NativeInput.WM_MBUTTONUP) { btn = MouseButtonKind.Middle; isUp = true; }
            else if (msg == NativeInput.WM_XBUTTONDOWN || msg == NativeInput.WM_XBUTTONUP)
            {
                ushort xBtn = (ushort)((data.mouseData >> 16) & 0xFFFF);
                btn = (xBtn == 2) ? MouseButtonKind.X2 : MouseButtonKind.X1;
                isDown = (msg == NativeInput.WM_XBUTTONDOWN);
                isUp = (msg == NativeInput.WM_XBUTTONUP);
            }

            if (btn == null) return;

            if (isDown)
            {
                if (_heldMouseButtons.Add(btn))
                {
                    _rawEvents.Add(new RecordedRawEvent
                    {
                        EventKind = RecordedEventKind.MouseDown,
                        MouseButton = btn,
                        X = data.pt.x,
                        Y = data.pt.y,
                        ElapsedMs = nowMs
                    });
                    RaiseLog(MouseButtonKind.GetDisplayName(btn) + " ↓");
                }
            }
            else if (isUp)
            {
                if (_heldMouseButtons.Remove(btn))
                {
                    _rawEvents.Add(new RecordedRawEvent
                    {
                        EventKind = RecordedEventKind.MouseUp,
                        MouseButton = btn,
                        X = data.pt.x,
                        Y = data.pt.y,
                        ElapsedMs = nowMs
                    });
                }
            }
        }

        private void RaiseLog(string msg)
        {
            var handler = LiveEventLogged;
            if (handler != null) handler(msg);
        }

        /// <summary>
        /// Converts a mixed chronological stream of keyboard, mouse click, mouse wheel, and mouse move events
        /// into clean, editable MacroSteps. Preserves chord merging (Ctrl+C), fast keyboard rollover separation (1->2->3),
        /// and coalesced mouse movements (relative distance ΔX/ΔY or absolute X,Y).
        /// </summary>
        public static List<MacroStep> BuildStepsFromRawEvents(
            IList<RecordedRawEvent> events,
            RecordOptions options,
            bool hasInitialAnchor,
            int initialAnchorX,
            int initialAnchorY)
        {
            var steps = new List<MacroStep>();
            if (events == null || events.Count == 0) return steps;
            var opt = options ?? new RecordOptions();

            // 1. Pair keyboard down/up into key spans, mouse down/up into click actions, and keep move/wheel events
            var kbSpans = new List<KeySpan>();
            var pendingKb = new Dictionary<ushort, List<KeySpan>>();
            var pendingMouse = new Dictionary<string, List<TimelineAction>>();
            var actions = new List<TimelineAction>();

            // Coalesce mouse moves cleanly
            bool havePos = hasInitialAnchor;
            int anchorX = initialAnchorX;
            int anchorY = initialAnchorY;
            bool moveActive = false;
            long moveStartMs = 0;
            long moveLastMs = 0;
            int moveCurX = anchorX;
            int moveCurY = anchorY;
            int minPx = Math.Max(3, opt.MinMovePixels);

            Action flushMove = delegate
            {
                if (!moveActive) return;
                int dx = moveCurX - anchorX;
                int dy = moveCurY - anchorY;
                int manhattan = Math.Abs(dx) + Math.Abs(dy);
                if (opt.RecordMouseMove && manhattan >= minPx)
                {
                    int dur = (int)Math.Max(0, Math.Min(3000, moveLastMs - moveStartMs));
                    MacroStep moveStep = (opt.MouseMoveMode == MouseMoveMode.Absolute)
                        ? MacroStep.CreateMouseMove(MouseMoveMode.Absolute, moveCurX, moveCurY, dur, "录制移动")
                        : MacroStep.CreateMouseMove(MouseMoveMode.Relative, dx, dy, dur, "录制距离");
                    actions.Add(new TimelineAction
                    {
                        StartMs = moveStartMs,
                        EndMs = Math.Max(moveStartMs, moveLastMs),
                        Step = moveStep
                    });
                    anchorX = moveCurX;
                    anchorY = moveCurY;
                }
                moveActive = false;
            };

            long lastEventMs = events[events.Count - 1].ElapsedMs;

            for (int i = 0; i < events.Count; i++)
            {
                var ev = events[i];

                if (ev.EventKind == RecordedEventKind.MouseMove)
                {
                    if (!opt.RecordMouseMove) continue;
                    if (!havePos)
                    {
                        havePos = true;
                        anchorX = ev.X;
                        anchorY = ev.Y;
                        moveCurX = ev.X;
                        moveCurY = ev.Y;
                        continue;
                    }

                    // If user paused moving for >= 150ms, flush previous gesture before starting a new move
                    if (moveActive && (ev.ElapsedMs - moveLastMs) >= 150)
                    {
                        flushMove();
                    }

                    if (!moveActive)
                    {
                        moveActive = true;
                        moveStartMs = ev.ElapsedMs;
                    }
                    moveCurX = ev.X;
                    moveCurY = ev.Y;
                    moveLastMs = ev.ElapsedMs;
                    continue;
                }

                // Flush accumulated mouse movement before any discrete click / wheel / key press
                if (moveActive)
                {
                    flushMove();
                }

                if (ev.EventKind == RecordedEventKind.KeyDown)
                {
                    ushort vk = KeyCatalog.NormalizeVk(ev.Vk);
                    var span = new KeySpan
                    {
                        Vk = vk,
                        IsModifier = KeyCatalog.IsModifier(vk),
                        DownMs = ev.ElapsedMs,
                        UpMs = -1
                    };
                    kbSpans.Add(span);
                    List<KeySpan> q;
                    if (!pendingKb.TryGetValue(vk, out q))
                    {
                        q = new List<KeySpan>();
                        pendingKb[vk] = q;
                    }
                    q.Add(span);
                }
                else if (ev.EventKind == RecordedEventKind.KeyUp)
                {
                    ushort vk = KeyCatalog.NormalizeVk(ev.Vk);
                    List<KeySpan> q;
                    if (pendingKb.TryGetValue(vk, out q) && q.Count > 0)
                    {
                        q[0].UpMs = ev.ElapsedMs;
                        q.RemoveAt(0);
                    }
                }
                else if (ev.EventKind == RecordedEventKind.MouseDown)
                {
                    string btn = string.IsNullOrEmpty(ev.MouseButton) ? MouseButtonKind.Left : ev.MouseButton;
                    if (!havePos)
                    {
                        havePos = true;
                        anchorX = ev.X;
                        anchorY = ev.Y;
                    }
                    else if (opt.RecordMouseMove)
                    {
                        // Flush any direct jump delta to click point
                        int dx = ev.X - anchorX;
                        int dy = ev.Y - anchorY;
                        if (Math.Abs(dx) + Math.Abs(dy) >= minPx)
                        {
                            MacroStep jumpStep = (opt.MouseMoveMode == MouseMoveMode.Absolute)
                                ? MacroStep.CreateMouseMove(MouseMoveMode.Absolute, ev.X, ev.Y, 0, "录制移动")
                                : MacroStep.CreateMouseMove(MouseMoveMode.Relative, dx, dy, 0, "录制距离");
                            actions.Add(new TimelineAction { StartMs = ev.ElapsedMs, EndMs = ev.ElapsedMs, Step = jumpStep });
                            anchorX = ev.X;
                            anchorY = ev.Y;
                        }
                    }

                    var act = new TimelineAction
                    {
                        StartMs = ev.ElapsedMs,
                        EndMs = -1,
                        Step = MacroStep.CreateMouseClick(btn, Math.Max(15, opt.DefaultHoldMs), false, MouseMoveMode.Current, 0, 0, 0, "录制鼠标")
                    };
                    actions.Add(act);

                    List<TimelineAction> mq;
                    if (!pendingMouse.TryGetValue(btn, out mq))
                    {
                        mq = new List<TimelineAction>();
                        pendingMouse[btn] = mq;
                    }
                    mq.Add(act);
                }
                else if (ev.EventKind == RecordedEventKind.MouseUp)
                {
                    string btn = string.IsNullOrEmpty(ev.MouseButton) ? MouseButtonKind.Left : ev.MouseButton;
                    List<TimelineAction> mq;
                    if (pendingMouse.TryGetValue(btn, out mq) && mq.Count > 0)
                    {
                        var act = mq[0];
                        mq.RemoveAt(0);
                        act.EndMs = ev.ElapsedMs;
                        act.Step.HoldMs = ClampHoldMs(ev.ElapsedMs - act.StartMs, Math.Min(40, opt.DefaultHoldMs));
                    }
                }
                else if (ev.EventKind == RecordedEventKind.MouseWheel)
                {
                    actions.Add(new TimelineAction
                    {
                        StartMs = ev.ElapsedMs,
                        EndMs = ev.ElapsedMs,
                        Step = MacroStep.CreateMouseWheel(ev.WheelDelta, "录制滚轮")
                    });
                }
            }

            // Flush any trailing mouse move
            flushMove();

            // Close any unclosed mouse actions
            for (int i = 0; i < actions.Count; i++)
            {
                if (actions[i].EndMs < actions[i].StartMs)
                {
                    actions[i].EndMs = actions[i].StartMs + Math.Max(15, actions[i].Step.HoldMs);
                }
            }

            // 2. Build keyboard actions (smart modifier chords + fast rollover separation)
            BuildKeyboardActions(kbSpans, lastEventMs, opt.DefaultHoldMs, actions);

            // 3. Sort all unified keyboard + mouse actions chronologically (preserve insertion order on equal timestamps)
            for (int i = 0; i < actions.Count; i++) actions[i].Order = i;
            actions.Sort(delegate(TimelineAction a, TimelineAction b)
            {
                int cmp = a.StartMs.CompareTo(b.StartMs);
                if (cmp != 0) return cmp;
                return a.Order.CompareTo(b.Order);
            });

            // 4. Emit MacroSteps with clean Delay steps between actions
            long prevStartMs = -1;
            long prevEndMs = -1;
            for (int i = 0; i < actions.Count; i++)
            {
                var act = actions[i];
                if (i > 0)
                {
                    long gap = act.StartMs - prevEndMs;
                    if (gap < 0) gap = act.StartMs - prevStartMs;
                    AppendDelayIfNeeded(steps, Math.Max(0, gap), opt.KeepRealDelays, opt.DefaultDelayMs);
                }
                steps.Add(act.Step);
                prevStartMs = act.StartMs;
                prevEndMs = act.EndMs;
            }

            return steps;
        }

        private static void BuildKeyboardActions(List<KeySpan> spans, long lastEventMs, int defaultHoldMs, List<TimelineAction> output)
        {
            if (spans.Count == 0) return;

            for (int i = 0; i < spans.Count; i++)
            {
                if (spans[i].UpMs < spans[i].DownMs)
                {
                    spans[i].UpMs = spans[i].DownMs + Math.Max(20, defaultHoldMs);
                    if (spans[i].UpMs > lastEventMs) spans[i].UpMs = Math.Max(spans[i].DownMs + 20, lastEventMs);
                }
            }

            var consumedModifiers = new HashSet<KeySpan>();

            for (int i = 0; i < spans.Count; i++)
            {
                var s = spans[i];
                if (s.IsModifier) continue;

                var chordKeys = new List<ushort>();
                for (int j = 0; j < i; j++)
                {
                    var prev = spans[j];
                    if (prev.IsModifier && prev.DownMs <= s.DownMs && prev.UpMs >= s.DownMs)
                    {
                        chordKeys.Add(prev.Vk);
                        consumedModifiers.Add(prev);
                    }
                }
                chordKeys.Add(s.Vk);

                long endMs = s.UpMs;
                while (i + 1 < spans.Count && !spans[i + 1].IsModifier && (spans[i + 1].DownMs - s.DownMs) <= 20)
                {
                    i++;
                    chordKeys.Add(spans[i].Vk);
                    if (spans[i].UpMs > endMs) endMs = spans[i].UpMs;
                }

                output.Add(new TimelineAction
                {
                    StartMs = s.DownMs,
                    EndMs = endMs,
                    Step = MacroStep.CreateKeyPress(chordKeys, ClampHoldMs(endMs - s.DownMs, defaultHoldMs), "录制按键")
                });
            }

            for (int i = 0; i < spans.Count; i++)
            {
                var s = spans[i];
                if (s.IsModifier && !consumedModifiers.Contains(s))
                {
                    output.Add(new TimelineAction
                    {
                        StartMs = s.DownMs,
                        EndMs = s.UpMs,
                        Step = MacroStep.CreateKeyPress(new ushort[] { s.Vk }, ClampHoldMs(s.UpMs - s.DownMs, defaultHoldMs), "录制按键")
                    });
                }
            }
        }

        private sealed class KeySpan
        {
            public ushort Vk;
            public bool IsModifier;
            public long DownMs;
            public long UpMs;
        }

        private sealed class TimelineAction
        {
            public long StartMs;
            public long EndMs;
            public int Order;
            public MacroStep Step;
        }

        private static int ClampHoldMs(long diff, int defaultHoldMs)
        {
            if (diff <= 0) return Math.Max(15, defaultHoldMs);
            if (diff < 15) return 15;
            if (diff > 5000) return 5000;
            return (int)diff;
        }

        private static void AppendDelayIfNeeded(List<MacroStep> steps, long gapMs, bool keepRealDelays, int defaultDelayMs)
        {
            if (steps.Count == 0) return;

            int delay;
            if (keepRealDelays)
            {
                if (gapMs < 10) return;
                delay = (int)Math.Min(gapMs, 600000);
            }
            else
            {
                delay = Math.Max(10, defaultDelayMs);
            }

            steps.Add(MacroStep.CreateDelay(delay, "录制间隔"));
        }

        public void Dispose()
        {
            _isRecording = false;
            UnhookAll();
        }
    }
}
