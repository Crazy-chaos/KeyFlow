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
[assembly: AssemblyDescription("Open-source Windows unified visual keyboard macro, mouse auto-clicker & workflow automation tool")]
[assembly: AssemblyVersion("1.1.1.0")]
[assembly: AssemblyFileVersion("1.1.1.0")]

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
                Assert(scan3 == 0x04 && !ext3, "Key '3' scan code mismatch");

                bool extUp;
                ushort scanUp = NativeInput.ResolveScanCode(0x26, out extUp);
                Assert(scanUp == 0x48 && extUp, "Arrow Up scan/extended mismatch");

                bool extRCtrl;
                ushort scanRCtrl = NativeInput.ResolveScanCode(0xA3, out extRCtrl);
                Assert(scanRCtrl == 0x1D && extRCtrl, "Right Ctrl scan/extended mismatch");

                // 3. Verify chord sorting (modifiers first: Ctrl -> Alt -> Shift -> main key)
                string chord = KeyCatalog.FormatChord(new ushort[] { 0x43, 0xA0, 0xA2 });
                Assert(chord == "LCtrl + LShift + C", "Chord sort failed: " + chord);

                // 4. Verify MacroRecorder keyboard sequential "3 -> wait 30ms -> 4"
                var seqEvents = new List<RecordedRawEvent>
                {
                    new RecordedRawEvent { EventKind = RecordedEventKind.KeyDown, Vk = 0x33, ElapsedMs = 0 },
                    new RecordedRawEvent { EventKind = RecordedEventKind.KeyUp,   Vk = 0x33, ElapsedMs = 55 },
                    new RecordedRawEvent { EventKind = RecordedEventKind.KeyDown, Vk = 0x34, ElapsedMs = 85 },
                    new RecordedRawEvent { EventKind = RecordedEventKind.KeyUp,   Vk = 0x34, ElapsedMs = 140 }
                };
                var seqSteps = MacroRecorder.BuildStepsFromRawEvents(seqEvents, new RecordOptions { KeepRealDelays = true }, false, 0, 0);
                Assert(seqSteps.Count == 3, "Sequential recording expected 3 steps, got " + seqSteps.Count);
                Assert(seqSteps[0].Kind == MacroStepKind.KeyPress && seqSteps[0].Keys[0] == 0x33 && seqSteps[0].HoldMs == 55, "Step 0 invalid");
                Assert(seqSteps[1].Kind == MacroStepKind.Delay && seqSteps[1].DelayMs == 30, "Step 1 delay expected 30ms");
                Assert(seqSteps[2].Kind == MacroStepKind.KeyPress && seqSteps[2].Keys[0] == 0x34 && seqSteps[2].HoldMs == 55, "Step 2 invalid");

                // 5. Verify MacroRecorder simultaneous chord "Ctrl + C"
                var chordEvents = new List<RecordedRawEvent>
                {
                    new RecordedRawEvent { EventKind = RecordedEventKind.KeyDown, Vk = 0xA2, ElapsedMs = 10 },
                    new RecordedRawEvent { EventKind = RecordedEventKind.KeyDown, Vk = 0x43, ElapsedMs = 30 },
                    new RecordedRawEvent { EventKind = RecordedEventKind.KeyUp,   Vk = 0x43, ElapsedMs = 95 },
                    new RecordedRawEvent { EventKind = RecordedEventKind.KeyUp,   Vk = 0xA2, ElapsedMs = 120 }
                };
                var chordSteps = MacroRecorder.BuildStepsFromRawEvents(chordEvents, new RecordOptions { KeepRealDelays = true }, false, 0, 0);
                Assert(chordSteps.Count == 1 && KeyCatalog.FormatChord(chordSteps[0].Keys) == "LCtrl + C", "Chord recording failed");

                // 6. Verify MacroRecorder fast rollover typing (1 -> 2 -> 3) stays 3 separate sequential keys
                var rolloverEvents = new List<RecordedRawEvent>
                {
                    new RecordedRawEvent { EventKind = RecordedEventKind.KeyDown, Vk = 0x31, ElapsedMs = 0 },
                    new RecordedRawEvent { EventKind = RecordedEventKind.KeyDown, Vk = 0x32, ElapsedMs = 50 },
                    new RecordedRawEvent { EventKind = RecordedEventKind.KeyUp,   Vk = 0x31, ElapsedMs = 90 },
                    new RecordedRawEvent { EventKind = RecordedEventKind.KeyDown, Vk = 0x33, ElapsedMs = 110 },
                    new RecordedRawEvent { EventKind = RecordedEventKind.KeyUp,   Vk = 0x32, ElapsedMs = 150 },
                    new RecordedRawEvent { EventKind = RecordedEventKind.KeyUp,   Vk = 0x33, ElapsedMs = 200 }
                };
                var rolloverSteps = MacroRecorder.BuildStepsFromRawEvents(rolloverEvents, new RecordOptions { KeepRealDelays = true }, false, 0, 0);
                Assert(rolloverSteps.Count == 5 && rolloverSteps[0].Keys[0] == 0x31 && rolloverSteps[2].Keys[0] == 0x32 && rolloverSteps[4].Keys[0] == 0x33, "Rollover test failed");

                // 7. Verify Unified Keyboard + Mouse Click + Mouse Relative Move Distance recording!
                var mixedEvents = new List<RecordedRawEvent>
                {
                    new RecordedRawEvent { EventKind = RecordedEventKind.KeyDown,   Vk = 0x33, ElapsedMs = 0 },
                    new RecordedRawEvent { EventKind = RecordedEventKind.KeyUp,     Vk = 0x33, ElapsedMs = 50 },
                    new RecordedRawEvent { EventKind = RecordedEventKind.MouseMove, X = 150, Y = 200, ElapsedMs = 80 },
                    new RecordedRawEvent { EventKind = RecordedEventKind.MouseMove, X = 220, Y = 170, ElapsedMs = 120 },
                    new RecordedRawEvent { EventKind = RecordedEventKind.MouseDown, MouseButton = MouseButtonKind.Left, X = 220, Y = 170, ElapsedMs = 150 },
                    new RecordedRawEvent { EventKind = RecordedEventKind.MouseUp,   MouseButton = MouseButtonKind.Left, X = 220, Y = 170, ElapsedMs = 185 },
                    new RecordedRawEvent { EventKind = RecordedEventKind.MouseWheel, WheelDelta = -120, ElapsedMs = 240 }
                };
                var mixedOpt = new RecordOptions
                {
                    RecordKeyboard = true,
                    RecordMouseClicks = true,
                    RecordMouseMove = true,
                    MouseMoveMode = MouseMoveMode.Relative,
                    MinMovePixels = 15,
                    KeepRealDelays = true
                };
                // Initial anchor at (100, 200) -> net move to (220, 170) should coalesce to relative ΔX=+120, ΔY=-30!
                var mixedSteps = MacroRecorder.BuildStepsFromRawEvents(mixedEvents, mixedOpt, true, 100, 200);
                bool foundMove = false;
                bool foundClick = false;
                bool foundWheel = false;
                for (int i = 0; i < mixedSteps.Count; i++)
                {
                    var st = mixedSteps[i];
                    if (st.Kind == MacroStepKind.MouseMove && st.MoveMode == MouseMoveMode.Relative && st.MouseX == 120 && st.MouseY == -30) foundMove = true;
                    if (st.Kind == MacroStepKind.MouseClick && st.MouseButton == MouseButtonKind.Left && st.HoldMs == 35) foundClick = true;
                    if (st.Kind == MacroStepKind.MouseWheel && st.WheelDelta == -120) foundWheel = true;
                }
                Assert(foundMove && foundClick && foundWheel, "Unified keyboard+mouse+relative-move recording failed");

                // 8. Verify disabling RecordMouseMove ignores MouseMove events cleanly
                var noMoveOpt = new RecordOptions { RecordKeyboard = true, RecordMouseClicks = true, RecordMouseMove = false, KeepRealDelays = true };
                var noMoveSteps = MacroRecorder.BuildStepsFromRawEvents(mixedEvents, noMoveOpt, true, 100, 200);
                for (int i = 0; i < noMoveSteps.Count; i++)
                {
                    Assert(noMoveSteps[i].Kind != MacroStepKind.MouseMove, "MouseMove should not be emitted when RecordMouseMove=false");
                }

                // 9. Verify Win32 Mouse SendInput builders (click, relative move, wheel)
                var leftDown = NativeInput.BuildMouseInput(MouseButtonKind.Left, false);
                var rightUp = NativeInput.BuildMouseInput(MouseButtonKind.Right, true);
                var x2Down = NativeInput.BuildMouseInput(MouseButtonKind.X2, false);
                var relMove = NativeInput.BuildMouseMoveRelativeInput(120, -30);
                var wheelUp = NativeInput.BuildMouseWheelInput(120);
                Assert(leftDown.type == NativeInput.INPUT_MOUSE && leftDown.U.mi.dwFlags == NativeInput.MOUSEEVENTF_LEFTDOWN, "Left down failed");
                Assert(rightUp.type == NativeInput.INPUT_MOUSE && rightUp.U.mi.dwFlags == NativeInput.MOUSEEVENTF_RIGHTUP, "Right up failed");
                Assert(x2Down.U.mi.mouseData == NativeInput.XBUTTON2, "X2 mouseData failed");
                Assert(relMove.U.mi.dwFlags == NativeInput.MOUSEEVENTF_MOVE && relMove.U.mi.dx == 120 && relMove.U.mi.dy == -30, "Relative mouse move failed");
                Assert(wheelUp.U.mi.dwFlags == NativeInput.MOUSEEVENTF_WHEEL && wheelUp.U.mi.mouseData == 120, "Wheel input failed");

                // 10. Verify HotkeyManager duplicate conflict validation
                using (var hm = new HotkeyManager())
                {
                    string err;
                    bool dupOk = hm.ApplyAll(new HotkeyBinding(0, 0x77), new HotkeyBinding(0, 0x77), new HotkeyBinding(0, 0x79), out err);
                    Assert(!dupOk && err.Length > 0, "HotkeyManager failed to reject duplicates");
                }

                // 11. Verify EstimateDurationMs (keys + chords + mouse move + double-click) & LoopInterval guard
                var durProfile = new MacroProfile();
                durProfile.Name = "DurationCheck";
                durProfile.Steps.Add(MacroStep.CreateKeyPress(new ushort[] { 0x33 }, 60, "3")); // 60
                durProfile.Steps.Add(MacroStep.CreateDelay(30, "wait")); // +30
                durProfile.Steps.Add(MacroStep.CreateKeyPress(new ushort[] { 0xA2, 0x43 }, 60, "Ctrl+C")); // +68
                durProfile.Steps.Add(MacroStep.CreateMouseMove(MouseMoveMode.Relative, 50, 0, 40, "move")); // +40
                durProfile.Steps.Add(MacroStep.CreateMouseClick(MouseButtonKind.Left, 25, true, MouseMoveMode.Current, 0, 0, 0, "dbl")); // +25*2+35 = +85
                int est = durProfile.EstimateDurationMs();
                Assert(est == 283, "EstimateDurationMs expected 283, got " + est);
                durProfile.LoopIntervalMs = 283;
                bool rejected = false;
                try { new MacroPlayer().Start(durProfile, false, 60.0); }
                catch (InvalidOperationException) { rejected = true; }
                Assert(rejected, "MacroPlayer must reject LoopIntervalMs <= EstimateDurationMs");

                // 12. Verify MacroPlayer Start + immediate Stop on WinForms SynchronizationContext
                var prevCtx = SynchronizationContext.Current;
                try
                {
                    SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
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

                // 13. Verify ConfigStore JSON roundtrip persistence (including mouse move/click steps & record options)
                string tempCfg = Path.Combine(Path.GetTempPath(), "KeyFlow_SelfTest_" + Guid.NewGuid().ToString("N") + ".json");
                try
                {
                    var original = AppConfig.CreateDefault();
                    original.RecordMouseClicks = true;
                    original.RecordMouseMove = true;
                    original.RecordMouseMoveMode = MouseMoveMode.Relative;
                    original.Profiles[2].LoopJitterMs = 15;
                    ConfigStore.Save(original, tempCfg);

                    var loaded = ConfigStore.Load(tempCfg);
                    Assert(loaded.RecordMouseClicks && loaded.RecordMouseMove && loaded.RecordMouseMoveMode == MouseMoveMode.Relative, "Record options roundtrip failed");
                    Assert(loaded.Profiles.Count == 3 && loaded.Profiles[2].LoopJitterMs == 15, "Profiles roundtrip failed");
                    Assert(loaded.Profiles[2].Steps[2].Kind == MacroStepKind.MouseMove && loaded.Profiles[2].Steps[2].MouseX == 80, "MouseMove step roundtrip failed");
                }
                finally
                {
                    if (File.Exists(tempCfg)) File.Delete(tempCfg);
                }

                Console.WriteLine("ALL 13 SELF-TESTS PASSED (INPUT=" + inputSize + "B, Key3=0x" + scan3.ToString("X2") + ", UnifiedRecord=KB+Mouse+RelMove+Wheel, EstDur=" + est + "ms, StopCancel=OK, JSON=OK)");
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
            if (!condition) throw new Exception(message);
        }
    }
}
