using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;

namespace TaskManagerPro
{
    public class ProcessRowItem
    {
        public int Pid { get; set; }
        public string Name { get; set; }
        public string DisplayName { get; set; }
        public string Category { get; set; }
        public string Status { get; set; }
        public double CpuPercent { get; set; }
        public double MemoryMB { get; set; }
        public double DiskMBps { get; set; }
        public int Threads { get; set; }
        public int Handles { get; set; }
        public string ExePath { get; set; }
        public bool IsEfficiencyMode { get; set; }

        public string CpuText { get { return string.Format("{0:0.0}%", CpuPercent); } }
        public string MemoryText { get { return string.Format("{0:0.0} MB", MemoryMB); } }
        public string DiskText { get { return string.Format("{0:0.0} MB/s", DiskMBps); } }

        public Brush CpuCellBg { get { return HeatBrush(CpuPercent, 5, 25, 55); } }
        public Brush MemCellBg { get { return HeatBrush(MemoryMB, 250, 700, 1600); } }
        public Brush DiskCellBg { get { return HeatBrush(DiskMBps, 0.5, 5.0, 25.0); } }
        public Brush StatusFg { get { return IsEfficiencyMode ? Theme.PowerEco : Theme.TextSecondary; } }

        private static Brush HeatBrush(double val, double low, double mid, double high)
        {
            if (val >= high) return Theme.Brush(Color.FromArgb(0x66, 0xD9, 0x77, 0x06));
            if (val >= mid) return Theme.Brush(Color.FromArgb(0x42, 0xD9, 0x77, 0x06));
            if (val >= low) return Theme.Brush(Color.FromArgb(0x24, 0xD9, 0x77, 0x06));
            return Brushes.Transparent;
        }
    }

    public class ProcessesView : Grid
    {
        public event Action RequestRunNewTask;
        public event Action<int> RequestGoToDetails;

        private TextBox _txtSearch;
        private TextBlock _lblCount;
        private Button _btnEndTask;
        private Button _btnEffMode;
        private DataGrid _grid;

        private TextBlock _hdrCpu;
        private TextBlock _hdrMem;
        private TextBlock _hdrDisk;

        private readonly Dictionary<int, TimeSpan> _prevCpu = new Dictionary<int, TimeSpan>();
        private readonly Dictionary<int, ulong> _prevIo = new Dictionary<int, ulong>();
        private readonly HashSet<int> _effModePids = new HashSet<int>();
        private DateTime _lastSampleTime = DateTime.UtcNow;

        private List<ProcessRowItem> _allItems = new List<ProcessRowItem>();
        private string _sortProp = "MemoryMB";
        private ListSortDirection _sortDir = ListSortDirection.Descending;
        private volatile bool _refreshing = false;
        private DateTime _lastRefreshUtc = DateTime.MinValue;

        public ProcessesView()
        {
            Background = Theme.BgWindow;
            RowDefinitions.Add(new RowDefinition { Height = new GridLength(50) });
            RowDefinitions.Add(new RowDefinition { Height = new GridLength(1) });
            RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            BuildTopBar();

            Border sep = new Border { Background = Theme.Brush(Color.FromRgb(0x2C, 0x2C, 0x2C)) };
            Grid.SetRow(sep, 1);
            Children.Add(sep);

            BuildGrid();
        }

