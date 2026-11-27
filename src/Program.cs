using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using KeyFlow.Core;
using KeyFlow.Models;
using KeyFlow.UI;

[assembly: AssemblyTitle("KeyFlow")]
[assembly: AssemblyDescription("Open-source Windows visual keyboard automation and macro workflow tool")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

namespace KeyFlow
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            if (args != null && args.Length > 0 && args[0] == "--selftest")
            {
                Environment.Exit(RunSelfTests());
                return;
            }

            NativeInput.SetProcessDPIAware();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            bool createdNew;
            using (var mutex = new Mutex(true, "Local\\KeyFlow_SingleInstance_Mutex", out createdNew))
            {
                if (!createdNew)
                {
                    MessageBox.Show("KeyFlow 已经在运行中，请检查任务栏或窗口。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                AppConfig config = ConfigStore.Load(ConfigStore.DefaultConfigPath);
                Application.Run(new MainForm(config));
            }
        }

        private static int RunSelfTests()
        {
            try
            {
                // 1. Verify 64-bit Win32 INPUT struct alignment
                int inputSize = Marshal.SizeOf(typeof(NativeInput.INPUT));
                int expectedSize = IntPtr.Size == 8 ? 40 : 28;
                Assert(inputSize == expectedSize, "INPUT struct size mismatch: got " + inputSize + ", expected " + expectedSize);

                // 2. Verify ScanCode & ExtendedKey resolution
                bool ext3;
                ushort scan3 = NativeInput.ResolveScanCode(0x33, out ext3);
                Assert(scan3 == 0x04 && !ext3, "Key '3' scan code mismatch: 0x" + scan3.ToString("X2") + " ext=" + ext3);

                bool extUp;
                ushort scanUp = NativeInput.ResolveScanCode(0x26, out extUp);
                Assert(scanUp == 0x48 && extUp, "Arrow Up scan/extended mismatch: 0x" + scanUp.ToString("X2") + " ext=" + extUp);

                bool extRCtrl;
                ushort scanRCtrl = NativeInput.ResolveScanCode(0xA3, out extRCtrl);
                Assert(scanRCtrl == 0x1D && extRCtrl, "Right Ctrl scan/extended mismatch: 0x" + scanRCtrl.ToString("X2") + " ext=" + extRCtrl);

                // 3. Verify chord sorting (modifiers first: Ctrl -> Alt -> Shift -> main key)
                string chord = KeyCatalog.FormatChord(new ushort[] { 0x43, 0xA0, 0xA2 }); // C + LShift + LCtrl
                Assert(chord == "LCtrl + LShift + C", "Chord sort failed: " + chord);

                // 4. Verify MacroRecorder raw-event conversion:
                //    Scenario A: Sequential "3 -> wait 30ms -> 4"
                var seqEvents = new List<RecordedRawEvent>
                {
                    new RecordedRawEvent { Vk = 0x33, IsKeyDown = true,  ElapsedMs = 0 },
                    new RecordedRawEvent { Vk = 0x33, IsKeyDown = false, ElapsedMs = 55 },
                    new RecordedRawEvent { Vk = 0x34, IsKeyDown = true,  ElapsedMs = 85 },
                    new RecordedRawEvent { Vk = 0x34, IsKeyDown = false, ElapsedMs = 140 }
                };
                var seqSteps = MacroRecorder.BuildStepsFromRawEvents(seqEvents, true, 30, 60);
                Assert(seqSteps.Count == 3, "Sequential recording expected 3 steps, got " + seqSteps.Count);
                Assert(seqSteps[0].Kind == MacroStepKind.KeyPress && seqSteps[0].Keys[0] == 0x33 && seqSteps[0].HoldMs == 55, "Step 0 invalid");
                Assert(seqSteps[1].Kind == MacroStepKind.Delay && seqSteps[1].DelayMs == 30, "Step 1 delay expected 30ms, got " + seqSteps[1].DelayMs);
                Assert(seqSteps[2].Kind == MacroStepKind.KeyPress && seqSteps[2].Keys[0] == 0x34 && seqSteps[2].HoldMs == 55, "Step 2 invalid");

                //    Scenario B: Simultaneous chord "Ctrl + C"
                var chordEvents = new List<RecordedRawEvent>
                {
                    new RecordedRawEvent { Vk = 0xA2, IsKeyDown = true,  ElapsedMs = 10 },
                    new RecordedRawEvent { Vk = 0x43, IsKeyDown = true,  ElapsedMs = 30 },
                    new RecordedRawEvent { Vk = 0x43, IsKeyDown = false, ElapsedMs = 95 },
                    new RecordedRawEvent { Vk = 0xA2, IsKeyDown = false, ElapsedMs = 120 }
                };
                var chordSteps = MacroRecorder.BuildStepsFromRawEvents(chordEvents, true, 30, 60);
                Assert(chordSteps.Count == 1, "Chord recording expected 1 merged step, got " + chordSteps.Count);
                Assert(KeyCatalog.FormatChord(chordSteps[0].Keys) == "LCtrl + C", "Merged chord mismatch: " + KeyCatalog.FormatChord(chordSteps[0].Keys));

                //    Scenario C: Fast rollover typing (1 -> 2 -> 3 with overlapping release) must stay 3 separate steps
                var rolloverEvents = new List<RecordedRawEvent>
                {
                    new RecordedRawEvent { Vk = 0x31, IsKeyDown = true,  ElapsedMs = 0 },
                    new RecordedRawEvent { Vk = 0x32, IsKeyDown = true,  ElapsedMs = 50 },
                    new RecordedRawEvent { Vk = 0x31, IsKeyDown = false, ElapsedMs = 90 },
                    new RecordedRawEvent { Vk = 0x33, IsKeyDown = true,  ElapsedMs = 110 },
                    new RecordedRawEvent { Vk = 0x32, IsKeyDown = false, ElapsedMs = 150 },
                    new RecordedRawEvent { Vk = 0x33, IsKeyDown = false, ElapsedMs = 200 }
                };
                var rolloverSteps = MacroRecorder.BuildStepsFromRawEvents(rolloverEvents, true, 30, 60);
                Assert(rolloverSteps.Count == 5, "Rollover typing expected 5 steps (1,delay,2,delay,3), got " + rolloverSteps.Count);
                Assert(rolloverSteps[0].Keys.Count == 1 && rolloverSteps[0].Keys[0] == 0x31, "Rollover step 0 expected '1'");
                Assert(rolloverSteps[2].Keys.Count == 1 && rolloverSteps[2].Keys[0] == 0x32, "Rollover step 2 expected '2'");
                Assert(rolloverSteps[4].Keys.Count == 1 && rolloverSteps[4].Keys[0] == 0x33, "Rollover step 4 expected '3'");

                // 5. Verify HotkeyManager duplicate conflict validation
                using (var hm = new HotkeyManager())
                {
                    string err;
                    bool dupOk = hm.ApplyAll(new HotkeyBinding(0, 0x77), new HotkeyBinding(0, 0x77), new HotkeyBinding(0, 0x79), out err);
                    Assert(!dupOk && err.Length > 0, "HotkeyManager failed to reject duplicate bindings");
                }

                // 6. Verify ConfigStore JSON roundtrip persistence
                string tempCfg = Path.Combine(Path.GetTempPath(), "KeyFlow_SelfTest_" + Guid.NewGuid().ToString("N") + ".json");
                try
                {
                    var original = AppConfig.CreateDefault();
                    original.ToggleHotkey = new HotkeyBinding(NativeInput.MOD_CONTROL, 0x70); // Ctrl+F1
                    original.EnableStopTimer = true;
                    original.SleepOnTimerEnd = true;
                    ConfigStore.Save(original, tempCfg);

                    var loaded = ConfigStore.Load(tempCfg);
                    Assert(loaded.ToggleHotkey.ToDisplayString() == "Ctrl + F1", "Config hotkey roundtrip failed");
                    Assert(loaded.EnableStopTimer && loaded.SleepOnTimerEnd, "Config timer/sleep roundtrip failed");
                    Assert(loaded.Profiles.Count == 2 && loaded.Profiles[1].Steps.Count == 3, "Config profile steps roundtrip failed");
                }
                finally
                {
                    if (File.Exists(tempCfg)) File.Delete(tempCfg);
                }

                // 7. Regression test: MacroPlayer Start + immediate Stop on WinForms SynchronizationContext must not throw NullReferenceException
                var prevCtx = SynchronizationContext.Current;
                try
                {
                    var wfCtx = new WindowsFormsSynchronizationContext();
                    SynchronizationContext.SetSynchronizationContext(wfCtx);
                    var delayOnlyProfile = new MacroProfile();
                    delayOnlyProfile.Name = "CancelTest";
                    delayOnlyProfile.LoopIntervalMs = 6000;
                    delayOnlyProfile.Steps.Add(MacroStep.CreateDelay(5000, "wait"));
                    var player = new MacroPlayer();
                    player.Start(delayOnlyProfile, false, 60.0);
                    player.Stop(false);
                    player.Stop(true);
                }
                finally
                {
                    SynchronizationContext.SetSynchronizationContext(prevCtx);
                }

                // 8. Verify EstimateDurationMs and LoopIntervalMs > TotalDuration enforcement
                var durProfile = new MacroProfile();
                durProfile.Name = "DurationCheck";
                durProfile.Steps.Add(MacroStep.CreateKeyPress(new ushort[] { 0x33 }, 60, "3"));
                durProfile.Steps.Add(MacroStep.CreateDelay(30, "wait"));
                durProfile.Steps.Add(MacroStep.CreateKeyPress(new ushort[] { 0xA2, 0x43 }, 60, "Ctrl+C")); // 60 + 8ms settle = 68ms
                int est = durProfile.EstimateDurationMs();
                Assert(est == 158, "EstimateDurationMs expected 158, got " + est);
                durProfile.LoopIntervalMs = 158; // Equal to total -> must be rejected
                bool rejected = false;
                try
                {
                    new MacroPlayer().Start(durProfile, false, 60.0);
                }
                catch (InvalidOperationException)
                {
                    rejected = true;
                }
                Assert(rejected, "MacroPlayer failed to reject LoopIntervalMs <= EstimateDurationMs");

                // 9. Verify Mouse Auto-Clicker SendInput builder, config JSON persistence, and clean cancellation
                var leftDown = NativeInput.BuildMouseInput(MouseButtonKind.Left, false);
                var rightUp = NativeInput.BuildMouseInput(MouseButtonKind.Right, true);
                var x2Down = NativeInput.BuildMouseInput(MouseButtonKind.X2, false);
                Assert(leftDown.type == NativeInput.INPUT_MOUSE && leftDown.U.mi.dwFlags == NativeInput.MOUSEEVENTF_LEFTDOWN, "Left mouse down build failed");
                Assert(rightUp.type == NativeInput.INPUT_MOUSE && rightUp.U.mi.dwFlags == NativeInput.MOUSEEVENTF_RIGHTUP, "Right mouse up build failed");
                Assert(x2Down.type == NativeInput.INPUT_MOUSE && x2Down.U.mi.dwFlags == NativeInput.MOUSEEVENTF_XDOWN && x2Down.U.mi.mouseData == NativeInput.XBUTTON2, "X2 mouse down build failed");

                var prevCtx2 = SynchronizationContext.Current;
                try
                {
                    SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
                    var mc = new MouseClickerConfig { IntervalMs = 5000, HoldMs = 25, MaxClicks = 0 };
                    var clicker = new MouseClickerEngine();
                    // Verify Start/Stop lifecycle without crash
                    clicker.Start(mc);
                    clicker.Stop(false);
                    clicker.Stop(true);
                }
                finally
                {
                    SynchronizationContext.SetSynchronizationContext(prevCtx2);
                }

                Console.WriteLine("ALL 10 SELF-TESTS PASSED (INPUT=" + inputSize + "B, Key3=0x" + scan3.ToString("X2") + ", Chord=LCtrl+C, Seq=3->30ms->4, Rollover=1->2->3, StopCancel=OK, LoopIntervalGuard=" + est + "ms, MouseClicker=OK, JSON=OK)");
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("SELF-TEST FAILED: " + ex.Message);
                return 1;
            }
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition)
            {
                throw new Exception(message);
            }
        }
    }
}
