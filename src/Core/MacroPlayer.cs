using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using KeyFlow.Models;

namespace KeyFlow.Core
{
    public enum PlayerStopReason
    {
        Manual,
        RepeatCompleted,
        TimerExpired,
        Error
    }

    public sealed class MacroPlayer
    {
        private readonly object _keyLock = new object();
        private readonly List<ushort> _pressedKeys = new List<ushort>();
        private CancellationTokenSource _cts;
        private bool _useScanCode = true;

        public bool IsRunning { get; private set; }
        public int CompletedLoops { get; private set; }
        public int CurrentStepIndex { get; private set; }
        public DateTime NextLoopAtUtc { get; private set; }
        public DateTime StopAtUtc { get; private set; }
        public bool HasStopTimer { get; private set; }

        public event Action<int> StepExecuting;
        public event Action<int> LoopCompleted;
        public event Action<PlayerStopReason, string> PlaybackStopped;

        public void Start(MacroProfile profile, bool enableStopTimer, double stopTimerMinutes)
        {
            if (IsRunning) return;
            if (profile == null || profile.Steps == null || profile.Steps.Count == 0)
            {
                throw new InvalidOperationException("当前流程为空，请先添加至少一个按键步骤。");
            }

            int totalStepMs = profile.EstimateDurationMs();
            if (profile.LoopIntervalMs <= totalStepMs)
            {
                throw new InvalidOperationException(
                    string.Format("每轮间隔 ({0} ms) 必须大于总流程耗时 ({1} ms)。", profile.LoopIntervalMs, totalStepMs));
            }

            var snapshot = profile.Clone(profile.Name);
            _useScanCode = snapshot.UseScanCode;
            var localCts = new CancellationTokenSource();
            _cts = localCts;
            IsRunning = true;
            CompletedLoops = 0;
            CurrentStepIndex = -1;
            HasStopTimer = enableStopTimer;
            StopAtUtc = enableStopTimer ? DateTime.UtcNow.AddMinutes(stopTimerMinutes) : DateTime.MaxValue;
            NextLoopAtUtc = DateTime.UtcNow;

            PowerManager.PreventSystemSleep();
            RunLoopAsync(snapshot, enableStopTimer, localCts);
        }

        public void Stop(bool resetCount)
        {
            var cts = _cts;
            _cts = null;
            if (cts != null)
            {
                try
                {
                    cts.Cancel();
                }
                catch (ObjectDisposedException)
                {
                    // Already disposed by RunLoopAsync finally
                }
            }
            ReleaseAllPressedKeys();
            if (resetCount)
            {
                CompletedLoops = 0;
            }
        }

        private async void RunLoopAsync(MacroProfile profile, bool hasStopTimer, CancellationTokenSource localCts)
        {
            CancellationToken ct = localCts.Token;
            PlayerStopReason reason = PlayerStopReason.Manual;
            string errorMsg = string.Empty;
            bool timerBoosted = false;

            try
            {
                NativeInput.timeBeginPeriod(1);
                timerBoosted = true;

                if (!profile.RunImmediately && profile.LoopIntervalMs > 0)
                {
                    NextLoopAtUtc = DateTime.UtcNow.AddMilliseconds(profile.LoopIntervalMs);
                    bool expired = await WaitPreciseAsync(profile.LoopIntervalMs, hasStopTimer, ct);
                    if (expired)
                    {
                        reason = PlayerStopReason.TimerExpired;
                        return;
                    }
                }

                while (!ct.IsCancellationRequested)
                {
                    if (hasStopTimer && DateTime.UtcNow >= StopAtUtc)
                    {
                        reason = PlayerStopReason.TimerExpired;
                        break;
                    }

                    var loopSw = Stopwatch.StartNew();
                    NextLoopAtUtc = DateTime.UtcNow.AddMilliseconds(Math.Max(0, profile.LoopIntervalMs));

                    for (int i = 0; i < profile.Steps.Count; i++)
                    {
                        ct.ThrowIfCancellationRequested();
                        if (hasStopTimer && DateTime.UtcNow >= StopAtUtc)
                        {
                            reason = PlayerStopReason.TimerExpired;
                            break;
                        }

                        CurrentStepIndex = i;
                        RaiseStepExecuting(i);

                        bool expiredDuringStep = await ExecuteStepAsync(profile.Steps[i], profile.UseScanCode, hasStopTimer, ct);
                        if (expiredDuringStep)
                        {
                            reason = PlayerStopReason.TimerExpired;
                            break;
                        }
                    }

                    if (reason == PlayerStopReason.TimerExpired)
                    {
                        break;
                    }

                    CompletedLoops++;
                    RaiseLoopCompleted(CompletedLoops);

                    if (profile.RepeatCount > 0 && CompletedLoops >= profile.RepeatCount)
                    {
                        reason = PlayerStopReason.RepeatCompleted;
                        break;
                    }

                    int elapsedMs = (int)loopSw.ElapsedMilliseconds;
                    int remainWaitMs = profile.LoopIntervalMs - elapsedMs;
                    if (remainWaitMs > 0)
                    {
                        NextLoopAtUtc = DateTime.UtcNow.AddMilliseconds(remainWaitMs);
                        bool expired = await WaitPreciseAsync(remainWaitMs, hasStopTimer, ct);
                        if (expired)
                        {
                            reason = PlayerStopReason.TimerExpired;
                            break;
                        }
                    }
                }
            }
            catch (OperationCanceledException)
            {
                reason = PlayerStopReason.Manual;
            }
            catch (Exception ex)
            {
                reason = PlayerStopReason.Error;
                errorMsg = ex.Message;
            }
            finally
            {
                ReleaseAllPressedKeys();
                if (timerBoosted)
                {
                    NativeInput.timeEndPeriod(1);
                }
                PowerManager.RestoreNormalSleep();
                IsRunning = false;
                CurrentStepIndex = -1;
                if (ReferenceEquals(_cts, localCts))
                {
                    _cts = null;
                }
                try
                {
                    localCts.Dispose();
                }
                catch (ObjectDisposedException)
                {
                }
                RaiseStopped(reason, errorMsg);
            }
        }

