using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace TaskManagerPro
{
    public class PowerPlanInfo
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        public bool IsActive { get; set; }

        // Cached processor summary for quick display on cards
        public uint MinCpuAC { get; set; }
        public uint MaxCpuAC { get; set; }
        public uint MaxFreqAC { get; set; }
        public uint BoostAC { get; set; }
        public uint CoolingAC { get; set; }
        public uint CoreParkAC { get; set; }
        public uint DisplayOffAC { get; set; }
        public uint SleepAC { get; set; }

        public uint MinCpuDC { get; set; }
        public uint MaxCpuDC { get; set; }
        public uint MaxFreqDC { get; set; }
        public uint BoostDC { get; set; }
        public uint CoolingDC { get; set; }
        public uint CoreParkDC { get; set; }
        public uint DisplayOffDC { get; set; }
        public uint SleepDC { get; set; }
    }

    public class BatteryStatusInfo
    {
        public bool HasBattery { get; set; }
        public bool IsPluggedIn { get; set; }
        public bool IsCharging { get; set; }
        public bool IsBatterySaverOn { get; set; }
        public int Percent { get; set; }
        public int RemainingSeconds { get; set; }

        public string SummaryText
        {
            get
            {
                if (!HasBattery) return "AC Power";
                string src = IsPluggedIn ? (IsCharging ? "Charging" : "Plugged in") : "On battery";
                if (!IsPluggedIn && RemainingSeconds > 0 && RemainingSeconds < 360000)
                {
                    int hrs = RemainingSeconds / 3600;
                    int mins = (RemainingSeconds % 3600) / 60;
                    return string.Format("{0}% ({1}, {2}h {3}m left)", Percent, src, hrs, mins);
                }
                return string.Format("{0}% ({1})", Percent, src);
            }
        }
    }

    public static class PowerManager
    {
        // Standard Windows Power Subgroups & Setting GUIDs
        public static Guid SUB_PROCESSOR = new Guid("54533251-82be-4824-96c1-47b60b740d00");
        public static Guid PROCTHROTTLEMIN = new Guid("893dee8e-2bef-41e0-89c6-b55d0929964c");
        public static Guid PROCTHROTTLEMAX = new Guid("bc5038f7-23e0-4960-96da-33abaf5935ec");
        public static Guid PROCFREQMAX = new Guid("75b0ae3f-bce0-45a7-8c89-c9611c25e100");
        public static Guid PERFBOOSTMODE = new Guid("be337238-0d82-4146-a960-4f3749d470c7");
        public static Guid SYSCOOLPOL = new Guid("94d3a615-a899-4ac5-ae2b-e4d8f634367f");
        public static Guid CPMINCORES = new Guid("0cc5b647-c1df-4637-891a-dec35c318583");

        public static Guid SUB_VIDEO = new Guid("7516b95f-f776-4464-8c53-06167f40cc99");
        public static Guid VIDEOIDLE = new Guid("3c0bc021-c8a8-4e07-a973-6b14cbcb2b7e");

        public static Guid SUB_SLEEP = new Guid("238c9fa8-0aad-41ed-83f4-97be242c8f20");
        public static Guid STANDBYIDLE = new Guid("29f6c1db-86da-48c5-9fdb-f2b67b1f44da");

        // Windows 11 Power Mode Overlay GUIDs
        public static readonly Guid OVERLAY_BETTER_BATTERY = new Guid("961cc777-2547-4f9d-8174-7d86181b8a7a");
        public static readonly Guid OVERLAY_BALANCED = Guid.Empty;
        public static readonly Guid OVERLAY_BEST_PERF = new Guid("ded574b5-45a0-4f42-8737-46345c09c238");

        public static readonly string[] BoostModeNames = new string[]
        {
            "Disabled",
            "Enabled",
            "Aggressive",
            "Efficient Enabled",
            "Efficient Aggressive",
            "Aggressive At Guaranteed",
            "Efficient Aggressive At Guaranteed"
        };

        public static Guid GetActivePlanGuid()
        {
            IntPtr ptr = IntPtr.Zero;
            try
            {
                if (NativeApi.PowerGetActiveScheme(IntPtr.Zero, out ptr) == 0 && ptr != IntPtr.Zero)
                {
                    return (Guid)Marshal.PtrToStructure(ptr, typeof(Guid));
                }
            }
            catch { }
            finally
            {
                if (ptr != IntPtr.Zero) NativeApi.LocalFree(ptr);
            }
            return Guid.Empty;
        }

        public static string GetPlanName(Guid schemeGuid)
        {
            uint size = 0;
            Guid g = schemeGuid;
            NativeApi.PowerReadFriendlyName(IntPtr.Zero, ref g, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, ref size);
            if (size == 0) return schemeGuid.ToString();

            IntPtr buf = Marshal.AllocHGlobal((int)size);
            try
            {
                if (NativeApi.PowerReadFriendlyName(IntPtr.Zero, ref g, IntPtr.Zero, IntPtr.Zero, buf, ref size) == 0)
                {
                    string s = Marshal.PtrToStringUni(buf);
                    if (!string.IsNullOrWhiteSpace(s)) return s.Trim();
                }
            }
            finally
            {
                Marshal.FreeHGlobal(buf);
            }
            return schemeGuid.ToString();
        }

        public static List<PowerPlanInfo> GetAllPlans()
        {
            List<PowerPlanInfo> list = new List<PowerPlanInfo>();
            Guid activeGuid = GetActivePlanGuid();

            uint index = 0;
            while (true)
            {
                uint size = (uint)Marshal.SizeOf(typeof(Guid));
                IntPtr buf = Marshal.AllocHGlobal((int)size);
                try
                {
                    uint ret = NativeApi.PowerEnumerate(IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, NativeApi.ACCESS_SCHEME, index, buf, ref size);
                    if (ret != 0) break;
                    Guid g = (Guid)Marshal.PtrToStructure(buf, typeof(Guid));
                    PowerPlanInfo info = new PowerPlanInfo();
                    info.Id = g;
                    info.Name = GetPlanName(g);
                    info.IsActive = (g == activeGuid);
                    PopulatePlanValues(info);
                    list.Add(info);
                }
                finally
                {
                    Marshal.FreeHGlobal(buf);
                }
                index++;
                if (index > 64) break;
            }

            // Sort naturally by name (so "1 - HIGH MAX", "2 - BALANCE", "3 - HEMAT" appear in order!)
            list.Sort(delegate(PowerPlanInfo a, PowerPlanInfo b)
            {
                return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
            });
            return list;
        }

        public static void PopulatePlanValues(PowerPlanInfo p)
        {
            p.MinCpuAC = ReadSetting(p.Id, SUB_PROCESSOR, PROCTHROTTLEMIN, true, 5);
            p.MaxCpuAC = ReadSetting(p.Id, SUB_PROCESSOR, PROCTHROTTLEMAX, true, 100);
            p.MaxFreqAC = ReadSetting(p.Id, SUB_PROCESSOR, PROCFREQMAX, true, 0);
            p.BoostAC = ReadSetting(p.Id, SUB_PROCESSOR, PERFBOOSTMODE, true, 1);
            p.CoolingAC = ReadSetting(p.Id, SUB_PROCESSOR, SYSCOOLPOL, true, 1);
            p.CoreParkAC = ReadSetting(p.Id, SUB_PROCESSOR, CPMINCORES, true, 100);
            p.DisplayOffAC = ReadSetting(p.Id, SUB_VIDEO, VIDEOIDLE, true, 600);
            p.SleepAC = ReadSetting(p.Id, SUB_SLEEP, STANDBYIDLE, true, 1800);

            p.MinCpuDC = ReadSetting(p.Id, SUB_PROCESSOR, PROCTHROTTLEMIN, false, 5);
            p.MaxCpuDC = ReadSetting(p.Id, SUB_PROCESSOR, PROCTHROTTLEMAX, false, 100);
            p.MaxFreqDC = ReadSetting(p.Id, SUB_PROCESSOR, PROCFREQMAX, false, 0);
            p.BoostDC = ReadSetting(p.Id, SUB_PROCESSOR, PERFBOOSTMODE, false, 1);
            p.CoolingDC = ReadSetting(p.Id, SUB_PROCESSOR, SYSCOOLPOL, false, 0);
            p.CoreParkDC = ReadSetting(p.Id, SUB_PROCESSOR, CPMINCORES, false, 50);
            p.DisplayOffDC = ReadSetting(p.Id, SUB_VIDEO, VIDEOIDLE, false, 300);
            p.SleepDC = ReadSetting(p.Id, SUB_SLEEP, STANDBYIDLE, false, 900);
        }

        public static uint ReadSetting(Guid scheme, Guid subgroup, Guid setting, bool isAC, uint fallback)
        {
            uint val = fallback;
            Guid s = scheme, sg = subgroup, st = setting;
            uint ret = isAC
                ? NativeApi.PowerReadACValueIndex(IntPtr.Zero, ref s, ref sg, ref st, out val)
                : NativeApi.PowerReadDCValueIndex(IntPtr.Zero, ref s, ref sg, ref st, out val);
            return ret == 0 ? val : fallback;
        }

        public static bool WriteSetting(Guid scheme, Guid subgroup, Guid setting, bool isAC, uint val)
        {
            Guid s = scheme, sg = subgroup, st = setting;
            uint ret = isAC
                ? NativeApi.PowerWriteACValueIndex(IntPtr.Zero, ref s, ref sg, ref st, val)
                : NativeApi.PowerWriteDCValueIndex(IntPtr.Zero, ref s, ref sg, ref st, val);
            return ret == 0;
        }

        public static bool SetActivePlan(Guid schemeGuid)
        {
            Guid g = schemeGuid;
            return NativeApi.PowerSetActiveScheme(IntPtr.Zero, ref g) == 0;
        }

        public static bool ApplyPlanSettings(PowerPlanInfo p, bool activateNow)
        {
            bool ok = true;
            ok &= WriteSetting(p.Id, SUB_PROCESSOR, PROCTHROTTLEMIN, true, p.MinCpuAC);
            ok &= WriteSetting(p.Id, SUB_PROCESSOR, PROCTHROTTLEMAX, true, p.MaxCpuAC);
            WriteSetting(p.Id, SUB_PROCESSOR, PROCFREQMAX, true, p.MaxFreqAC);
            WriteSetting(p.Id, SUB_PROCESSOR, PERFBOOSTMODE, true, p.BoostAC);
            WriteSetting(p.Id, SUB_PROCESSOR, SYSCOOLPOL, true, p.CoolingAC);
            WriteSetting(p.Id, SUB_PROCESSOR, CPMINCORES, true, p.CoreParkAC);
            WriteSetting(p.Id, SUB_VIDEO, VIDEOIDLE, true, p.DisplayOffAC);
            WriteSetting(p.Id, SUB_SLEEP, STANDBYIDLE, true, p.SleepAC);

            ok &= WriteSetting(p.Id, SUB_PROCESSOR, PROCTHROTTLEMIN, false, p.MinCpuDC);
            ok &= WriteSetting(p.Id, SUB_PROCESSOR, PROCTHROTTLEMAX, false, p.MaxCpuDC);
            WriteSetting(p.Id, SUB_PROCESSOR, PROCFREQMAX, false, p.MaxFreqDC);
            WriteSetting(p.Id, SUB_PROCESSOR, PERFBOOSTMODE, false, p.BoostDC);
            WriteSetting(p.Id, SUB_PROCESSOR, SYSCOOLPOL, false, p.CoolingDC);
            WriteSetting(p.Id, SUB_PROCESSOR, CPMINCORES, false, p.CoreParkDC);
            WriteSetting(p.Id, SUB_VIDEO, VIDEOIDLE, false, p.DisplayOffDC);
            WriteSetting(p.Id, SUB_SLEEP, STANDBYIDLE, false, p.SleepDC);

            if (activateNow || GetActivePlanGuid() == p.Id)
            {
                // Re-applying active scheme forces Windows kernel power manager to apply new frequency/throttle limits IMMEDIATELY!
                SetActivePlan(p.Id);
            }
            return ok;
        }

        public static Guid DuplicatePlan(Guid sourceGuid, string newName)
        {
            Guid src = sourceGuid;
            IntPtr dstPtr = IntPtr.Zero;
            try
            {
                if (NativeApi.PowerDuplicateScheme(IntPtr.Zero, ref src, ref dstPtr) == 0 && dstPtr != IntPtr.Zero)
                {
                    Guid dst = (Guid)Marshal.PtrToStructure(dstPtr, typeof(Guid));
                    if (!string.IsNullOrWhiteSpace(newName))
                        RenamePlan(dst, newName);
                    return dst;
                }
            }
            catch { }
            finally
            {
                if (dstPtr != IntPtr.Zero) NativeApi.LocalFree(dstPtr);
            }
            return Guid.Empty;
        }

        public static bool RenamePlan(Guid schemeGuid, string newName)
        {
            Guid g = schemeGuid;
            string s = (newName ?? "").Trim();
            uint byteSize = (uint)((s.Length + 1) * 2);
            return NativeApi.PowerWriteFriendlyName(IntPtr.Zero, ref g, IntPtr.Zero, IntPtr.Zero, s, byteSize) == 0;
        }

        public static bool DeletePlan(Guid schemeGuid)
        {
            if (GetActivePlanGuid() == schemeGuid) return false;
            Guid g = schemeGuid;
            return NativeApi.PowerDeleteScheme(IntPtr.Zero, ref g) == 0;
        }

        public static Guid GetEffectiveOverlay()
        {
            try
            {
                Guid ov;
                if (NativeApi.PowerGetEffectiveOverlayScheme(out ov) == 0)
                    return ov;
            }
            catch { }
            return Guid.Empty;
        }

        public static bool SetActiveOverlay(Guid overlayGuid)
        {
            try
            {
                return NativeApi.PowerSetActiveOverlayScheme(overlayGuid) == 0;
            }
            catch { return false; }
        }

        public static string GetOverlayLabel(Guid ov)
        {
            if (ov == OVERLAY_BETTER_BATTERY) return "Best power efficiency";
            if (ov == OVERLAY_BEST_PERF) return "Best performance";
            return "Balanced";
        }

        public static BatteryStatusInfo GetBatteryStatus()
        {
            BatteryStatusInfo b = new BatteryStatusInfo();
            NativeApi.SYSTEM_POWER_STATUS s;
            if (NativeApi.GetSystemPowerStatus(out s))
            {
                b.HasBattery = (s.BatteryFlag & 128) == 0 && s.BatteryLifePercent <= 100;
                b.IsPluggedIn = s.ACLineStatus == 1;
                b.IsCharging = (s.BatteryFlag & 8) != 0;
                b.IsBatterySaverOn = s.SystemStatusFlag == 1;
                b.Percent = s.BatteryLifePercent <= 100 ? s.BatteryLifePercent : 100;
                b.RemainingSeconds = s.BatteryLifeTime == 0xFFFFFFFF ? -1 : (int)s.BatteryLifeTime;
            }
            return b;
        }

        public static string GetShortPlanLabel(string fullName)
        {
            if (string.IsNullOrEmpty(fullName)) return "Power Plan";
            string s = fullName.Trim();
            int paren = s.IndexOf('(');
            if (paren > 4)
            {
                string before = s.Substring(0, paren).Trim();
                if (before.Length >= 4) return before;
            }
            if (s.Length > 26) return s.Substring(0, 24) + "...";
            return s;
        }

        public static string FormatBoostMode(uint idx)
        {
            if (idx < BoostModeNames.Length) return BoostModeNames[idx];
            return "Mode " + idx;
        }

        public static string FormatTimeoutMinutes(uint seconds)
        {
            if (seconds == 0) return "Never";
            uint mins = seconds / 60;
            if (mins < 60) return mins + " min";
            uint hrs = mins / 60;
            uint rem = mins % 60;
            return rem == 0 ? hrs + " hr" : string.Format("{0} hr {1} min", hrs, rem);
        }
    }
}
