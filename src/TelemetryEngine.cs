using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Management;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text.RegularExpressions;
using System.Threading;
using Microsoft.Win32;

namespace TaskManagerPro
{
    public class RingBuffer
    {
        private readonly double[] _data;
        private int _head;
        private int _count;

        public int Capacity { get { return _data.Length; } }

        public RingBuffer(int capacity)
        {
            _data = new double[capacity];
            _head = 0;
            _count = 0;
        }

        public void Push(double val)
        {
            if (double.IsNaN(val) || double.IsInfinity(val)) val = 0.0;
            _data[_head] = val;
            _head = (_head + 1) % _data.Length;
            if (_count < _data.Length) _count++;
        }

        public double[] Snapshot()
        {
            double[] arr = new double[_data.Length];
            int empty = _data.Length - _count;
            for (int i = 0; i < _count; i++)
            {
                int idx = (_head - _count + i + _data.Length) % _data.Length;
                arr[empty + i] = _data[idx];
            }
            return arr;
        }
    }

    public class DiskTelemetry
    {
        public string InstanceName { get; set; }     // e.g. "0 D:" or "1 C: E:"
        public int DiskIndex { get; set; }
        public string DisplayTitle { get; set; }     // e.g. "Disk 0 (D:)"
        public string Model { get; set; }            // e.g. "KBG40ZNV512G KIOXIA"
        public string DiskType { get; set; }         // e.g. "SSD (NVMe)" or "SSD (SATA)"
        public double CapacityGB { get; set; }
        public double FormattedGB { get; set; }
        public bool IsSystemDisk { get; set; }
        public bool HasPageFile { get; set; }

        public double ActivePercent { get; set; }
        public double AvgResponseMs { get; set; }
        public double ReadBytesPerSec { get; set; }
        public double WriteBytesPerSec { get; set; }

        public RingBuffer ActiveHistory { get; private set; }
        public RingBuffer ReadHistory { get; private set; }
        public RingBuffer WriteHistory { get; private set; }

        public DiskTelemetry()
        {
            ActiveHistory = new RingBuffer(60);
            ReadHistory = new RingBuffer(60);
            WriteHistory = new RingBuffer(60);
            DiskType = "SSD";
            Model = "Local Disk";
        }
    }

    public class NetTelemetry
    {
        public string Id { get; set; }
        public string Name { get; set; }             // e.g. "Wi-Fi", "Ethernet"
        public string Description { get; set; }      // e.g. "Intel(R) Dual Band Wireless-AC 8265"
        public string CategoryTitle { get; set; }    // e.g. "Wi-Fi", "Ethernet", "Wi-Fi Direct"
        public string ConnectionType { get; set; }
        public string Status { get; set; }
        public bool IsUp { get; set; }
        public bool IsWifi { get; set; }
        public string Ssid { get; set; }
        public string IPv4 { get; set; }
        public string IPv6 { get; set; }
        public long LinkSpeedBps { get; set; }

        public long PrevBytesSent { get; set; }
        public long PrevBytesRecv { get; set; }
        public bool HasPrev { get; set; }

        public double SendBitsPerSec { get; set; }
        public double RecvBitsPerSec { get; set; }
        public double GraphScaleBps { get; set; }

        public RingBuffer SendHistory { get; private set; }
        public RingBuffer RecvHistory { get; private set; }

        public NetTelemetry()
        {
            SendHistory = new RingBuffer(60);
            RecvHistory = new RingBuffer(60);
            GraphScaleBps = 100000.0; // 100 Kbps default minimum scale
            IPv4 = "";
            IPv6 = "";
            Ssid = "";
        }
    }

    public class GpuTelemetry
    {
        public string Name { get; set; }
        public string DriverVersion { get; set; }
        public string DriverDate { get; set; }
        public string DirectXVersion { get; set; }
        public string PhysicalLocation { get; set; }

        public double OverallPercent { get; set; }
        public double Eng3D { get; set; }
        public double EngCopy { get; set; }
        public double EngVideoDecode { get; set; }
        public double EngVideoProcess { get; set; }

        public double DedicatedUsedMB { get; set; }
        public double DedicatedTotalMB { get; set; }
        public double SharedUsedMB { get; set; }
        public double SharedTotalMB { get; set; }

        public RingBuffer OverallHistory { get; private set; }
        public RingBuffer Eng3DHistory { get; private set; }
        public RingBuffer EngCopyHistory { get; private set; }
        public RingBuffer EngDecodeHistory { get; private set; }
        public RingBuffer EngProcessHistory { get; private set; }
        public RingBuffer SharedMemHistory { get; private set; }

        public GpuTelemetry()
        {
            Name = "Integrated Graphics";
            DriverVersion = "N/A";
            DriverDate = "N/A";
            DirectXVersion = "12 (FL 12.1)";
            PhysicalLocation = "PCI bus 0, device 2, function 0";
            OverallHistory = new RingBuffer(60);
            Eng3DHistory = new RingBuffer(60);
            EngCopyHistory = new RingBuffer(60);
            EngDecodeHistory = new RingBuffer(60);
            EngProcessHistory = new RingBuffer(60);
            SharedMemHistory = new RingBuffer(60);
        }
    }

    public class TelemetrySnapshot
    {
        public long TickCount { get; set; }

        // CPU
        public string CpuName { get; set; }
        public double CpuPercent { get; set; }
        public double CpuKernelPercent { get; set; }
        public double CpuActualMHz { get; set; }
        public double CpuStandardMHz { get; set; }
        public double CpuBaseGHz { get; set; }
        public int Sockets { get; set; }
        public int Cores { get; set; }
        public int LogicalProcessors { get; set; }
        public string Virtualization { get; set; }
        public string L1Cache { get; set; }
        public string L2Cache { get; set; }
        public string L3Cache { get; set; }
        public int ProcessCount { get; set; }
        public int ThreadCount { get; set; }
        public int HandleCount { get; set; }
        public TimeSpan Uptime { get; set; }

        public double[] CpuHistory { get; set; }
        public double[] CpuKernelHistory { get; set; }
        public List<double[]> CoreHistories { get; set; }
        public double[] CoreCurrents { get; set; }

        // Memory
        public double MemTotalGB { get; set; }
        public double MemInstalledGB { get; set; }
        public double MemUsedGB { get; set; }
        public double MemAvailGB { get; set; }
        public double MemPercent { get; set; }
        public double MemCommittedGB { get; set; }
        public double MemCommitLimitGB { get; set; }
        public double MemCachedGB { get; set; }
        public double MemPagedPoolMB { get; set; }
        public double MemNonPagedPoolMB { get; set; }
        public double MemModifiedMB { get; set; }
        public double MemStandbyMB { get; set; }
        public double MemFreeMB { get; set; }
        public string MemSpeedText { get; set; }
        public string MemSlotsText { get; set; }
        public string MemFormFactor { get; set; }
        public string MemHwReservedText { get; set; }
        public double[] MemHistory { get; set; }

