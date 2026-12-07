using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;

namespace TaskManagerPro
{
    public static class NativeApi
    {
        // ==================== DWM (Windows 11 Dark Mode & Rounded Corners) ====================
        public const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        public const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        public const int DWMWA_BORDER_COLOR = 34;
        public const int DWMWCP_ROUND = 2;

        [DllImport("dwmapi.dll")]
        public static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        public static void ApplyWindows11DarkFrame(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero) return;
            try
            {
                int dark = 1;
                DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref dark, sizeof(int));
                int round = DWMWCP_ROUND;
                DwmSetWindowAttribute(hwnd, DWMWA_WINDOW_CORNER_PREFERENCE, ref round, sizeof(int));
                int border = 0x00383838; // COLORREF BGR subtle dark border
                DwmSetWindowAttribute(hwnd, DWMWA_BORDER_COLOR, ref border, sizeof(int));
            }
            catch { }
        }

        // ==================== Kernel32 / Memory / Uptime / Power Status ====================
        [DllImport("kernel32.dll")]
        public static extern ulong GetTickCount64();

        [DllImport("kernel32.dll")]
        public static extern IntPtr LocalFree(IntPtr hMem);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        public class MEMORYSTATUSEX
        {
            public uint dwLength;
            public uint dwMemoryLoad;
            public ulong ullTotalPhys;
            public ulong ullAvailPhys;
            public ulong ullTotalPageFile;
            public ulong ullAvailPageFile;
            public ulong ullTotalVirtual;
            public ulong ullAvailVirtual;
            public ulong ullAvailExtendedVirtual;

            public MEMORYSTATUSEX()
            {
                dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX));
            }
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool GlobalMemoryStatusEx([In, Out] MEMORYSTATUSEX lpBuffer);

        [StructLayout(LayoutKind.Sequential)]
        public struct PERFORMANCE_INFORMATION
        {
            public uint cb;
            public UIntPtr CommitTotal;
            public UIntPtr CommitLimit;
            public UIntPtr CommitPeak;
            public UIntPtr PhysicalTotal;
            public UIntPtr PhysicalAvailable;
            public UIntPtr SystemCache;
            public UIntPtr KernelTotal;
            public UIntPtr KernelPaged;
            public UIntPtr KernelNonpaged;
            public UIntPtr PageSize;
            public uint HandleCount;
            public uint ProcessCount;
            public uint ThreadCount;
        }

        [DllImport("psapi.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool GetPerformanceInfo(out PERFORMANCE_INFORMATION pPerformanceInformation, uint cb);

        public static bool TryGetPerformanceInfo(out PERFORMANCE_INFORMATION info)
        {
            info = new PERFORMANCE_INFORMATION();
            info.cb = (uint)Marshal.SizeOf(typeof(PERFORMANCE_INFORMATION));
            return GetPerformanceInfo(out info, info.cb);
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct SYSTEM_POWER_STATUS
        {
            public byte ACLineStatus;        // 0 = Offline, 1 = Online, 255 = Unknown
            public byte BatteryFlag;         // 1=High, 2=Low, 4=Crit, 8=Charging, 128=NoBattery
            public byte BatteryLifePercent;  // 0-100, 255 = Unknown
            public byte SystemStatusFlag;    // 1 = Battery Saver On
            public uint BatteryLifeTime;     // seconds remaining, 0xFFFFFFFF = Unknown
            public uint BatteryFullLifeTime;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool GetSystemPowerStatus(out SYSTEM_POWER_STATUS lpSystemPowerStatus);

        // ==================== Process I/O & EcoQoS Efficiency Mode ====================
        [StructLayout(LayoutKind.Sequential)]
        public struct IO_COUNTERS
        {
            public ulong ReadOperationCount;
            public ulong WriteOperationCount;
            public ulong OtherOperationCount;
            public ulong ReadTransferCount;
            public ulong WriteTransferCount;
            public ulong OtherTransferCount;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool GetProcessIoCounters(IntPtr ProcessHandle, out IO_COUNTERS lpIoCounters);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern IntPtr OpenProcess(uint processAccess, bool bInheritHandle, int processId);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool CloseHandle(IntPtr hObject);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool QueryFullProcessImageNameW(IntPtr hProcess, uint dwFlags, StringBuilder lpExeName, ref uint lpdwSize);

        public const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;
        public const uint PROCESS_SET_INFORMATION = 0x0200;

        [StructLayout(LayoutKind.Sequential)]
        public struct PROCESS_POWER_THROTTLING_STATE
        {
            public uint Version;
            public uint ControlMask;
            public uint StateMask;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool SetProcessInformation(IntPtr hProcess, int ProcessInformationClass, ref PROCESS_POWER_THROTTLING_STATE ProcessInformation, uint ProcessInformationSize);

        public static bool SetProcessEfficiencyMode(int pid, bool enable)
        {
            IntPtr hProc = IntPtr.Zero;
            try
            {
                hProc = OpenProcess(PROCESS_SET_INFORMATION | PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
                if (hProc == IntPtr.Zero) return false;

                PROCESS_POWER_THROTTLING_STATE state = new PROCESS_POWER_THROTTLING_STATE();
                state.Version = 1; // PROCESS_POWER_THROTTLING_CURRENT_VERSION
                state.ControlMask = 1; // PROCESS_POWER_THROTTLING_EXECUTION_SPEED
                state.StateMask = enable ? 1u : 0u;
                bool ok = SetProcessInformation(hProc, 4, ref state, (uint)Marshal.SizeOf(typeof(PROCESS_POWER_THROTTLING_STATE)));

                try
                {
                    using (Process p = Process.GetProcessById(pid))
                    {
                        p.PriorityClass = enable ? ProcessPriorityClass.Idle : ProcessPriorityClass.Normal;
                    }
                }
                catch { }

                return ok;
            }
            catch
            {
                return false;
            }
            finally
            {
                if (hProc != IntPtr.Zero) CloseHandle(hProc);
            }
        }

        public static string GetProcessImagePath(int pid)
        {
            IntPtr hProc = IntPtr.Zero;
            try
            {
                hProc = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
                if (hProc == IntPtr.Zero) return null;
                StringBuilder sb = new StringBuilder(1024);
                uint sz = (uint)sb.Capacity;
                if (QueryFullProcessImageNameW(hProc, 0, sb, ref sz))
                    return sb.ToString();
                return null;
            }
            catch
            {
                return null;
            }
            finally
            {
                if (hProc != IntPtr.Zero) CloseHandle(hProc);
            }
        }

        // ==================== Shell Helpers (Properties Dialog, Explorer Select) ====================
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        public static extern bool SHObjectProperties(IntPtr hwnd, uint shopObjectType, string pszObjectName, string pszPropertyPage);

        public static void ShowFileProperties(IntPtr ownerHwnd, string filePath)
        {
            if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath)) return;
            try { SHObjectProperties(ownerHwnd, 2, filePath, null); } catch { }
        }

        public static void OpenFileLocation(string filePath)
        {
            if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath)) return;
            try { Process.Start("explorer.exe", "/select,\"" + filePath + "\""); } catch { }
        }

        public static bool IsAdministrator()
        {
            try
            {
                using (WindowsIdentity id = WindowsIdentity.GetCurrent())
                {
                    WindowsPrincipal p = new WindowsPrincipal(id);
                    return p.IsInRole(WindowsBuiltInRole.Administrator);
                }
            }
            catch { return false; }
        }

        public static string LauncherScriptPath = null;

        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [DllImport("user32.dll")]
        private static extern bool SetProcessDpiAwarenessContext(IntPtr dpiContext);

        public static void EnablePerMonitorDpi()
        {
            try
            {
                // DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2 = (IntPtr)(-4)
                if (!SetProcessDpiAwarenessContext(new IntPtr(-4)))
                    SetProcessDPIAware();
            }
            catch
            {
                try { SetProcessDPIAware(); } catch { }
            }
        }

        public static bool RestartAsAdministrator()
        {
            try
            {
                ProcessStartInfo psi;
                if (!string.IsNullOrEmpty(LauncherScriptPath) && File.Exists(LauncherScriptPath))
                {
                    psi = new ProcessStartInfo("powershell.exe",
                        "-STA -NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File \"" + LauncherScriptPath + "\"");
                }
                else
                {
                    string exe = Process.GetCurrentProcess().MainModule.FileName;
                    psi = new ProcessStartInfo(exe);
                }
                psi.UseShellExecute = true;
                psi.Verb = "runas";
                Process.Start(psi);
                return true;
            }
            catch { return false; }
        }

        // ==================== PDH (Performance Data Helper) Native Wildcard Wrapper ====================
        public const uint PDH_FMT_DOUBLE = 0x00000200;
        public const uint PDH_FMT_NOCAP100 = 0x00008000;

        [StructLayout(LayoutKind.Explicit)]
        public struct PDH_FMT_COUNTERVALUE
        {
            [FieldOffset(0)] public uint CStatus;
            [FieldOffset(8)] public double doubleValue;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct PDH_FMT_COUNTERVALUE_ITEM
        {
            public IntPtr szName;
            public PDH_FMT_COUNTERVALUE FmtValue;
        }

        [DllImport("pdh.dll")]
        public static extern uint PdhOpenQuery(IntPtr dataSource, IntPtr userData, out IntPtr query);

        [DllImport("pdh.dll", CharSet = CharSet.Unicode)]
        public static extern uint PdhAddEnglishCounterW(IntPtr query, string fullCounterPath, IntPtr userData, out IntPtr counter);

        [DllImport("pdh.dll")]
        public static extern uint PdhCollectQueryData(IntPtr query);

        [DllImport("pdh.dll")]
        public static extern uint PdhGetFormattedCounterValue(IntPtr counter, uint dwFormat, out uint lpdwType, out PDH_FMT_COUNTERVALUE pValue);

        [DllImport("pdh.dll", CharSet = CharSet.Unicode)]
        public static extern uint PdhGetFormattedCounterArrayW(IntPtr counter, uint dwFormat, ref uint lpdwBufferSize, ref uint lpdwItemCount, IntPtr itemBuffer);

        [DllImport("pdh.dll")]
        public static extern uint PdhCloseQuery(IntPtr query);

        public static bool TryReadPdhDouble(IntPtr counter, out double value)
        {
            value = 0.0;
            if (counter == IntPtr.Zero) return false;
            uint type;
            PDH_FMT_COUNTERVALUE cv;
            uint ret = PdhGetFormattedCounterValue(counter, PDH_FMT_DOUBLE, out type, out cv);
            if (ret == 0 && (cv.CStatus == 0 || cv.CStatus == 1))
            {
                if (!double.IsNaN(cv.doubleValue) && !double.IsInfinity(cv.doubleValue))
                {
                    value = cv.doubleValue;
                    return true;
                }
            }
            return false;
        }

        public static List<KeyValuePair<string, double>> ReadPdhArray(IntPtr counter)
        {
            List<KeyValuePair<string, double>> result = new List<KeyValuePair<string, double>>();
            if (counter == IntPtr.Zero) return result;

            uint bufSize = 0;
            uint count = 0;
            PdhGetFormattedCounterArrayW(counter, PDH_FMT_DOUBLE, ref bufSize, ref count, IntPtr.Zero);
            if (bufSize == 0) return result;

            IntPtr buf = Marshal.AllocHGlobal((int)bufSize);
            try
            {
                if (PdhGetFormattedCounterArrayW(counter, PDH_FMT_DOUBLE, ref bufSize, ref count, buf) == 0)
                {
                    int sz = Marshal.SizeOf(typeof(PDH_FMT_COUNTERVALUE_ITEM));
                    for (int i = 0; i < count; i++)
                    {
                        PDH_FMT_COUNTERVALUE_ITEM item = (PDH_FMT_COUNTERVALUE_ITEM)Marshal.PtrToStructure(
                            IntPtr.Add(buf, i * sz), typeof(PDH_FMT_COUNTERVALUE_ITEM));
                        if (item.FmtValue.CStatus == 0 || item.FmtValue.CStatus == 1)
                        {
                            string name = item.szName != IntPtr.Zero ? Marshal.PtrToStringUni(item.szName) : "";
                            double val = item.FmtValue.doubleValue;
                            if (!double.IsNaN(val) && !double.IsInfinity(val))
                                result.Add(new KeyValuePair<string, double>(name ?? "", val));
                        }
                    }
                }
            }
            finally
            {
                Marshal.FreeHGlobal(buf);
            }
            return result;
        }

        // ==================== PowrProf.dll Native Power Plan & Tuning APIs ====================
        public const uint ACCESS_SCHEME = 16;

        [DllImport("powrprof.dll")]
        public static extern uint PowerGetActiveScheme(IntPtr UserRootPowerKey, out IntPtr ActivePolicyGuid);

        [DllImport("powrprof.dll")]
        public static extern uint PowerSetActiveScheme(IntPtr UserRootPowerKey, ref Guid SchemeGuid);

        [DllImport("powrprof.dll")]
        public static extern uint PowerEnumerate(
            IntPtr RootPowerKey,
            IntPtr SchemeGuid,
            IntPtr SubGroupOfPowerSettingsGuid,
            uint AccessFlags,
            uint Index,
            IntPtr Buffer,
            ref uint BufferSize);

        [DllImport("powrprof.dll")]
        public static extern uint PowerReadFriendlyName(
            IntPtr RootPowerKey,
            ref Guid SchemeGuid,
            IntPtr SubGroupOfPowerSettingsGuid,
            IntPtr PowerSettingGuid,
            IntPtr Buffer,
            ref uint BufferSize);

        [DllImport("powrprof.dll", CharSet = CharSet.Unicode)]
        public static extern uint PowerWriteFriendlyName(
            IntPtr RootPowerKey,
            ref Guid SchemeGuid,
            IntPtr SubGroupOfPowerSettingsGuid,
            IntPtr PowerSettingGuid,
            string Buffer,
            uint BufferSize);

        [DllImport("powrprof.dll")]
        public static extern uint PowerReadACValueIndex(
            IntPtr RootPowerKey,
            ref Guid SchemeGuid,
            ref Guid SubGroupOfPowerSettingsGuid,
            ref Guid PowerSettingGuid,
            out uint AcValueIndex);

        [DllImport("powrprof.dll")]
        public static extern uint PowerReadDCValueIndex(
            IntPtr RootPowerKey,
            ref Guid SchemeGuid,
            ref Guid SubGroupOfPowerSettingsGuid,
            ref Guid PowerSettingGuid,
            out uint DcValueIndex);

        [DllImport("powrprof.dll")]
        public static extern uint PowerWriteACValueIndex(
            IntPtr RootPowerKey,
            ref Guid SchemeGuid,
            ref Guid SubGroupOfPowerSettingsGuid,
            ref Guid PowerSettingGuid,
            uint AcValueIndex);

        [DllImport("powrprof.dll")]
        public static extern uint PowerWriteDCValueIndex(
            IntPtr RootPowerKey,
            ref Guid SchemeGuid,
            ref Guid SubGroupOfPowerSettingsGuid,
            ref Guid PowerSettingGuid,
            uint DcValueIndex);

        [DllImport("powrprof.dll")]
        public static extern uint PowerDuplicateScheme(
            IntPtr RootPowerKey,
            ref Guid SourceSchemeGuid,
            ref IntPtr DestinationSchemeGuid);

        [DllImport("powrprof.dll")]
        public static extern uint PowerDeleteScheme(
            IntPtr RootPowerKey,
            ref Guid SchemeGuid);

        [DllImport("powrprof.dll")]
        public static extern uint PowerGetEffectiveOverlayScheme(out Guid EffectiveOverlayGuid);

        [DllImport("powrprof.dll")]
        public static extern uint PowerSetActiveOverlayScheme(Guid OverlaySchemeGuid);
    }
}
