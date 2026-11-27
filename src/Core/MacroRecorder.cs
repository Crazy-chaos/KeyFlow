using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using KeyFlow.Models;

namespace KeyFlow.Core
{
    public sealed class RecordedRawEvent
    {
        public ushort Vk { get; set; }
        public bool IsKeyDown { get; set; }
        public long ElapsedMs { get; set; }
    }

    public sealed class MacroRecorder : IDisposable
    {
        private IntPtr _hookId = IntPtr.Zero;
        private NativeInput.LowLevelKeyboardProc _proc;
        private readonly Stopwatch _sw = new Stopwatch();
        private readonly HashSet<ushort> _heldKeys = new HashSet<ushort>();
        private readonly List<RecordedRawEvent> _rawEvents = new List<RecordedRawEvent>();
        private readonly HashSet<uint> _ignoredSingleVks = new HashSet<uint>();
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

        public bool Start()
        {
            if (_isRecording) return true;

            _heldKeys.Clear();
            _rawEvents.Clear();
            _sw.Reset();
            _sw.Start();

            _proc = HookCallback;
            using (Process curProcess = Process.GetCurrentProcess())
            using (ProcessModule curModule = curProcess.MainModule)
            {
                IntPtr hMod = NativeInput.GetModuleHandle(curModule.ModuleName);
                _hookId = NativeInput.SetWindowsHookEx(NativeInput.WH_KEYBOARD_LL, _proc, hMod, 0);
            }

            _isRecording = _hookId != IntPtr.Zero;
            return _isRecording;
        }

        public List<MacroStep> Stop(bool keepRealDelays, int defaultDelayMs, int defaultHoldMs)
        {
            if (!_isRecording)
            {
                return new List<MacroStep>();
            }

            _isRecording = false;
            _sw.Stop();
            Unhook();

            var snapshot = new List<RecordedRawEvent>(_rawEvents);
            _rawEvents.Clear();
            _heldKeys.Clear();

            return BuildStepsFromRawEvents(snapshot, keepRealDelays, defaultDelayMs, defaultHoldMs);
        }

        private void Unhook()
        {
            if (_hookId != IntPtr.Zero)
            {
                NativeInput.UnhookWindowsHookEx(_hookId);
                _hookId = IntPtr.Zero;
            }
        }