        private async Task<bool> ExecuteStepAsync(MacroStep step, bool useScanCode, bool hasStopTimer, CancellationToken ct)
        {
            if (step == null) return false;

            if (step.Kind == MacroStepKind.Delay)
            {
                return await WaitPreciseAsync(Math.Max(1, step.DelayMs), hasStopTimer, ct);
            }

            if (step.Kind == MacroStepKind.MouseClick)
            {
                string btn = string.IsNullOrEmpty(step.MouseButton) ? MouseButtonKind.Left : step.MouseButton;
                bool mouseDown = false;
                try
                {
                    NativeInput.SendMouseButton(btn, false);
                    mouseDown = true;
                    await PreciseDelayCoreAsync(Math.Max(10, step.HoldMs), ct);
                }
                finally
                {
                    if (mouseDown)
                    {
                        NativeInput.SendMouseButton(btn, true);
                    }
                }
                return false;
            }

            var keys = KeyCatalog.SortChordKeys(step.Keys ?? new List<ushort>());
            if (keys.Count == 0) return false;

            if (step.Kind == MacroStepKind.KeyDown)
            {
                for (int i = 0; i < keys.Count; i++)
                {
                    PressKeyTracked(keys[i], useScanCode);
                }
                return false;
            }

            if (step.Kind == MacroStepKind.KeyUp)
            {
                for (int i = keys.Count - 1; i >= 0; i--)
                {
                    ReleaseKeyTracked(keys[i], useScanCode);
                }
                return false;
            }

            // Default: KeyPress (supports single key and multi-key chords like Ctrl+C)
            var pressedThisStep = new List<ushort>();
            try
            {
                for (int i = 0; i < keys.Count; i++)
                {
                    PressKeyTracked(keys[i], useScanCode);
                    pressedThisStep.Add(keys[i]);
                    // Tiny settle delay after modifiers so target apps register Ctrl/Shift/Alt before main key
                    if (keys.Count > 1 && KeyCatalog.IsModifier(keys[i]) && i < keys.Count - 1)
                    {
                        await PreciseDelayCoreAsync(8, ct);
                    }
                }

                int holdMs = Math.Max(10, step.HoldMs);
                await PreciseDelayCoreAsync(holdMs, ct);
            }
            finally
            {
                // Release in reverse order (main key first, modifiers last)
                for (int i = pressedThisStep.Count - 1; i >= 0; i--)
                {
                    ReleaseKeyTracked(pressedThisStep[i], useScanCode);
                }
            }

            return false;
        }

        private async Task<bool> WaitPreciseAsync(int delayMs, bool hasStopTimer, CancellationToken ct)
        {
            if (delayMs <= 0) return false;

            int actualMs = delayMs;
            bool stopsAtEnd = false;
            if (hasStopTimer)
            {
                double remMs = (StopAtUtc - DateTime.UtcNow).TotalMilliseconds;
                if (remMs <= 0) return true;
                if (remMs <= actualMs)
                {
                    actualMs = Math.Max(1, (int)Math.Ceiling(remMs));
                    stopsAtEnd = true;
                }
            }

            await PreciseDelayCoreAsync(actualMs, ct);
            return stopsAtEnd;
        }

        private static async Task PreciseDelayCoreAsync(int delayMs, CancellationToken ct)
        {
            if (delayMs <= 0) return;

            var sw = Stopwatch.StartNew();
            if (delayMs > 25)
            {
                await Task.Delay(delayMs - 10, ct);
            }

            while (sw.ElapsedMilliseconds < delayMs)
            {
                ct.ThrowIfCancellationRequested();
                long remain = delayMs - sw.ElapsedMilliseconds;
                if (remain > 4)
                {
                    await Task.Delay(1, ct);
                }
                else
                {
                    Thread.SpinWait(64);
                }
            }
        }

        private void PressKeyTracked(ushort vk, bool useScanCode)
        {
            NativeInput.SendKey(vk, false, useScanCode);
            lock (_keyLock)
            {
                if (!_pressedKeys.Contains(vk))
                {
                    _pressedKeys.Add(vk);
                }
            }
        }

        private void ReleaseKeyTracked(ushort vk, bool useScanCode)
        {
            NativeInput.SendKey(vk, true, useScanCode);
            lock (_keyLock)
            {
                _pressedKeys.Remove(vk);
            }
        }

        public void ReleaseAllPressedKeys()
        {
            ushort[] toRelease;
            lock (_keyLock)
            {
                toRelease = _pressedKeys.ToArray();
                _pressedKeys.Clear();
            }

            for (int i = toRelease.Length - 1; i >= 0; i--)
            {
                NativeInput.SendKey(toRelease[i], true, _useScanCode);
            }
        }

        private void RaiseStepExecuting(int idx)
        {
            var h = StepExecuting;
            if (h != null) h(idx);
        }

        private void RaiseLoopCompleted(int count)
        {
            var h = LoopCompleted;
            if (h != null) h(count);
        }

        private void RaiseStopped(PlayerStopReason reason, string msg)
        {
            var h = PlaybackStopped;
            if (h != null) h(reason, msg);
        }
    }
}