        private void BuildTopBar()
        {
            Grid bar = new Grid { Margin = new Thickness(18, 0, 14, 0) };
            Grid.SetRow(bar, 0);
            bar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            bar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            bar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel left = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            left.Children.Add(new TextBlock
            {
                Text = "Processes",
                FontFamily = Theme.DisplayFont,
                FontSize = 16,
                FontWeight = FontWeights.SemiBold,
                Foreground = Theme.TextPrimary,
                VerticalAlignment = VerticalAlignment.Center
            });
            _lblCount = new TextBlock
            {
                Text = "",
                FontSize = 12,
                Foreground = Theme.TextMuted,
                Margin = new Thickness(12, 2, 0, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            left.Children.Add(_lblCount);
            Grid.SetColumn(left, 0);
            bar.Children.Add(left);

            // Search box in center
            Grid searchWrap = new Grid
            {
                MaxWidth = 310,
                Height = 30,
                Margin = new Thickness(16, 0, 16, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            _txtSearch = new TextBox
            {
                Padding = new Thickness(26, 4, 8, 4),
                ToolTip = "Filter by process name, window title, or PID"
            };
            _txtSearch.TextChanged += delegate { ApplyFilterAndSort(); };
            TextBlock searchIcon = new TextBlock
            {
                Text = "\uE721",
                FontFamily = Theme.IconFont,
                FontSize = 12,
                Foreground = Theme.TextMuted,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(9, 0, 0, 0),
                IsHitTestVisible = false
            };
            TextBlock placeholder = new TextBlock
            {
                Text = "Search name or PID...",
                FontSize = 12,
                Foreground = Theme.TextMuted,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(29, 0, 0, 0),
                IsHitTestVisible = false
            };
            _txtSearch.TextChanged += delegate
            {
                placeholder.Visibility = string.IsNullOrEmpty(_txtSearch.Text) ? Visibility.Visible : Visibility.Collapsed;
            };
            searchWrap.Children.Add(_txtSearch);
            searchWrap.Children.Add(searchIcon);
            searchWrap.Children.Add(placeholder);
            Grid.SetColumn(searchWrap, 1);
            bar.Children.Add(searchWrap);

            // Action Buttons on right (matching Windows 11 Task Manager!)
            StackPanel btns = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

            Button btnRun = MakeToolbarBtn("\uE710", "Run new task");
            btnRun.Click += delegate { if (RequestRunNewTask != null) RequestRunNewTask(); };
            btns.Children.Add(btnRun);

            _btnEndTask = MakeToolbarBtn("\uE711", "End task");
            _btnEndTask.IsEnabled = false;
            _btnEndTask.Click += delegate { EndSelectedProcess(false); };
            btns.Children.Add(_btnEndTask);

            _btnEffMode = MakeToolbarBtn("\uE945", "Efficiency mode");
            _btnEffMode.IsEnabled = false;
            _btnEffMode.Click += delegate { ToggleEfficiencyMode(); };
            btns.Children.Add(_btnEffMode);

            Grid.SetColumn(btns, 2);
            bar.Children.Add(btns);

            Children.Add(bar);
        }

        private Button MakeToolbarBtn(string iconGlyph, string label)
        {
            Button b = new Button
            {
                Style = (Style)Application.Current.FindResource("ToolbarButton"),
                Margin = new Thickness(2, 0, 2, 0)
            };
            StackPanel sp = new StackPanel { Orientation = Orientation.Horizontal };
            sp.Children.Add(new TextBlock
            {
                Text = iconGlyph,
                FontFamily = Theme.IconFont,
                FontSize = 12.5,
                Foreground = Theme.TextPrimary,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 6, 0)
            });
            sp.Children.Add(new TextBlock
            {
                Text = label,
                FontSize = 12.5,
                Foreground = Theme.TextPrimary,
                VerticalAlignment = VerticalAlignment.Center
            });
            b.Content = sp;
            return b;
        }

        private void BuildGrid()
        {
            _grid = new DataGrid();
            VirtualizingPanel.SetIsVirtualizing(_grid, true);
            VirtualizingPanel.SetVirtualizationMode(_grid, VirtualizationMode.Recycling);
            Grid.SetRow(_grid, 2);

            _grid.SelectionChanged += delegate
            {
                bool has = _grid.SelectedItem is ProcessRowItem;
                _btnEndTask.IsEnabled = has;
                _btnEffMode.IsEnabled = has;
            };

            _grid.Sorting += OnGridSorting;

            // Columns matching Windows 11 Task Manager!
            DataGridTextColumn colName = new DataGridTextColumn
            {
                Header = "Name",
                Binding = new Binding("DisplayName"),
                SortMemberPath = "DisplayName",
                Width = new DataGridLength(2.2, DataGridLengthUnitType.Star)
            };
            _grid.Columns.Add(colName);

            DataGridTextColumn colCat = new DataGridTextColumn
            {
                Header = "Type",
                Binding = new Binding("Category"),
                SortMemberPath = "Category",
                Width = new DataGridLength(110)
            };
            _grid.Columns.Add(colCat);

            DataGridTextColumn colStatus = new DataGridTextColumn
            {
                Header = "Status",
                Binding = new Binding("Status"),
                SortMemberPath = "Status",
                Width = new DataGridLength(110)
            };
            Style stStyle = new Style(typeof(TextBlock));
            stStyle.Setters.Add(new Setter(TextBlock.ForegroundProperty, new Binding("StatusFg")));
            colStatus.ElementStyle = stStyle;
            _grid.Columns.Add(colStatus);

            _hdrCpu = new TextBlock { Text = "CPU\n0%", TextAlignment = TextAlignment.Right };
            _grid.Columns.Add(MakeHeatColumn(_hdrCpu, "CpuText", "CpuPercent", "CpuCellBg", 92));

            _hdrMem = new TextBlock { Text = "Memory\n0%", TextAlignment = TextAlignment.Right };
            _grid.Columns.Add(MakeHeatColumn(_hdrMem, "MemoryText", "MemoryMB", "MemCellBg", 112));

            _hdrDisk = new TextBlock { Text = "Disk\n0%", TextAlignment = TextAlignment.Right };
            _grid.Columns.Add(MakeHeatColumn(_hdrDisk, "DiskText", "DiskMBps", "DiskCellBg", 100));

            DataGridTextColumn colPid = new DataGridTextColumn
            {
                Header = "PID",
                Binding = new Binding("Pid"),
                SortMemberPath = "Pid",
                Width = new DataGridLength(72)
            };
            _grid.Columns.Add(colPid);

            DataGridTextColumn colThr = new DataGridTextColumn
            {
                Header = "Threads",
                Binding = new Binding("Threads"),
                SortMemberPath = "Threads",
                Width = new DataGridLength(72)
            };
            _grid.Columns.Add(colThr);

            // Context Menu
            ContextMenu cm = new ContextMenu();
            MenuItem miEnd = new MenuItem { Header = "End task" };
            miEnd.Click += delegate { EndSelectedProcess(false); };
            MenuItem miTree = new MenuItem { Header = "End process tree" };
            miTree.Click += delegate { EndSelectedProcess(true); };
            MenuItem miEff = new MenuItem { Header = "Toggle Efficiency mode" };
            miEff.Click += delegate { ToggleEfficiencyMode(); };
            MenuItem miOpen = new MenuItem { Header = "Open file location" };
            miOpen.Click += delegate { OpenSelectedLocation(); };
            MenuItem miProp = new MenuItem { Header = "Properties" };
            miProp.Click += delegate { ShowSelectedProperties(); };
            MenuItem miDet = new MenuItem { Header = "Go to details" };
            miDet.Click += delegate
            {
                ProcessRowItem sel = _grid.SelectedItem as ProcessRowItem;
                if (sel != null && RequestGoToDetails != null) RequestGoToDetails(sel.Pid);
            };
            MenuItem miWeb = new MenuItem { Header = "Search online" };
            miWeb.Click += delegate
            {
                ProcessRowItem sel = _grid.SelectedItem as ProcessRowItem;
                if (sel != null)
                {
                    try { Process.Start("https://www.google.com/search?q=" + Uri.EscapeDataString(sel.Name + ".exe windows process")); }
                    catch { }
                }
            };

            cm.Items.Add(miEnd);
            cm.Items.Add(miTree);
            cm.Items.Add(new Separator());
            cm.Items.Add(miEff);
            cm.Items.Add(new Separator());
            cm.Items.Add(miDet);
            cm.Items.Add(miOpen);
            cm.Items.Add(miProp);
            cm.Items.Add(miWeb);
            _grid.ContextMenu = cm;

            Children.Add(_grid);
        }

        private DataGridTemplateColumn MakeHeatColumn(object header, string textProp, string sortProp, string bgProp, double width)
        {
            DataGridTemplateColumn col = new DataGridTemplateColumn
            {
                Header = header,
                SortMemberPath = sortProp,
                Width = new DataGridLength(width)
            };
            DataTemplate dt = new DataTemplate();
            FrameworkElementFactory bd = new FrameworkElementFactory(typeof(Border));
            bd.SetBinding(Border.BackgroundProperty, new Binding(bgProp));
            bd.SetValue(Border.PaddingProperty, new Thickness(6, 3, 8, 3));
            bd.SetValue(Border.MarginProperty, new Thickness(-8, -4, -8, -4));

            FrameworkElementFactory tb = new FrameworkElementFactory(typeof(TextBlock));
            tb.SetBinding(TextBlock.TextProperty, new Binding(textProp));
            tb.SetValue(TextBlock.HorizontalAlignmentProperty, HorizontalAlignment.Right);
            tb.SetValue(TextBlock.VerticalAlignmentProperty, VerticalAlignment.Center);
            bd.AppendChild(tb);

            dt.VisualTree = bd;
            col.CellTemplate = dt;
            return col;
        }

        private void OnGridSorting(object sender, DataGridSortingEventArgs e)
        {
            e.Handled = true;
            string prop = e.Column.SortMemberPath;
            if (string.IsNullOrEmpty(prop)) return;
            if (_sortProp == prop)
                _sortDir = (_sortDir == ListSortDirection.Descending) ? ListSortDirection.Ascending : ListSortDirection.Descending;
            else
            {
                _sortProp = prop;
                _sortDir = (prop == "DisplayName" || prop == "Category" || prop == "Status")
                    ? ListSortDirection.Ascending : ListSortDirection.Descending;
            }
            ApplyFilterAndSort();
        }

        public void UpdateHeaderTotals(TelemetrySnapshot snap)
        {
            if (snap == null) return;
            _hdrCpu.Text = string.Format("CPU\n{0:0}%", snap.CpuPercent);
            _hdrMem.Text = string.Format("Memory\n{0:0}%", snap.MemPercent);
            double maxDisk = snap.Disks.Count > 0 ? snap.Disks.Max(d => d.ActivePercent) : 0;
            _hdrDisk.Text = string.Format("Disk\n{0:0}%", maxDisk);

            if (IsVisible && (DateTime.UtcNow - _lastRefreshUtc).TotalMilliseconds >= 1800)
                TriggerRefreshAsync();
        }

        public void TriggerRefreshAsync()
        {
            if (_refreshing) return;
            _refreshing = true;
            _lastRefreshUtc = DateTime.UtcNow;

            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    List<ProcessRowItem> list = SampleProcesses();
                    Dispatcher.BeginInvoke(new Action(delegate
                    {
                        _allItems = list;
                        ApplyFilterAndSort();
                        _lblCount.Text = string.Format("({0} running)", list.Count);
                    }));
                }
                catch { }
                finally
                {
                    _refreshing = false;
                }
            });
        }

