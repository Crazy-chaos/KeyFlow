using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using KeyFlow.Models;

namespace KeyFlow.Core
{
    public sealed class MouseClickerEngine
    {
        private readonly object _stateLock = new object();
        private CancellationTokenSource _cts;
        private string _heldButton;

        public bool IsRunning { get; private set; }
        public long ClickCount { get; private set; }
        public DateTime StopAtUtc { get; private set; }
        public bool HasStopTimer { get; private set; }

        public event Action<long> ClickCountChanged;
        public event Action<PlayerStopReason, string> ClickerStopped;

        public void Start(MouseClickerConfig config)
        {
            if (IsRunning) return;
            if (config == null) throw new ArgumentNullException("config");

            var snap = config.Clone();
            if (snap.IntervalMs < 5) snap.IntervalMs = 5;
            if (snap.HoldMs < 5) snap.HoldMs = 5;
            if (snap.HoldMs >= snap.IntervalMs) snap.HoldMs = Math.Max(5, snap.IntervalMs / 2);

            var localCts = new CancellationTokenSource();
            _cts = localCts;
            IsRunning = true;
            ClickCount = 0;
            HasStopTimer = snap.EnableStopTimer;
            StopAtUtc = snap.EnableStopTimer ? DateTime.UtcNow.AddMinutes(snap.StopTimerMinutes) : DateTime.MaxValue;

            PowerManager.PreventSystemSleep();
            RunAsync(snap, localCts);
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
                }
            }
            ReleaseHeldButton();
            if (resetCount)
            {
                ClickCount = 0;
            }
        }

        private async void RunAsync(MouseClickerConfig cfg, CancellationTokenSource localCts)
        {
            CancellationToken ct = localCts.Token;
            PlayerStopReason reason = PlayerStopReason.Manual;
            string errorMsg = string.Empty;
            bool timerBoosted = false;
            var rng = new Random();

            try
            {
                NativeInput.timeBeginPeriod(1);
                timerBoosted = true;

                while (!ct.IsCancellationRequested)
                {
                    if (cfg.EnableStopTimer && DateTime.UtcNow >= StopAtUtc)
                    {
                        reason = PlayerStopReason.TimerExpired;
                        break;
                    }

                    var sw = Stopwatch.StartNew();

                    if (cfg.UseFixedPosition)
                    {
                        NativeInput.SetCursorPos(cfg.FixedX, cfg.FixedY);
                    }

                    await SingleClickAsync(cfg.Button, cfg.HoldMs, ct);
                    if (cfg.DoubleClick && !ct.IsCancellationRequested)
                    {
                        await PreciseDelayAsync(35, ct);
                        if (cfg.UseFixedPosition)
                        {
                            NativeInput.SetCursorPos(cfg.FixedX, cfg.FixedY);
                        }
                        await SingleClickAsync(cfg.Button, cfg.HoldMs, ct);
                    }

                    ClickCount++;
                    RaiseClickCount(ClickCount);

                    if (cfg.MaxClicks > 0 && ClickCount >= cfg.MaxClicks)
                    {
                        reason = PlayerStopReason.RepeatCompleted;
                        break;
                    }

                    int targetInterval = cfg.IntervalMs;
                    if (cfg.JitterMs > 0)
                    {
                        int delta = rng.Next(-cfg.JitterMs, cfg.JitterMs + 1);
                        targetInterval = Math.Max(5, targetInterval + delta);
                    }

                    int remainWait = targetInterval - (int)sw.ElapsedMilliseconds;
                    if (remainWait > 0)
                    {
                        if (cfg.EnableStopTimer)
                        {
                            double timerRem = (StopAtUtc - DateTime.UtcNow).TotalMilliseconds;
                            if (timerRem <= 0)
                            {
                                reason = PlayerStopReason.TimerExpired;
                                break;
                            }
                            if (timerRem <= remainWait)
                            {
                                await PreciseDelayAsync(Math.Max(1, (int)Math.Ceiling(timerRem)), ct);
                                reason = PlayerStopReason.TimerExpired;
                                break;
                            }
                        }

                        await PreciseDelayAsync(remainWait, ct);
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
                ReleaseHeldButton();
                if (timerBoosted)
                {
                    NativeInput.timeEndPeriod(1);
                }
                PowerManager.RestoreNormalSleep();
                IsRunning = false;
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

        private async Task SingleClickAsync(string button, int holdMs, CancellationToken ct)
        {
            try
            {
                lock (_stateLock)
                {
                    _heldButton = button;
                }
                NativeInput.SendMouseButton(button, false);
                await PreciseDelayAsync(holdMs, ct);
            }
            finally
            {
                ReleaseHeldButton();
            }
        }

        private void ReleaseHeldButton()
        {
            string btn;
            lock (_stateLock)
            {
                btn = _heldButton;
                _heldButton = null;
            }
            if (!string.IsNullOrEmpty(btn))
            {
                NativeInput.SendMouseButton(btn, true);
            }
        }

        private static async Task PreciseDelayAsync(int delayMs, CancellationToken ct)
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
                long rem = delayMs - sw.ElapsedMilliseconds;
                if (rem > 4)
                {
                    await Task.Delay(1, ct);
                }
                else
                {
                    Thread.SpinWait(64);
                }
            }
        }

        private void RaiseClickCount(long count)
        {
            var h = ClickCountChanged;
            if (h != null) h(count);
        }

        private void RaiseStopped(PlayerStopReason reason, string err)
        {
            var h = ClickerStopped;
            if (h != null) h(reason, err);
        }
    }
}