        // Disks, Network, GPU, Power
        public List<DiskTelemetry> Disks { get; set; }
        public List<NetTelemetry> Networks { get; set; }
        public GpuTelemetry Gpu { get; set; }
        public BatteryStatusInfo Battery { get; set; }
        public Guid ActivePlanGuid { get; set; }
        public string ActivePlanName { get; set; }
    }

    public class TelemetryEngine : IDisposable
    {
        public event Action<TelemetrySnapshot> OnSnapshot;

        private readonly object _lock = new object();
        private Timer _timer;
        private int _intervalMs = 1000;
        private volatile bool _paused = false;
        private volatile bool _disposed = false;
        private volatile bool _polling = false;
        private long _tickCount = 0;

        // PDH Query & Counters
        private IntPtr _pdhQuery = IntPtr.Zero;
        private IntPtr _cCpuUtil = IntPtr.Zero;
        private IntPtr _cCpuKernel = IntPtr.Zero;
        private IntPtr _cCpuCores = IntPtr.Zero;
        private IntPtr _cCpuActualFreq = IntPtr.Zero;
        private IntPtr _cCpuNominalFreq = IntPtr.Zero;
        private IntPtr _cCpuPerfPct = IntPtr.Zero;

        private IntPtr _cMemModified = IntPtr.Zero;
        private IntPtr _cMemStandbyNorm = IntPtr.Zero;
        private IntPtr _cMemStandbyCore = IntPtr.Zero;
        private IntPtr _cMemStandbyRes = IntPtr.Zero;
        private IntPtr _cMemFree = IntPtr.Zero;

        private IntPtr _cDiskTime = IntPtr.Zero;
        private IntPtr _cDiskResp = IntPtr.Zero;
        private IntPtr _cDiskRead = IntPtr.Zero;
        private IntPtr _cDiskWrite = IntPtr.Zero;

        private IntPtr _cGpuEng = IntPtr.Zero;
        private IntPtr _cGpuDedMem = IntPtr.Zero;
        private IntPtr _cGpuShMem = IntPtr.Zero;

        private Stopwatch _netWatch = new Stopwatch();
        private DateTime _lastWifiQuery = DateTime.MinValue;
        private string _cachedWifiSsid = "";

        // Persistent Buffers & Hardware Info
        private readonly RingBuffer _cpuHist = new RingBuffer(60);
        private readonly RingBuffer _cpuKernHist = new RingBuffer(60);
        private readonly RingBuffer _memHist = new RingBuffer(60);
        private readonly List<RingBuffer> _coreHists = new List<RingBuffer>();
        private double[] _coreCurrents;

        private string _cpuName = "Processor";
        private double _cpuBaseGHz = 1.80;
        private int _sockets = 1;
        private int _cores = 4;
        private int _logicalProcs = Environment.ProcessorCount;
        private string _virtualization = "Enabled";
        private string _l1Cache = "256 KB";
        private string _l2Cache = "1.0 MB";
        private string _l3Cache = "6.0 MB";

        private double _memInstalledGB = 0;
        private string _memSpeedText = "-- MHz";
        private string _memSlotsText = "--";
        private string _memFormFactor = "SODIMM";
        private string _memHwReservedText = "-- MB";

        private readonly List<DiskTelemetry> _disks = new List<DiskTelemetry>();
        private readonly List<NetTelemetry> _networks = new List<NetTelemetry>();
        private readonly GpuTelemetry _gpu = new GpuTelemetry();

        public TelemetrySnapshot LatestSnapshot { get; private set; }

        public TelemetryEngine()
        {
            _logicalProcs = Math.Max(1, Environment.ProcessorCount);
            _cores = Math.Max(1, _logicalProcs / 2);
            _coreCurrents = new double[_logicalProcs];
            for (int i = 0; i < _logicalProcs; i++)
                _coreHists.Add(new RingBuffer(60));

            LoadFastRegistrySpecs();
            InitPdh();
            DiscoverNetworks();
            _netWatch.Start();

            // Load WMI hardware specs (RAM slots, Disk models/NVMe, GPU driver, Cache sizes) in background so startup is instant!
            ThreadPool.QueueUserWorkItem(delegate { LoadWmiSpecsAsync(); });
        }

        public void Start(int intervalMs)
        {
            _intervalMs = Math.Max(250, intervalMs);
            if (_timer != null) _timer.Dispose();
            _timer = new Timer(PollCallback, null, 200, _intervalMs);
        }

        public void SetUpdateInterval(int intervalMs, bool paused)
        {
            _paused = paused;
            _intervalMs = Math.Max(250, intervalMs);
            if (_timer != null)
            {
                try { _timer.Change(paused ? Timeout.Infinite : 100, _intervalMs); }
                catch { }
            }
        }