        private List<ProcessRowItem> SampleProcesses()
        {
            DateTime now = DateTime.UtcNow;
            double elapsedMs = Math.Max(100.0, (now - _lastSampleTime).TotalMilliseconds);
            double elapsedSec = elapsedMs / 1000.0;
            _lastSampleTime = now;
            int coreCount = Math.Max(1, Environment.ProcessorCount);

            Process[] procs = Process.GetProcesses();
            HashSet<int> alivePids = new HashSet<int>();
            List<ProcessRowItem> rows = new List<ProcessRowItem>(procs.Length);

            foreach (Process p in procs)
            {
                try
                {
                    int pid = p.Id;
                    if (pid == 0) continue; // Skip System Idle Process
                    alivePids.Add(pid);

                    string name = p.ProcessName;
                    string winTitle = "";
                    bool hasWin = false;
                    try
                    {
                        hasWin = p.MainWindowHandle != IntPtr.Zero;
                        if (hasWin) winTitle = (p.MainWindowTitle ?? "").Trim();
                    }
                    catch { }

                    double memMB = p.WorkingSet64 / (1024.0 * 1024.0);
                    int handles = 0;
                    int threads = 0;
                    try { handles = p.HandleCount; } catch { }
                    try { threads = p.Threads.Count; } catch { }

                    // Delta CPU %
                    double cpuPct = 0.0;
                    try
                    {
                        TimeSpan curCpu = p.TotalProcessorTime;
                        TimeSpan prevCpu;
                        if (_prevCpu.TryGetValue(pid, out prevCpu))
                        {
                            double deltaMs = (curCpu - prevCpu).TotalMilliseconds;
                            if (deltaMs > 0)
                                cpuPct = Math.Min(100.0, (deltaMs / (elapsedMs * coreCount)) * 100.0);
                        }
                        _prevCpu[pid] = curCpu;
                    }
                    catch { }

                    // Delta Disk I/O MB/s via GetProcessIoCounters
                    double diskMBps = 0.0;
                    try
                    {
                        IntPtr h = NativeApi.OpenProcess(NativeApi.PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
                        if (h != IntPtr.Zero)
                        {
                            try
                            {
                                NativeApi.IO_COUNTERS io;
                                if (NativeApi.GetProcessIoCounters(h, out io))
                                {
                                    ulong totalBytes = io.ReadTransferCount + io.WriteTransferCount;
                                    ulong prevBytes;
                                    if (_prevIo.TryGetValue(pid, out prevBytes) && totalBytes >= prevBytes)
                                    {
                                        diskMBps = ((totalBytes - prevBytes) / (1024.0 * 1024.0)) / elapsedSec;
                                    }
                                    _prevIo[pid] = totalBytes;
                                }
                            }
                            finally { NativeApi.CloseHandle(h); }
                        }
                    }
                    catch { }

                    bool isEff = _effModePids.Contains(pid);
                    if (!isEff)
                    {
                        try
                        {
                            if (p.BasePriority <= 4) isEff = true;
                        }
                        catch { }
                    }

                    string display = name;
                    if (!string.IsNullOrEmpty(winTitle) && winTitle.Length <= 42 && !winTitle.Equals(name, StringComparison.OrdinalIgnoreCase))
                        display = string.Format("{0} ({1})", name, winTitle);

                    ProcessRowItem row = new ProcessRowItem();
                    row.Pid = pid;
                    row.Name = name;
                    row.DisplayName = display;
                    row.Category = hasWin ? "App" : "Background";
                    row.IsEfficiencyMode = isEff;
                    row.Status = isEff ? "Efficiency mode" : "";
                    row.CpuPercent = cpuPct;
                    row.MemoryMB = memMB;
                    row.DiskMBps = diskMBps;
                    row.Threads = threads;
                    row.Handles = handles;
                    rows.Add(row);
                }
                catch { }
                finally
                {
                    p.Dispose();
                }
            }

            // Cleanup exited PIDs from delta dictionaries
            foreach (int oldPid in _prevCpu.Keys.Where(k => !alivePids.Contains(k)).ToList())
                _prevCpu.Remove(oldPid);
            foreach (int oldPid in _prevIo.Keys.Where(k => !alivePids.Contains(k)).ToList())
                _prevIo.Remove(oldPid);

            return rows;
        }

        private void ApplyFilterAndSort()
        {
            int selectedPid = -1;
            ProcessRowItem sel = _grid.SelectedItem as ProcessRowItem;
            if (sel != null) selectedPid = sel.Pid;

            string q = (_txtSearch.Text ?? "").Trim();
            IEnumerable<ProcessRowItem> seq = _allItems;
            if (!string.IsNullOrEmpty(q))
            {
                seq = seq.Where(x =>
                    x.DisplayName.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    x.Name.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    x.Pid.ToString().Contains(q));
            }

            List<ProcessRowItem> sorted = SortList(seq);
            _grid.ItemsSource = sorted;

            if (selectedPid > 0)
            {
                ProcessRowItem match = sorted.FirstOrDefault(x => x.Pid == selectedPid);
                if (match != null) _grid.SelectedItem = match;
            }
        }

        private List<ProcessRowItem> SortList(IEnumerable<ProcessRowItem> seq)
        {
            bool asc = _sortDir == ListSortDirection.Ascending;
            switch (_sortProp)
            {
                case "DisplayName": return asc ? seq.OrderBy(x => x.DisplayName).ToList() : seq.OrderByDescending(x => x.DisplayName).ToList();
                case "Category": return asc ? seq.OrderBy(x => x.Category).ThenByDescending(x => x.MemoryMB).ToList() : seq.OrderByDescending(x => x.Category).ThenByDescending(x => x.MemoryMB).ToList();
                case "Status": return asc ? seq.OrderBy(x => x.Status).ToList() : seq.OrderByDescending(x => x.Status).ToList();
                case "CpuPercent": return asc ? seq.OrderBy(x => x.CpuPercent).ToList() : seq.OrderByDescending(x => x.CpuPercent).ToList();
                case "DiskMBps": return asc ? seq.OrderBy(x => x.DiskMBps).ToList() : seq.OrderByDescending(x => x.DiskMBps).ToList();
                case "Pid": return asc ? seq.OrderBy(x => x.Pid).ToList() : seq.OrderByDescending(x => x.Pid).ToList();
                case "Threads": return asc ? seq.OrderBy(x => x.Threads).ToList() : seq.OrderByDescending(x => x.Threads).ToList();
                default: return asc ? seq.OrderBy(x => x.MemoryMB).ToList() : seq.OrderByDescending(x => x.MemoryMB).ToList();
            }
        }

        private void EndSelectedProcess(bool killTree)
        {
            ProcessRowItem sel = _grid.SelectedItem as ProcessRowItem;
            if (sel == null) return;

            string msg = killTree
                ? string.Format("End process tree for '{0}' (PID {1})?", sel.Name, sel.Pid)
                : string.Format("Do you want to end '{0}' (PID {1})?", sel.Name, sel.Pid);

            if (MessageBox.Show(msg, "Task Manager", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
                return;

            try
            {
                if (killTree)
                {
                    ProcessStartInfo psi = new ProcessStartInfo("taskkill.exe", "/PID " + sel.Pid + " /T /F");
                    psi.CreateNoWindow = true;
                    psi.UseShellExecute = false;
                    using (Process kp = Process.Start(psi))
                    {
                        if (kp != null) kp.WaitForExit(2000);
                    }
                }
                else
                {
                    using (Process p = Process.GetProcessById(sel.Pid))
                        p.Kill();
                }
                TriggerRefreshAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Unable to terminate process: " + ex.Message +
                    (NativeApi.IsAdministrator() ? "" : "\n\nTip: Try 'Restart as Administrator' in Settings for elevated system processes."),
                    "Task Manager", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ToggleEfficiencyMode()
        {
            ProcessRowItem sel = _grid.SelectedItem as ProcessRowItem;
            if (sel == null) return;

            bool target = !sel.IsEfficiencyMode;
            bool ok = NativeApi.SetProcessEfficiencyMode(sel.Pid, target);
            if (ok)
            {
                if (target) _effModePids.Add(sel.Pid);
                else _effModePids.Remove(sel.Pid);
                TriggerRefreshAsync();
            }
            else
            {
                MessageBox.Show("Could not change Efficiency mode for '" + sel.Name + "' (Access denied or protected system process).",
                    "Task Manager", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void OpenSelectedLocation()
        {
            ProcessRowItem sel = _grid.SelectedItem as ProcessRowItem;
            if (sel == null) return;
            string path = NativeApi.GetProcessImagePath(sel.Pid);
            if (!string.IsNullOrEmpty(path) && File.Exists(path))
                NativeApi.OpenFileLocation(path);
            else
                MessageBox.Show("Cannot access executable path for '" + sel.Name + "'.", "Task Manager", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void ShowSelectedProperties()
        {
            ProcessRowItem sel = _grid.SelectedItem as ProcessRowItem;
            if (sel == null) return;
            string path = NativeApi.GetProcessImagePath(sel.Pid);
            if (!string.IsNullOrEmpty(path) && File.Exists(path))
            {
                IntPtr hwnd = new WindowInteropHelper(Window.GetWindow(this)).Handle;
                NativeApi.ShowFileProperties(hwnd, path);
            }
        }
    }
}
