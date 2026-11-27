using System;
using System.Diagnostics;
using System.Security.Principal;
using System.Windows.Forms;

namespace KeyFlow.Core
{
    public static class PowerManager
    {
        public static void PreventSystemSleep()
        {
            NativeInput.SetThreadExecutionState(NativeInput.ES_CONTINUOUS | NativeInput.ES_SYSTEM_REQUIRED);
        }

        public static void RestoreNormalSleep()
        {
            NativeInput.SetThreadExecutionState(NativeInput.ES_CONTINUOUS);
        }

        public static bool EnterSleepMode()
        {
            RestoreNormalSleep();
            return Application.SetSuspendState(PowerState.Suspend, false, false);
        }
    }

    public static class StartupManager
    {
        private const string TaskName = "KeyFlow_AdminAutoStart";

        public static bool IsAdministrator()
        {
            using (var identity = WindowsIdentity.GetCurrent())
            {
                var principal = new WindowsPrincipal(identity);
                return principal.IsInRole(WindowsBuiltInRole.Administrator);
            }
        }

        public static bool IsAutoStartEnabled()
        {
            try
            {
                int exitCode;
                string output;
                RunSchtasks("/Query /TN \"" + TaskName + "\"", out exitCode, out output);
                return exitCode == 0;
            }
            catch
            {
                return false;
            }
        }

        public static bool SetAutoStart(bool enable, string exePath, out string error)
        {
            error = string.Empty;
            try
            {
                int exitCode;
                string output;
                if (enable)
                {
                    // Uses standard Windows Task Scheduler with highest privileges so elevated UAC apps can auto-start at logon
                    string args = string.Format(
                        "/Create /TN \"{0}\" /TR \"\\\"{1}\\\"\" /SC ONLOGON /RL HIGHEST /F",
                        TaskName,
                        exePath);
                    RunSchtasks(args, out exitCode, out output);
                }
                else
                {
                    RunSchtasks("/Delete /TN \"" + TaskName + "\" /F", out exitCode, out output);
                }

                if (exitCode != 0)
                {
                    error = string.IsNullOrEmpty(output) ? ("schtasks 退出码：" + exitCode) : output.Trim();
                    return false;
                }
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        private static void RunSchtasks(string arguments, out int exitCode, out string output)
        {
            var psi = new ProcessStartInfo();
            psi.FileName = "schtasks.exe";
            psi.Arguments = arguments;
            psi.UseShellExecute = false;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            psi.CreateNoWindow = true;

            using (var proc = Process.Start(psi))
            {
                string stdout = proc.StandardOutput.ReadToEnd();
                string stderr = proc.StandardError.ReadToEnd();
                proc.WaitForExit(5000);
                exitCode = proc.ExitCode;
                output = string.IsNullOrEmpty(stderr) ? stdout : stderr;
            }
        }
    }
}