        private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && _isRecording)
            {
                int msg = wParam.ToInt32();
                bool isDown = (msg == NativeInput.WM_KEYDOWN || msg == NativeInput.WM_SYSKEYDOWN);
                bool isUp = (msg == NativeInput.WM_KEYUP || msg == NativeInput.WM_SYSKEYUP);

                if (isDown || isUp)
                {
                    var data = (NativeInput.KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(NativeInput.KBDLLHOOKSTRUCT));
                    // Ignore injected software inputs and standalone control hotkeys
                    if ((data.flags & NativeInput.LLKHF_INJECTED) == 0 && !_ignoredSingleVks.Contains(data.vkCode))
                    {
                        ushort vk = KeyCatalog.NormalizeVk((ushort)data.vkCode);
                        long nowMs = _sw.ElapsedMilliseconds;

                        if (isDown)
                        {
                            // Filter keyboard auto-repeat when a key is held down
                            if (_heldKeys.Add(vk))
                            {
                                _rawEvents.Add(new RecordedRawEvent { Vk = vk, IsKeyDown = true, ElapsedMs = nowMs });
                                RaiseLog("↓ " + KeyCatalog.GetDisplayName(vk));
                            }
                        }
                        else if (isUp)
                        {
                            if (_heldKeys.Remove(vk))
                            {
                                _rawEvents.Add(new RecordedRawEvent { Vk = vk, IsKeyDown = false, ElapsedMs = nowMs });
                                RaiseLog("↑ " + KeyCatalog.GetDisplayName(vk));
                            }
                        }
                    }
                }
            }
            return NativeInput.CallNextHookEx(_hookId, nCode, wParam, lParam);
        }

        private void RaiseLog(string msg)
        {
            var handler = LiveEventLogged;
            if (handler != null)
            {
                handler(msg);
            }
        }

        /// <summary>
        /// Converts raw timestamped key-down/key-up events into readable MacroSteps.
        /// Merges modifier+key chords (e.g. Ctrl+C) and genuinely simultaneous presses (within 20ms),
        /// while preserving fast rollover typing (e.g. rapid 1 -> 2 -> 3) as separate sequential steps.
        /// </summary>
        public static List<MacroStep> BuildStepsFromRawEvents(
            IList<RecordedRawEvent> events,
            bool keepRealDelays,
            int defaultDelayMs,
            int defaultHoldMs)
        {
            var steps = new List<MacroStep>();
            if (events == null || events.Count == 0)
            {
                return steps;
            }

            // First pair every KeyDown with its matching KeyUp to get clean key press spans
            var pendingDowns = new Dictionary<ushort, List<RecordedSpan>>();
            var activeModifiers = new HashSet<ushort>();
            var spans = new List<RecordedSpan>();

            for (int i = 0; i < events.Count; i++)
            {
                var ev = events[i];
                ushort vk = KeyCatalog.NormalizeVk(ev.Vk);
                bool isMod = KeyCatalog.IsModifier(vk);

                if (ev.IsKeyDown)
                {
                    if (isMod)
                    {
                        activeModifiers.Add(vk);
                    }

                    var span = new RecordedSpan();
                    span.Vk = vk;
                    span.IsModifier = isMod;
                    span.DownMs = ev.ElapsedMs;
                    span.UpMs = -1;
                    span.HeldModifiersAtDown = new List<ushort>(activeModifiers);
                    spans.Add(span);

                    List<RecordedSpan> q;
                    if (!pendingDowns.TryGetValue(vk, out q))
                    {
                        q = new List<RecordedSpan>();
                        pendingDowns[vk] = q;
                    }
                    q.Add(span);
                }
                else
                {
                    if (isMod)
                    {
                        activeModifiers.Remove(vk);
                    }

                    List<RecordedSpan> q;
                    if (pendingDowns.TryGetValue(vk, out q) && q.Count > 0)
                    {
                        q[0].UpMs = ev.ElapsedMs;
                        q.RemoveAt(0);
                    }
                }
            }

            long lastEventMs = events[events.Count - 1].ElapsedMs;
            for (int i = 0; i < spans.Count; i++)
            {
                if (spans[i].UpMs < spans[i].DownMs)
                {
                    spans[i].UpMs = spans[i].DownMs + Math.Max(20, defaultHoldMs);
                    if (spans[i].UpMs > lastEventMs) spans[i].UpMs = Math.Max(spans[i].DownMs + 20, lastEventMs);
                }
            }

            // Mark modifiers that were used as part of a modifier+key chord so bare modifiers aren't emitted separately
            var consumedModifiers = new HashSet<RecordedSpan>();
            var actions = new List<RecordedAction>();

            for (int i = 0; i < spans.Count; i++)
            {
                var s = spans[i];
                if (s.IsModifier) continue;

                // Find modifiers active when this non-modifier key was pressed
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

                // Merge with immediately following non-modifier key ONLY if pressed almost simultaneously (<= 20ms)
                long endMs = s.UpMs;
                while (i + 1 < spans.Count && !spans[i + 1].IsModifier && (spans[i + 1].DownMs - s.DownMs) <= 20)
                {
                    i++;
                    chordKeys.Add(spans[i].Vk);
                    if (spans[i].UpMs > endMs) endMs = spans[i].UpMs;
                }

                var act = new RecordedAction();
                act.Keys = KeyCatalog.SortChordKeys(chordKeys);
                act.StartMs = s.DownMs;
                act.EndMs = endMs;
                act.HoldMs = ClampHoldMs(endMs - s.DownMs, defaultHoldMs);
                actions.Add(act);
            }

            // Include standalone modifier taps (e.g. pressing Shift alone to dodge/sprint in games)
            for (int i = 0; i < spans.Count; i++)
            {
                var s = spans[i];
                if (s.IsModifier && !consumedModifiers.Contains(s))
                {
                    var act = new RecordedAction();
                    act.Keys = new List<ushort> { s.Vk };
                    act.StartMs = s.DownMs;
                    act.EndMs = s.UpMs;
                    act.HoldMs = ClampHoldMs(s.UpMs - s.DownMs, defaultHoldMs);
                    actions.Add(act);
                }
            }

            actions.Sort(delegate(RecordedAction a, RecordedAction b)
            {
                return a.StartMs.CompareTo(b.StartMs);
            });

            long prevAnchorMs = -1;
            for (int i = 0; i < actions.Count; i++)
            {
                var act = actions[i];
                if (i > 0)
                {
                    // For normal non-overlapping press, use gap from previous release; for rollover overlap, use start-to-start interval
                    long gap = act.StartMs - actions[i - 1].EndMs;
                    if (gap < 0)
                    {
                        gap = act.StartMs - prevAnchorMs;
                    }
                    AppendDelayIfNeeded(steps, 0, Math.Max(0, gap), keepRealDelays, defaultDelayMs);
                }
                steps.Add(MacroStep.CreateKeyPress(act.Keys, act.HoldMs, "录制"));
                prevAnchorMs = act.StartMs;
            }

            return steps;
        }

        private sealed class RecordedSpan
        {
            public ushort Vk;
            public bool IsModifier;
            public long DownMs;
            public long UpMs;
            public List<ushort> HeldModifiersAtDown;
        }

        private sealed class RecordedAction
        {
            public List<ushort> Keys;
            public long StartMs;
            public long EndMs;
            public int HoldMs;
        }

        private static int ClampHoldMs(long diff, int defaultHoldMs)
        {
            if (diff <= 0) return Math.Max(20, defaultHoldMs);
            if (diff < 20) return 20;
            if (diff > 5000) return 5000;
            return (int)diff;
        }

        private static void AppendDelayIfNeeded(List<MacroStep> steps, long prevEndMs, long curStartMs, bool keepRealDelays, int defaultDelayMs)
        {
            if (steps.Count == 0) return;

            int delay;
            if (keepRealDelays && prevEndMs >= 0 && curStartMs >= prevEndMs)
            {
                long raw = curStartMs - prevEndMs;
                if (raw < 10) return; // Ignore tiny sub-10ms noise
                delay = (int)Math.Min(raw, 600000);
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
            Unhook();
        }
    }
}