        private void LoadFastRegistrySpecs()
        {
            try
            {
                using (RegistryKey k = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0"))
                {
                    if (k != null)
                    {
                        string name = k.GetValue("ProcessorNameString") as string;
                        if (!string.IsNullOrWhiteSpace(name)) _cpuName = name.Trim();
                        object mhzObj = k.GetValue("~MHz");
                        if (mhzObj != null)
                        {
                            double mhz = Convert.ToDouble(mhzObj);
                            if (mhz > 100) _cpuBaseGHz = mhz / 1000.0;
                        }
                    }
                }
            }
            catch { }

            // Initial physical RAM total for shared GPU calc
            NativeApi.MEMORYSTATUSEX ms = new NativeApi.MEMORYSTATUSEX();
            if (NativeApi.GlobalMemoryStatusEx(ms))
            {
                double totalGB = ms.ullTotalPhys / (1024.0 * 1024.0 * 1024.0);
                _memInstalledGB = Math.Round(totalGB);
                _gpu.SharedTotalMB = (ms.ullTotalPhys / (1024.0 * 1024.0)) / 2.0;
            }
        }

        private void InitPdh()
        {
            try
            {
                if (NativeApi.PdhOpenQuery(IntPtr.Zero, IntPtr.Zero, out _pdhQuery) != 0)
                    return;

                // CPU Utilization (% Processor Utility matches Windows 11 Task Manager; fallback to % Processor Time)
                if (NativeApi.PdhAddEnglishCounterW(_pdhQuery, @"\Processor Information(_Total)\% Processor Utility", IntPtr.Zero, out _cCpuUtil) != 0)
                    NativeApi.PdhAddEnglishCounterW(_pdhQuery, @"\Processor Information(_Total)\% Processor Time", IntPtr.Zero, out _cCpuUtil);

                if (NativeApi.PdhAddEnglishCounterW(_pdhQuery, @"\Processor Information(_Total)\% Privileged Utility", IntPtr.Zero, out _cCpuKernel) != 0)
                    NativeApi.PdhAddEnglishCounterW(_pdhQuery, @"\Processor Information(_Total)\% Privileged Time", IntPtr.Zero, out _cCpuKernel);

                if (NativeApi.PdhAddEnglishCounterW(_pdhQuery, @"\Processor Information(*)\% Processor Utility", IntPtr.Zero, out _cCpuCores) != 0)
                    NativeApi.PdhAddEnglishCounterW(_pdhQuery, @"\Processor Information(*)\% Processor Time", IntPtr.Zero, out _cCpuCores);

                // REAL Actual Frequency + standard fallback counters
                NativeApi.PdhAddEnglishCounterW(_pdhQuery, @"\Processor Information(_Total)\Actual Frequency", IntPtr.Zero, out _cCpuActualFreq);
                NativeApi.PdhAddEnglishCounterW(_pdhQuery, @"\Processor Information(_Total)\Processor Frequency", IntPtr.Zero, out _cCpuNominalFreq);
                NativeApi.PdhAddEnglishCounterW(_pdhQuery, @"\Processor Information(_Total)\% Processor Performance", IntPtr.Zero, out _cCpuPerfPct);

                // Memory Composition counters
                NativeApi.PdhAddEnglishCounterW(_pdhQuery, @"\Memory\Modified Page List Bytes", IntPtr.Zero, out _cMemModified);
                NativeApi.PdhAddEnglishCounterW(_pdhQuery, @"\Memory\Standby Cache Normal Priority Bytes", IntPtr.Zero, out _cMemStandbyNorm);
                NativeApi.PdhAddEnglishCounterW(_pdhQuery, @"\Memory\Standby Cache Core Bytes", IntPtr.Zero, out _cMemStandbyCore);
                NativeApi.PdhAddEnglishCounterW(_pdhQuery, @"\Memory\Standby Cache Reserve Bytes", IntPtr.Zero, out _cMemStandbyRes);
                NativeApi.PdhAddEnglishCounterW(_pdhQuery, @"\Memory\Free & Zero Page List Bytes", IntPtr.Zero, out _cMemFree);

                // Physical Disks
                NativeApi.PdhAddEnglishCounterW(_pdhQuery, @"\PhysicalDisk(*)\% Disk Time", IntPtr.Zero, out _cDiskTime);
                NativeApi.PdhAddEnglishCounterW(_pdhQuery, @"\PhysicalDisk(*)\Avg. Disk sec/Transfer", IntPtr.Zero, out _cDiskResp);
                NativeApi.PdhAddEnglishCounterW(_pdhQuery, @"\PhysicalDisk(*)\Disk Read Bytes/sec", IntPtr.Zero, out _cDiskRead);
                NativeApi.PdhAddEnglishCounterW(_pdhQuery, @"\PhysicalDisk(*)\Disk Write Bytes/sec", IntPtr.Zero, out _cDiskWrite);

                // GPU Engines & Memory
                NativeApi.PdhAddEnglishCounterW(_pdhQuery, @"\GPU Engine(*)\Utilization Percentage", IntPtr.Zero, out _cGpuEng);
                NativeApi.PdhAddEnglishCounterW(_pdhQuery, @"\GPU Adapter Memory(*)\Dedicated Usage", IntPtr.Zero, out _cGpuDedMem);
                NativeApi.PdhAddEnglishCounterW(_pdhQuery, @"\GPU Adapter Memory(*)\Shared Usage", IntPtr.Zero, out _cGpuShMem);

                // Initial baseline collection
                NativeApi.PdhCollectQueryData(_pdhQuery);
            }
            catch { }
        }

        private void DiscoverNetworks()
        {
            try
            {
                NetworkInterface[] nics = NetworkInterface.GetAllNetworkInterfaces();
                List<NetTelemetry> found = new List<NetTelemetry>();

                foreach (NetworkInterface nic in nics)
                {
                    if (nic.NetworkInterfaceType == NetworkInterfaceType.Loopback ||
                        nic.NetworkInterfaceType == NetworkInterfaceType.Tunnel)
                        continue;

                    // Skip Bluetooth PAN unless actively Up
                    string desc = nic.Description ?? "";
                    string name = nic.Name ?? "";
                    bool isUp = nic.OperationalStatus == OperationalStatus.Up;
                    if (desc.IndexOf("Bluetooth", StringComparison.OrdinalIgnoreCase) >= 0 && !isUp)
                        continue;
                    if (desc.IndexOf("Filter", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        desc.IndexOf("QoS", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        desc.IndexOf("WFP", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        desc.IndexOf("Kernel Debug", StringComparison.OrdinalIgnoreCase) >= 0)
                        continue;

                    // Include active adapters + real Wi-Fi / Ethernet adapters (even if disconnected, just like Task Manager!)
                    bool isPrimaryType = nic.NetworkInterfaceType == NetworkInterfaceType.Wireless80211 ||
                                         nic.NetworkInterfaceType == NetworkInterfaceType.Ethernet;
                    if (!isUp && !isPrimaryType) continue;

                    NetTelemetry nt = new NetTelemetry();
                    nt.Id = nic.Id;
                    nt.Name = name;
                    nt.Description = desc;
                    nt.IsUp = isUp;
                    nt.Status = nic.OperationalStatus.ToString();
                    nt.LinkSpeedBps = nic.Speed > 0 ? nic.Speed : 0;

                    bool isWifiDirect = desc.IndexOf("Wi-Fi Direct", StringComparison.OrdinalIgnoreCase) >= 0;
                    nt.IsWifi = nic.NetworkInterfaceType == NetworkInterfaceType.Wireless80211 && !isWifiDirect;
                    if (isWifiDirect)
                    {
                        nt.CategoryTitle = "Wi-Fi Direct";
                        nt.ConnectionType = "802.11";
                    }
                    else if (nt.IsWifi)
                    {
                        nt.CategoryTitle = "Wi-Fi";
                        nt.ConnectionType = "802.11ac / Wi-Fi";
                    }
                    else
                    {
                        nt.CategoryTitle = "Ethernet";
                        nt.ConnectionType = "Ethernet";
                    }

                    ReadNicAddresses(nic, nt);
                    try
                    {
                        IPInterfaceStatistics st = nic.GetIPStatistics();
                        nt.PrevBytesSent = st.BytesSent;
                        nt.PrevBytesRecv = st.BytesReceived;
                        nt.HasPrev = true;
                    }
                    catch { }

                    found.Add(nt);
                }

                // Order nicely: Wi-Fi first (if up), then active Ethernet/VMware, then disconnected
                found.Sort(delegate(NetTelemetry a, NetTelemetry b)
                {
                    if (a.IsWifi != b.IsWifi && (a.IsUp || b.IsUp))
                    {
                        if (a.IsWifi && a.IsUp) return -1;
                        if (b.IsWifi && b.IsUp) return 1;
                    }
                    if (a.IsUp != b.IsUp) return a.IsUp ? -1 : 1;
                    return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
                });

                lock (_lock)
                {
                    _networks.Clear();
                    _networks.AddRange(found);
                }
            }
            catch { }
        }

        private void ReadNicAddresses(NetworkInterface nic, NetTelemetry nt)
        {
            try
            {
                IPInterfaceProperties props = nic.GetIPProperties();
                string v4 = "", v6 = "";
                foreach (UnicastIPAddressInformation ua in props.UnicastAddresses)
                {
                    if (ua.Address.AddressFamily == AddressFamily.InterNetwork && string.IsNullOrEmpty(v4))
                        v4 = ua.Address.ToString();
                    else if (ua.Address.AddressFamily == AddressFamily.InterNetworkV6 && string.IsNullOrEmpty(v6))
                        v6 = ua.Address.ToString();
                }
                nt.IPv4 = v4;
                nt.IPv6 = v6;
            }
            catch { }
        }

        private void LoadWmiSpecsAsync()
        {
            // 1. CPU & Cache
            try
            {
                int sockCount = 0;
                using (ManagementObjectSearcher s = new ManagementObjectSearcher("SELECT Name, NumberOfCores, NumberOfLogicalProcessors, MaxClockSpeed, L2CacheSize, L3CacheSize, VirtualizationFirmwareEnabled FROM Win32_Processor"))
                {
                    foreach (ManagementObject o in s.Get())
                    {
                        sockCount++;
                        string n = Convert.ToString(o["Name"]);
                        if (!string.IsNullOrWhiteSpace(n)) _cpuName = n.Trim();
                        _cores = Convert.ToInt32(o["NumberOfCores"]);
                        _logicalProcs = Convert.ToInt32(o["NumberOfLogicalProcessors"]);
                        double maxMhz = Convert.ToDouble(o["MaxClockSpeed"]);
                        if (maxMhz > 100) _cpuBaseGHz = maxMhz / 1000.0;
                        bool virt = o["VirtualizationFirmwareEnabled"] != null && Convert.ToBoolean(o["VirtualizationFirmwareEnabled"]);
                        _virtualization = virt ? "Enabled" : "Disabled";

                        if (o["L2CacheSize"] != null) _l2Cache = FormatCacheKB(Convert.ToDouble(o["L2CacheSize"]));
                        if (o["L3CacheSize"] != null) _l3Cache = FormatCacheKB(Convert.ToDouble(o["L3CacheSize"]));
                    }
                }
                if (sockCount > 0) _sockets = sockCount;
            }
            catch { }

            try
            {
                using (ManagementObjectSearcher s = new ManagementObjectSearcher("SELECT Level, InstalledSize FROM Win32_CacheMemory"))
                {
                    foreach (ManagementObject o in s.Get())
                    {
                        int lvl = Convert.ToInt32(o["Level"]);
                        double kb = Convert.ToDouble(o["InstalledSize"]);
                        if (kb <= 0) continue;
                        if (lvl == 3) _l1Cache = FormatCacheKB(kb);
                        else if (lvl == 4) _l2Cache = FormatCacheKB(kb);
                        else if (lvl == 5) _l3Cache = FormatCacheKB(kb);
                    }
                }
            }
            catch { }

            // 2. RAM Hardware Specs
            try
            {
                int usedSlots = 0;
                int totalSlots = 0;
                ulong installedBytes = 0;
                int speed = 0;
                int formFactor = 0;

                using (ManagementObjectSearcher s = new ManagementObjectSearcher("SELECT Capacity, Speed, FormFactor FROM Win32_PhysicalMemory"))
                {
                    foreach (ManagementObject o in s.Get())
                    {
                        usedSlots++;
                        if (o["Capacity"] != null) installedBytes += Convert.ToUInt64(o["Capacity"]);
                        if (o["Speed"] != null && speed == 0) speed = Convert.ToInt32(o["Speed"]);
                        if (o["FormFactor"] != null && formFactor == 0) formFactor = Convert.ToInt32(o["FormFactor"]);
                    }
                }
                using (ManagementObjectSearcher s = new ManagementObjectSearcher("SELECT MemoryDevices FROM Win32_PhysicalMemoryArray"))
                {
                    foreach (ManagementObject o in s.Get())
                        if (o["MemoryDevices"] != null) totalSlots += Convert.ToInt32(o["MemoryDevices"]);
                }

                if (installedBytes > 0)
                {
                    _memInstalledGB = installedBytes / (1024.0 * 1024.0 * 1024.0);
                    NativeApi.MEMORYSTATUSEX ms = new NativeApi.MEMORYSTATUSEX();
                    if (NativeApi.GlobalMemoryStatusEx(ms))
                    {
                        double hwResMB = Math.Max(0, (installedBytes - ms.ullTotalPhys) / (1024.0 * 1024.0));
                        _memHwReservedText = string.Format("{0:0} MB", hwResMB);
                    }
                }
                if (speed > 0) _memSpeedText = speed + " MT/s";
                if (totalSlots > 0) _memSlotsText = string.Format("{0} of {1}", usedSlots, totalSlots);
                else if (usedSlots > 0) _memSlotsText = usedSlots.ToString();

                if (formFactor == 12) _memFormFactor = "SODIMM";
                else if (formFactor == 8) _memFormFactor = "DIMM";
                else if (formFactor > 0) _memFormFactor = "Row of chips";
            }
            catch { }

            // 3. Disk Models, Bus Type (NVMe / SATA), Media Type (SSD / HDD)
            Dictionary<int, string> diskModels = new Dictionary<int, string>();
            Dictionary<int, double> diskCaps = new Dictionary<int, double>();
            Dictionary<int, string> diskTypes = new Dictionary<int, string>();

            try
            {
                using (ManagementObjectSearcher s = new ManagementObjectSearcher("SELECT Index, Model, Size, InterfaceType FROM Win32_DiskDrive"))
                {
                    foreach (ManagementObject o in s.Get())
                    {
                        int idx = Convert.ToInt32(o["Index"]);
                        diskModels[idx] = (Convert.ToString(o["Model"]) ?? "Disk").Trim();
                        if (o["Size"] != null)
                            diskCaps[idx] = Convert.ToDouble(o["Size"]) / (1024.0 * 1024.0 * 1024.0);
                    }
                }
            }
            catch { }

            try
            {
                using (ManagementObjectSearcher s = new ManagementObjectSearcher(@"root\Microsoft\Windows\Storage", "SELECT DeviceId, FriendlyName, MediaType, BusType, Size FROM MSFT_PhysicalDisk"))
                {
                    foreach (ManagementObject o in s.Get())
                    {
                        int idx;
                        if (!int.TryParse(Convert.ToString(o["DeviceId"]), out idx)) continue;
                        int mt = o["MediaType"] != null ? Convert.ToInt32(o["MediaType"]) : 0;
                        int bt = o["BusType"] != null ? Convert.ToInt32(o["BusType"]) : 0;
                        string media = mt == 4 ? "SSD" : (mt == 3 ? "HDD" : "Disk");
                        string bus = "";
                        if (bt == 17) bus = "NVMe";
                        else if (bt == 11) bus = "SATA";
                        else if (bt == 7) bus = "USB";
                        else if (bt == 3 || bt == 8) bus = "RAID/SCSI";

                        diskTypes[idx] = string.IsNullOrEmpty(bus) ? media : string.Format("{0} ({1})", media, bus);
                        string fn = (Convert.ToString(o["FriendlyName"]) ?? "").Trim();
                        if (!string.IsNullOrEmpty(fn)) diskModels[idx] = fn;
                        if (o["Size"] != null) diskCaps[idx] = Convert.ToDouble(o["Size"]) / (1024.0 * 1024.0 * 1024.0);
                    }
                }
            }
            catch { }

            // Ensure disks are populated even before first PDH tick finishes
            try
            {
                PerformanceCounterCategory cat = new PerformanceCounterCategory("PhysicalDisk");
                string[] insts = cat.GetInstanceNames();
                List<DiskTelemetry> discovered = new List<DiskTelemetry>();
                foreach (string inst in insts)
                {
                    if (inst == "_Total") continue;
                    DiskTelemetry dt = BuildDiskInfo(inst, diskModels, diskCaps, diskTypes);
                    discovered.Add(dt);
                }
                discovered.Sort(delegate(DiskTelemetry a, DiskTelemetry b) { return a.DiskIndex.CompareTo(b.DiskIndex); });
                lock (_lock)
                {
                    foreach (DiskTelemetry dt in discovered)
                    {
                        DiskTelemetry existing = _disks.FirstOrDefault(x => x.InstanceName == dt.InstanceName);
                        if (existing != null)
                        {
                            existing.Model = dt.Model;
                            existing.DiskType = dt.DiskType;
                            existing.CapacityGB = dt.CapacityGB;
                            existing.FormattedGB = dt.FormattedGB;
                            existing.IsSystemDisk = dt.IsSystemDisk;
                            existing.HasPageFile = dt.HasPageFile;
                        }
                        else
                        {
                            _disks.Add(dt);
                        }
                    }
                    _disks.Sort(delegate(DiskTelemetry a, DiskTelemetry b) { return a.DiskIndex.CompareTo(b.DiskIndex); });
                }
            }
            catch { }

            // 4. GPU Hardware Specs
            try
            {
                using (ManagementObjectSearcher s = new ManagementObjectSearcher("SELECT Name, DriverVersion, DriverDate, AdapterRAM, PNPDeviceID FROM Win32_VideoController"))
                {
                    foreach (ManagementObject o in s.Get())
                    {
                        string name = (Convert.ToString(o["Name"]) ?? "").Trim();
                        if (string.IsNullOrEmpty(name)) continue;
                        if (name.IndexOf("Basic", StringComparison.OrdinalIgnoreCase) >= 0 && _gpu.Name != "Integrated Graphics")
                            continue;

                        _gpu.Name = name;
                        _gpu.DriverVersion = Convert.ToString(o["DriverVersion"]) ?? "N/A";
                        string rawDate = Convert.ToString(o["DriverDate"]) ?? "";
                        if (rawDate.Length >= 8)
                        {
                            _gpu.DriverDate = string.Format("{0}/{1}/{2}",
                                rawDate.Substring(4, 2), rawDate.Substring(6, 2), rawDate.Substring(0, 4));
                        }
                        if (o["AdapterRAM"] != null)
                        {
                            double mb = Convert.ToDouble(o["AdapterRAM"]) / (1024.0 * 1024.0);
                            // Integrated Intel GPUs report 1024MB AdapterRAM in WMI while WDDM reports ~128MB dedicated + half RAM shared
                            _gpu.DedicatedTotalMB = (name.IndexOf("Intel", StringComparison.OrdinalIgnoreCase) >= 0) ? 128.0 : mb;
                        }
                        break;
                    }
                }
            }
            catch { }

            QueryWifiSsid();
        }

        private DiskTelemetry BuildDiskInfo(string inst, Dictionary<int, string> models, Dictionary<int, double> caps, Dictionary<int, string> types)
        {
            DiskTelemetry dt = new DiskTelemetry();
            dt.InstanceName = inst;
            string[] parts = inst.Split(new char[] { ' ' }, 2);
            int idx = 0;
            int.TryParse(parts[0], out idx);
            dt.DiskIndex = idx;
            string letters = parts.Length > 1 ? parts[1].Trim() : "";
            dt.DisplayTitle = string.IsNullOrEmpty(letters)
                ? "Disk " + idx
                : string.Format("Disk {0} ({1})", idx, letters);

            if (models.ContainsKey(idx)) dt.Model = models[idx];
            if (caps.ContainsKey(idx)) dt.CapacityGB = caps[idx];
            if (types.ContainsKey(idx)) dt.DiskType = types[idx];

            string sysDrive = Path.GetPathRoot(Environment.SystemDirectory).TrimEnd('\\'); // "C:"
            dt.IsSystemDisk = letters.IndexOf(sysDrive, StringComparison.OrdinalIgnoreCase) >= 0;

            double formatted = 0;
            bool pageFile = false;
            foreach (string token in letters.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                try
                {
                    DriveInfo di = new DriveInfo(token + "\\");
                    if (di.IsReady)
                    {
                        formatted += di.TotalSize / (1024.0 * 1024.0 * 1024.0);
                        if (File.Exists(token + "\\pagefile.sys")) pageFile = true;
                    }
                }
                catch { }
            }
            dt.FormattedGB = formatted > 0 ? formatted : dt.CapacityGB;
            dt.HasPageFile = pageFile || dt.IsSystemDisk;
            return dt;
        }

        private void QueryWifiSsid()
        {
            try
            {
                if ((DateTime.UtcNow - _lastWifiQuery).TotalSeconds < 15) return;
                _lastWifiQuery = DateTime.UtcNow;

                ProcessStartInfo psi = new ProcessStartInfo("netsh.exe", "wlan show interfaces");
                psi.CreateNoWindow = true;
                psi.UseShellExecute = false;
                psi.RedirectStandardOutput = true;
                using (Process p = Process.Start(psi))
                {
                    if (p != null)
                    {
                        string output = p.StandardOutput.ReadToEnd();
                        p.WaitForExit(1000);
                        Match m = Regex.Match(output, @"^\s*SSID\s*:\s*(.+)$", RegexOptions.Multiline);
                        if (m.Success) _cachedWifiSsid = m.Groups[1].Value.Trim();
                        else _cachedWifiSsid = "";
                    }
                }
            }
            catch { }
        }

        private void PollCallback(object state)
        {
            if (_disposed || _paused || _polling) return;
            _polling = true;
            try
            {
                TelemetrySnapshot snap = CollectSnapshot();
                LatestSnapshot = snap;
                Action<TelemetrySnapshot> handler = OnSnapshot;
                if (handler != null) handler(snap);
            }
            catch { }
            finally
            {
                _polling = false;
            }
        }

        private TelemetrySnapshot CollectSnapshot()
        {
            _tickCount++;

            if (_pdhQuery != IntPtr.Zero)
                NativeApi.PdhCollectQueryData(_pdhQuery);

            // 1. CPU Metrics
            double cpuPct = 0, cpuKern = 0, actualMhz = 0, nomMhz = 0, perfPct = 0;
            NativeApi.TryReadPdhDouble(_cCpuUtil, out cpuPct);
            NativeApi.TryReadPdhDouble(_cCpuKernel, out cpuKern);
            NativeApi.TryReadPdhDouble(_cCpuActualFreq, out actualMhz);
            NativeApi.TryReadPdhDouble(_cCpuNominalFreq, out nomMhz);
            NativeApi.TryReadPdhDouble(_cCpuPerfPct, out perfPct);

            cpuPct = Clamp(cpuPct, 0, 100);
            cpuKern = Clamp(cpuKern, 0, cpuPct);

            double stdMhz = (nomMhz > 0 && perfPct > 0) ? (nomMhz * perfPct / 100.0) : (_cpuBaseGHz * 1000.0);
            if (actualMhz < 100) actualMhz = stdMhz;

            _cpuHist.Push(cpuPct);
            _cpuKernHist.Push(cpuKern);

            // Per-core logical processors
            List<KeyValuePair<string, double>> coreVals = NativeApi.ReadPdhArray(_cCpuCores);
            Dictionary<int, double> parsedCores = new Dictionary<int, double>();
            foreach (KeyValuePair<string, double> kv in coreVals)
            {
                if (kv.Key.Contains("_Total")) continue;
                int comma = kv.Key.IndexOf(',');
                if (comma >= 0)
                {
                    int node = 0, core = 0;
                    int.TryParse(kv.Key.Substring(0, comma), out node);
                    if (int.TryParse(kv.Key.Substring(comma + 1), out core))
                    {
                        int flatIdx = node * _logicalProcs + core;
                        if (flatIdx >= 0 && flatIdx < _coreHists.Count)
                            parsedCores[flatIdx] = Clamp(kv.Value, 0, 100);
                    }
                }
            }
            for (int i = 0; i < _coreHists.Count; i++)
            {
                double v = parsedCores.ContainsKey(i) ? parsedCores[i] : cpuPct;
                _coreCurrents[i] = v;
                _coreHists[i].Push(v);
            }

            // 2. Memory & Kernel Performance Info
            NativeApi.MEMORYSTATUSEX ms = new NativeApi.MEMORYSTATUSEX();
            NativeApi.GlobalMemoryStatusEx(ms);

            double totalGB = ms.ullTotalPhys / (1024.0 * 1024.0 * 1024.0);
            double availGB = ms.ullAvailPhys / (1024.0 * 1024.0 * 1024.0);
            double usedGB = Math.Max(0, totalGB - availGB);
            double memPct = totalGB > 0 ? Clamp((usedGB / totalGB) * 100.0, 0, 100) : ms.dwMemoryLoad;
            _memHist.Push(memPct);

            int procs = 0, threads = 0, handles = 0;
            double commitGB = 0, commitLimGB = 0, cachedGB = 0, pagedMB = 0, nonPagedMB = 0;
            NativeApi.PERFORMANCE_INFORMATION pi;
            if (NativeApi.TryGetPerformanceInfo(out pi))
            {
                double page = (double)pi.PageSize.ToUInt64();
                procs = (int)pi.ProcessCount;
                threads = (int)pi.ThreadCount;
                handles = (int)pi.HandleCount;
                commitGB = (pi.CommitTotal.ToUInt64() * page) / (1024.0 * 1024.0 * 1024.0);
                commitLimGB = (pi.CommitLimit.ToUInt64() * page) / (1024.0 * 1024.0 * 1024.0);
                cachedGB = (pi.SystemCache.ToUInt64() * page) / (1024.0 * 1024.0 * 1024.0);
                pagedMB = (pi.KernelPaged.ToUInt64() * page) / (1024.0 * 1024.0);
                nonPagedMB = (pi.KernelNonpaged.ToUInt64() * page) / (1024.0 * 1024.0);
            }

            double modBytes = 0, stNorm = 0, stCore = 0, stRes = 0, freeBytes = 0;
            NativeApi.TryReadPdhDouble(_cMemModified, out modBytes);
            NativeApi.TryReadPdhDouble(_cMemStandbyNorm, out stNorm);
            NativeApi.TryReadPdhDouble(_cMemStandbyCore, out stCore);
            NativeApi.TryReadPdhDouble(_cMemStandbyRes, out stRes);
            NativeApi.TryReadPdhDouble(_cMemFree, out freeBytes);
            double standbyMB = (stNorm + stCore + stRes) / (1024.0 * 1024.0);
            double modifiedMB = modBytes / (1024.0 * 1024.0);
            double freeMB = freeBytes / (1024.0 * 1024.0);
            if (standbyMB + modifiedMB > 0)
                cachedGB = (standbyMB + modifiedMB) / 1024.0;

            // 3. Physical Disks
            Dictionary<string, double> dTime = ToDict(NativeApi.ReadPdhArray(_cDiskTime));
            Dictionary<string, double> dResp = ToDict(NativeApi.ReadPdhArray(_cDiskResp));
            Dictionary<string, double> dRead = ToDict(NativeApi.ReadPdhArray(_cDiskRead));
            Dictionary<string, double> dWrite = ToDict(NativeApi.ReadPdhArray(_cDiskWrite));

            List<DiskTelemetry> diskCopy;
            lock (_lock)
            {
                // Auto-register any disk seen in PDH not yet in _disks
                foreach (string inst in dTime.Keys)
                {
                    if (inst == "_Total") continue;
                    if (!_disks.Any(x => x.InstanceName == inst))
                    {
                        _disks.Add(BuildDiskInfo(inst, new Dictionary<int, string>(), new Dictionary<int, double>(), new Dictionary<int, string>()));
                        _disks.Sort(delegate(DiskTelemetry a, DiskTelemetry b) { return a.DiskIndex.CompareTo(b.DiskIndex); });
                    }
                }

                foreach (DiskTelemetry d in _disks)
                {
                    double t = dTime.ContainsKey(d.InstanceName) ? Clamp(dTime[d.InstanceName], 0, 100) : 0;
                    double r = dResp.ContainsKey(d.InstanceName) ? Math.Max(0, dResp[d.InstanceName] * 1000.0) : 0;
                    double rb = dRead.ContainsKey(d.InstanceName) ? Math.Max(0, dRead[d.InstanceName]) : 0;
                    double wb = dWrite.ContainsKey(d.InstanceName) ? Math.Max(0, dWrite[d.InstanceName]) : 0;

                    d.ActivePercent = t;
                    d.AvgResponseMs = r;
                    d.ReadBytesPerSec = rb;
                    d.WriteBytesPerSec = wb;
                    d.ActiveHistory.Push(t);
                    d.ReadHistory.Push(rb);
                    d.WriteHistory.Push(wb);
                }
                diskCopy = new List<DiskTelemetry>(_disks);
            }

            // 4. Network Interfaces
            double elapsedSec = Math.Max(0.1, _netWatch.Elapsed.TotalSeconds);
            _netWatch.Restart();

            Dictionary<string, NetworkInterface> liveNics = new Dictionary<string, NetworkInterface>();
            try
            {
                foreach (NetworkInterface nic in NetworkInterface.GetAllNetworkInterfaces())
                    liveNics[nic.Id] = nic;
            }
            catch { }

            if (_tickCount % 15 == 0)
                ThreadPool.QueueUserWorkItem(delegate { QueryWifiSsid(); });

            List<NetTelemetry> netCopy;
            lock (_lock)
            {
                foreach (NetTelemetry nt in _networks)
                {
                    NetworkInterface nic;
                    if (liveNics.TryGetValue(nt.Id, out nic))
                    {
                        nt.IsUp = nic.OperationalStatus == OperationalStatus.Up;
                        nt.Status = nic.OperationalStatus.ToString();
                        nt.LinkSpeedBps = nic.Speed > 0 ? nic.Speed : 0;
                        if (nt.IsWifi) nt.Ssid = _cachedWifiSsid;
                        if (_tickCount % 5 == 0 || string.IsNullOrEmpty(nt.IPv4))
                            ReadNicAddresses(nic, nt);

                        try
                        {
                            IPInterfaceStatistics st = nic.GetIPStatistics();
                            long curS = st.BytesSent;
                            long curR = st.BytesReceived;
                            if (nt.HasPrev)
                            {
                                double dS = Math.Max(0, curS - nt.PrevBytesSent);
                                double dR = Math.Max(0, curR - nt.PrevBytesRecv);
                                nt.SendBitsPerSec = (dS * 8.0) / elapsedSec;
                                nt.RecvBitsPerSec = (dR * 8.0) / elapsedSec;
                            }
                            nt.PrevBytesSent = curS;
                            nt.PrevBytesRecv = curR;
                            nt.HasPrev = true;
                        }
                        catch
                        {
                            nt.SendBitsPerSec = 0;
                            nt.RecvBitsPerSec = 0;
                        }
                    }
                    else
                    {
                        nt.SendBitsPerSec = 0;
                        nt.RecvBitsPerSec = 0;
                    }

                    nt.SendHistory.Push(nt.SendBitsPerSec);
                    nt.RecvHistory.Push(nt.RecvBitsPerSec);

                    // Compute smooth Task Manager-style discrete Y-axis scale
                    double peak = Math.Max(MaxArr(nt.SendHistory.Snapshot()), MaxArr(nt.RecvHistory.Snapshot()));
                    nt.GraphScaleBps = ChooseNetworkScale(peak);
                }
                netCopy = new List<NetTelemetry>(_networks);
            }

            // 5. GPU Engines & Memory via PDH
            List<KeyValuePair<string, double>> gEngs = NativeApi.ReadPdhArray(_cGpuEng);
            double sum3d = 0, sumCopy = 0, sumDec = 0, sumVp = 0;
            foreach (KeyValuePair<string, double> kv in gEngs)
            {
                double v = kv.Value;
                if (v <= 0 || v > 100) continue;
                string k = kv.Key;
                if (k.EndsWith("engtype_3D")) sum3d += v;
                else if (k.EndsWith("engtype_Copy")) sumCopy += v;
                else if (k.EndsWith("engtype_VideoDecode")) sumDec += v;
                else if (k.EndsWith("engtype_VideoProcessing")) sumVp += v;
            }
            _gpu.Eng3D = Clamp(sum3d, 0, 100);
            _gpu.EngCopy = Clamp(sumCopy, 0, 100);
            _gpu.EngVideoDecode = Clamp(sumDec, 0, 100);
            _gpu.EngVideoProcess = Clamp(sumVp, 0, 100);
            _gpu.OverallPercent = Math.Max(Math.Max(_gpu.Eng3D, _gpu.EngCopy), Math.Max(_gpu.EngVideoDecode, _gpu.EngVideoProcess));

            double maxDed = 0, maxSh = 0;
            foreach (KeyValuePair<string, double> kv in NativeApi.ReadPdhArray(_cGpuDedMem))
                if (kv.Value > maxDed) maxDed = kv.Value;
            foreach (KeyValuePair<string, double> kv in NativeApi.ReadPdhArray(_cGpuShMem))
                if (kv.Value > maxSh) maxSh = kv.Value;

            _gpu.DedicatedUsedMB = maxDed / (1024.0 * 1024.0);
            _gpu.SharedUsedMB = maxSh / (1024.0 * 1024.0);
            double shPct = _gpu.SharedTotalMB > 0 ? Clamp((_gpu.SharedUsedMB / _gpu.SharedTotalMB) * 100.0, 0, 100) : 0;

            _gpu.OverallHistory.Push(_gpu.OverallPercent);
            _gpu.Eng3DHistory.Push(_gpu.Eng3D);
            _gpu.EngCopyHistory.Push(_gpu.EngCopy);
            _gpu.EngDecodeHistory.Push(_gpu.EngVideoDecode);
            _gpu.EngProcessHistory.Push(_gpu.EngVideoProcess);
            _gpu.SharedMemHistory.Push(shPct);

            // 6. Power Plan & Battery
            Guid activePlan = PowerManager.GetActivePlanGuid();
            string activePlanName = activePlan != Guid.Empty ? PowerManager.GetPlanName(activePlan) : "Default";
            BatteryStatusInfo bat = PowerManager.GetBatteryStatus();

            // Build immutable snapshot
            TelemetrySnapshot snap = new TelemetrySnapshot();
            snap.TickCount = _tickCount;
            snap.CpuName = _cpuName;
            snap.CpuPercent = cpuPct;
            snap.CpuKernelPercent = cpuKern;
            snap.CpuActualMHz = actualMhz;
            snap.CpuStandardMHz = stdMhz;
            snap.CpuBaseGHz = _cpuBaseGHz;
            snap.Sockets = _sockets;
            snap.Cores = _cores;
            snap.LogicalProcessors = _logicalProcs;
            snap.Virtualization = _virtualization;
            snap.L1Cache = _l1Cache;
            snap.L2Cache = _l2Cache;
            snap.L3Cache = _l3Cache;
            snap.ProcessCount = procs;
            snap.ThreadCount = threads;
            snap.HandleCount = handles;
            snap.Uptime = TimeSpan.FromMilliseconds(NativeApi.GetTickCount64());

            snap.CpuHistory = _cpuHist.Snapshot();
            snap.CpuKernelHistory = _cpuKernHist.Snapshot();
            snap.CoreHistories = new List<double[]>();
            for (int i = 0; i < _coreHists.Count; i++)
                snap.CoreHistories.Add(_coreHists[i].Snapshot());
            snap.CoreCurrents = (double[])_coreCurrents.Clone();

            snap.MemTotalGB = totalGB;
            snap.MemInstalledGB = _memInstalledGB > 0 ? _memInstalledGB : totalGB;
            snap.MemUsedGB = usedGB;
            snap.MemAvailGB = availGB;
            snap.MemPercent = memPct;
            snap.MemCommittedGB = commitGB;
            snap.MemCommitLimitGB = commitLimGB;
            snap.MemCachedGB = cachedGB;
            snap.MemPagedPoolMB = pagedMB;
            snap.MemNonPagedPoolMB = nonPagedMB;
            snap.MemModifiedMB = modifiedMB;
            snap.MemStandbyMB = standbyMB;
            snap.MemFreeMB = freeMB;
            snap.MemSpeedText = _memSpeedText;
            snap.MemSlotsText = _memSlotsText;
            snap.MemFormFactor = _memFormFactor;
            snap.MemHwReservedText = _memHwReservedText;
            snap.MemHistory = _memHist.Snapshot();

            snap.Disks = diskCopy;
            snap.Networks = netCopy;
            snap.Gpu = _gpu;
            snap.Battery = bat;
            snap.ActivePlanGuid = activePlan;
            snap.ActivePlanName = activePlanName;

            return snap;
        }

        private static Dictionary<string, double> ToDict(List<KeyValuePair<string, double>> items)
        {
            Dictionary<string, double> d = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
            foreach (KeyValuePair<string, double> kv in items)
                d[kv.Key] = kv.Value;
            return d;
        }

        private static double MaxArr(double[] arr)
        {
            double m = 0;
            for (int i = 0; i < arr.Length; i++)
                if (arr[i] > m) m = arr[i];
            return m;
        }

        public static double ChooseNetworkScale(double peakBps)
        {
            double[] steps = new double[]
            {
                100000.0,       // 100 Kbps
                500000.0,       // 500 Kbps
                1000000.0,      // 1 Mbps
                2500000.0,      // 2.5 Mbps
                5000000.0,      // 5 Mbps
                10000000.0,     // 10 Mbps
                25000000.0,     // 25 Mbps
                50000000.0,     // 50 Mbps
                100000000.0,    // 100 Mbps
                250000000.0,    // 250 Mbps
                500000000.0,    // 500 Mbps
                1000000000.0,   // 1 Gbps
                10000000000.0   // 10 Gbps
            };
            for (int i = 0; i < steps.Length; i++)
                if (peakBps <= steps[i] * 0.9) return steps[i];
            return steps[steps.Length - 1];
        }

        public static string FormatBitsPerSec(double bps)
        {
            if (bps < 1000.0) return string.Format("{0:0} bps", bps);
            if (bps < 1000000.0) return string.Format("{0:0.0} Kbps", bps / 1000.0);
            if (bps < 1000000000.0) return string.Format("{0:0.0} Mbps", bps / 1000000.0);
            return string.Format("{0:0.00} Gbps", bps / 1000000000.0);
        }

        public static string FormatBytesPerSec(double bytesSec)
        {
            if (bytesSec < 1024.0) return string.Format("{0:0} B/s", bytesSec);
            if (bytesSec < 1024.0 * 1024.0) return string.Format("{0:0.0} KB/s", bytesSec / 1024.0);
            if (bytesSec < 1024.0 * 1024.0 * 1024.0) return string.Format("{0:0.0} MB/s", bytesSec / (1024.0 * 1024.0));
            return string.Format("{0:0.00} GB/s", bytesSec / (1024.0 * 1024.0 * 1024.0));
        }

        public static string FormatCacheKB(double kb)
        {
            if (kb >= 1024.0) return string.Format("{0:0.0} MB", kb / 1024.0);
            return string.Format("{0:0} KB", kb);
        }

        private static double Clamp(double v, double min, double max)
        {
            if (v < min) return min;
            if (v > max) return max;
            return v;
        }

        public void Dispose()
        {
            _disposed = true;
            if (_timer != null) { _timer.Dispose(); _timer = null; }
            if (_pdhQuery != IntPtr.Zero)
            {
                try { NativeApi.PdhCloseQuery(_pdhQuery); } catch { }
                _pdhQuery = IntPtr.Zero;
            }
        }
    }
}
