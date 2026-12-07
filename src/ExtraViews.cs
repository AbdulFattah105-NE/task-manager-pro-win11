using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Management;
using System.ServiceProcess;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.Win32;

namespace TaskManagerPro
{
    // ==================== DARK FLUENT DIALOGS ====================
    public static class SimpleDialogs
    {
        public static string ShowInput(Window owner, string title, string prompt, string defaultVal)
        {
            Window dlg = new Window
            {
                Title = title,
                Width = 420,
                Height = 180,
                WindowStartupLocation = owner != null ? WindowStartupLocation.CenterOwner : WindowStartupLocation.CenterScreen,
                Owner = owner,
                ResizeMode = ResizeMode.NoResize,
                Background = Theme.BgWindow,
                Foreground = Theme.TextPrimary,
                FontFamily = Theme.UiFont
            };
            dlg.SourceInitialized += delegate { NativeApi.ApplyWindows11DarkFrame(new WindowInteropHelper(dlg).Handle); };

            StackPanel sp = new StackPanel { Margin = new Thickness(18) };
            sp.Children.Add(new TextBlock { Text = prompt, FontSize = 12.5, Foreground = Theme.TextSecondary, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 10) });

            TextBox tb = new TextBox { Text = defaultVal ?? "", Margin = new Thickness(0, 0, 0, 16) };
            tb.SelectAll();
            sp.Children.Add(tb);

            string result = null;
            StackPanel btns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            Button bOk = new Button { Content = "OK", IsDefault = true, Style = (Style)Application.Current.FindResource("AccentButton"), Width = 86, Margin = new Thickness(0, 0, 8, 0) };
            Button bCancel = new Button { Content = "Cancel", IsCancel = true, Style = (Style)Application.Current.FindResource("FluentButton"), Width = 86 };
            bOk.Click += delegate { result = tb.Text; dlg.DialogResult = true; dlg.Close(); };
            btns.Children.Add(bOk);
            btns.Children.Add(bCancel);
            sp.Children.Add(btns);

            dlg.Content = sp;
            dlg.Loaded += delegate { tb.Focus(); };
            dlg.ShowDialog();
            return result;
        }

        public static void ShowRunNewTask(Window owner)
        {
            Window dlg = new Window
            {
                Title = "Create new task",
                Width = 440,
                Height = 220,
                WindowStartupLocation = owner != null ? WindowStartupLocation.CenterOwner : WindowStartupLocation.CenterScreen,
                Owner = owner,
                ResizeMode = ResizeMode.NoResize,
                Background = Theme.BgWindow,
                Foreground = Theme.TextPrimary,
                FontFamily = Theme.UiFont
            };
            dlg.SourceInitialized += delegate { NativeApi.ApplyWindows11DarkFrame(new WindowInteropHelper(dlg).Handle); };

            StackPanel sp = new StackPanel { Margin = new Thickness(18) };
            sp.Children.Add(new TextBlock
            {
                Text = "Type the name of a program, folder, document, or Internet resource, and Windows will open it for you.",
                FontSize = 12.5,
                Foreground = Theme.TextSecondary,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 12)
            });

            Grid row = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.Children.Add(new TextBlock { Text = "Open:", FontSize = 12.5, Foreground = Theme.TextPrimary, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0) });
            TextBox tb = new TextBox { Text = "" };
            Grid.SetColumn(tb, 1);
            row.Children.Add(tb);
            sp.Children.Add(row);

            CheckBox chkAdmin = new CheckBox { Content = "Create this task with administrative privileges.", Margin = new Thickness(46, 0, 0, 16) };
            sp.Children.Add(chkAdmin);

            StackPanel btns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            Button bOk = new Button { Content = "OK", IsDefault = true, Style = (Style)Application.Current.FindResource("AccentButton"), Width = 86, Margin = new Thickness(0, 0, 8, 0) };
            Button bCancel = new Button { Content = "Cancel", IsCancel = true, Style = (Style)Application.Current.FindResource("FluentButton"), Width = 86, Margin = new Thickness(0, 0, 8, 0) };
            Button bBrowse = new Button { Content = "Browse...", Style = (Style)Application.Current.FindResource("FluentButton"), Width = 86 };

            bBrowse.Click += delegate
            {
                OpenFileDialog ofd = new OpenFileDialog { Filter = "Programs (*.exe;*.bat;*.cmd;*.msc)|*.exe;*.bat;*.cmd;*.msc|All Files (*.*)|*.*" };
                if (ofd.ShowDialog(dlg) == true) tb.Text = ofd.FileName;
            };
            bOk.Click += delegate
            {
                string cmd = (tb.Text ?? "").Trim();
                if (string.IsNullOrEmpty(cmd)) return;
                try
                {
                    ProcessStartInfo psi;
                    if (cmd.Contains(" ") && !File.Exists(cmd) && !cmd.StartsWith("\""))
                    {
                        int spIdx = cmd.IndexOf(' ');
                        psi = new ProcessStartInfo(cmd.Substring(0, spIdx), cmd.Substring(spIdx + 1));
                    }
                    else
                    {
                        psi = new ProcessStartInfo(cmd);
                    }
                    psi.UseShellExecute = true;
                    if (chkAdmin.IsChecked == true) psi.Verb = "runas";
                    Process.Start(psi);
                    dlg.Close();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Windows cannot find '" + cmd + "'.\n\n" + ex.Message, "Run New Task", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            };

            btns.Children.Add(bOk);
            btns.Children.Add(bCancel);
            btns.Children.Add(bBrowse);
            sp.Children.Add(btns);

            dlg.Content = sp;
            dlg.Loaded += delegate { tb.Focus(); };
            dlg.ShowDialog();
        }

        public static void ShowAffinityDialog(Window owner, int pid, string procName)
        {
            long curMask;
            try
            {
                using (Process p = Process.GetProcessById(pid))
                    curMask = p.ProcessorAffinity.ToInt64();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Cannot read processor affinity for '" + procName + "': " + ex.Message, "Processor Affinity", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            int n = Math.Min(64, Environment.ProcessorCount);
            Window dlg = new Window
            {
                Title = "Processor affinity - " + procName,
                Width = 340,
                Height = Math.Min(460, 190 + ((n + 1) / 2) * 28),
                WindowStartupLocation = owner != null ? WindowStartupLocation.CenterOwner : WindowStartupLocation.CenterScreen,
                Owner = owner,
                ResizeMode = ResizeMode.NoResize,
                Background = Theme.BgWindow,
                Foreground = Theme.TextPrimary,
                FontFamily = Theme.UiFont
            };
            dlg.SourceInitialized += delegate { NativeApi.ApplyWindows11DarkFrame(new WindowInteropHelper(dlg).Handle); };

            Grid root = new Grid { Margin = new Thickness(18) };
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            TextBlock info = new TextBlock
            {
                Text = "Which processors are allowed to run " + procName + "?",
                FontSize = 12.5,
                Foreground = Theme.TextSecondary,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 10)
            };
            Grid.SetRow(info, 0);
            root.Children.Add(info);

            ScrollViewer sv = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            StackPanel sp = new StackPanel();
            CheckBox chkAll = new CheckBox { Content = "<All Processors>", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 8) };
            sp.Children.Add(chkAll);

            List<CheckBox> boxes = new List<CheckBox>();
            bool allChecked = true;
            for (int i = 0; i < n; i++)
            {
                bool on = (curMask & (1L << i)) != 0;
                if (!on) allChecked = false;
                CheckBox cb = new CheckBox { Content = "CPU " + i, IsChecked = on, Margin = new Thickness(12, 3, 0, 3) };
                boxes.Add(cb);
                sp.Children.Add(cb);
            }
            chkAll.IsChecked = allChecked;
            chkAll.Click += delegate
            {
                bool v = chkAll.IsChecked == true;
                foreach (CheckBox b in boxes) b.IsChecked = v;
            };
            sv.Content = sp;
            Grid.SetRow(sv, 1);
            root.Children.Add(sv);

            StackPanel btns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 12, 0, 0) };
            Button bOk = new Button { Content = "OK", IsDefault = true, Style = (Style)Application.Current.FindResource("AccentButton"), Width = 84, Margin = new Thickness(0, 0, 8, 0) };
            Button bCancel = new Button { Content = "Cancel", IsCancel = true, Style = (Style)Application.Current.FindResource("FluentButton"), Width = 84 };
            bOk.Click += delegate
            {
                long mask = 0;
                for (int i = 0; i < boxes.Count; i++)
                    if (boxes[i].IsChecked == true) mask |= (1L << i);
                if (mask == 0)
                {
                    MessageBox.Show("At least one processor must be selected.", "Processor Affinity", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                try
                {
                    using (Process p = Process.GetProcessById(pid))
                        p.ProcessorAffinity = (IntPtr)mask;
                    dlg.Close();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Unable to set affinity: " + ex.Message, "Processor Affinity", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            };
            btns.Children.Add(bOk);
            btns.Children.Add(bCancel);
            Grid.SetRow(btns, 2);
            root.Children.Add(btns);

            dlg.Content = root;
            dlg.ShowDialog();
        }
    }

    // ==================== 1. APP HISTORY VIEW ====================
    public class AppHistoryItem
    {
        public string Name { get; set; }
        public string CpuTimeText { get; set; }
        public double CpuSeconds { get; set; }
        public string MemoryText { get; set; }
        public string ReadText { get; set; }
        public string WriteText { get; set; }
        public string Instances { get; set; }
    }

    public class AppHistoryView : Grid
    {
        private DataGrid _grid;
        private TextBlock _lblSub;

        public AppHistoryView()
        {
            Background = Theme.BgWindow;
            RowDefinitions.Add(new RowDefinition { Height = new GridLength(48) });
            RowDefinitions.Add(new RowDefinition { Height = new GridLength(1) });
            RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            Grid bar = new Grid { Margin = new Thickness(18, 0, 14, 0) };
            StackPanel sp = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            sp.Children.Add(new TextBlock { Text = "App history", FontFamily = Theme.DisplayFont, FontSize = 16, FontWeight = FontWeights.SemiBold, Foreground = Theme.TextPrimary });
            _lblSub = new TextBlock { Text = "Resource usage for active apps in current session", FontSize = 12, Foreground = Theme.TextMuted, Margin = new Thickness(12, 2, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            sp.Children.Add(_lblSub);
            bar.Children.Add(sp);

            Button btnRef = new Button { Content = "Refresh", Style = (Style)Application.Current.FindResource("ToolbarButton"), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
            btnRef.Click += delegate { RefreshAsync(); };
            bar.Children.Add(btnRef);
            Grid.SetRow(bar, 0);
            Children.Add(bar);

            Border sep = new Border { Background = Theme.Brush(Color.FromRgb(0x2C, 0x2C, 0x2C)) };
            Grid.SetRow(sep, 1);
            Children.Add(sep);

            _grid = new DataGrid();
            _grid.Columns.Add(new DataGridTextColumn { Header = "Name", Binding = new Binding("Name"), Width = new DataGridLength(2.0, DataGridLengthUnitType.Star) });
            _grid.Columns.Add(new DataGridTextColumn { Header = "Instances", Binding = new Binding("Instances"), Width = new DataGridLength(85) });
            _grid.Columns.Add(new DataGridTextColumn { Header = "CPU time", Binding = new Binding("CpuTimeText"), Width = new DataGridLength(120) });
            _grid.Columns.Add(new DataGridTextColumn { Header = "Memory", Binding = new Binding("MemoryText"), Width = new DataGridLength(110) });
            _grid.Columns.Add(new DataGridTextColumn { Header = "Disk Read", Binding = new Binding("ReadText"), Width = new DataGridLength(120) });
            _grid.Columns.Add(new DataGridTextColumn { Header = "Disk Write", Binding = new Binding("WriteText"), Width = new DataGridLength(120) });
            Grid.SetRow(_grid, 2);
            Children.Add(_grid);
        }

        public void RefreshAsync()
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    Dictionary<string, double> cpuSec = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
                    Dictionary<string, double> memMb = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
                    Dictionary<string, ulong> rd = new Dictionary<string, ulong>(StringComparer.OrdinalIgnoreCase);
                    Dictionary<string, ulong> wr = new Dictionary<string, ulong>(StringComparer.OrdinalIgnoreCase);
                    Dictionary<string, int> cnt = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

                    foreach (Process p in Process.GetProcesses())
                    {
                        try
                        {
                            string n = p.ProcessName;
                            double c = 0;
                            try { c = p.TotalProcessorTime.TotalSeconds; } catch { }
                            double m = p.WorkingSet64 / (1024.0 * 1024.0);
                            ulong rBytes = 0, wBytes = 0;
                            IntPtr h = NativeApi.OpenProcess(NativeApi.PROCESS_QUERY_LIMITED_INFORMATION, false, p.Id);
                            if (h != IntPtr.Zero)
                            {
                                try
                                {
                                    NativeApi.IO_COUNTERS io;
                                    if (NativeApi.GetProcessIoCounters(h, out io)) { rBytes = io.ReadTransferCount; wBytes = io.WriteTransferCount; }
                                }
                                finally { NativeApi.CloseHandle(h); }
                            }

                            if (!cnt.ContainsKey(n)) { cnt[n] = 0; cpuSec[n] = 0; memMb[n] = 0; rd[n] = 0; wr[n] = 0; }
                            cnt[n]++;
                            cpuSec[n] += c;
                            memMb[n] += m;
                            rd[n] += rBytes;
                            wr[n] += wBytes;
                        }
                        catch { }
                        finally { p.Dispose(); }
                    }

                    List<AppHistoryItem> rows = new List<AppHistoryItem>();
                    foreach (string k in cnt.Keys)
                    {
                        TimeSpan ts = TimeSpan.FromSeconds(cpuSec[k]);
                        rows.Add(new AppHistoryItem
                        {
                            Name = k,
                            Instances = cnt[k].ToString(),
                            CpuSeconds = cpuSec[k],
                            CpuTimeText = string.Format("{0}:{1:00}:{2:00}", (int)ts.TotalHours, ts.Minutes, ts.Seconds),
                            MemoryText = string.Format("{0:0.0} MB", memMb[k]),
                            ReadText = FormatMB(rd[k]),
                            WriteText = FormatMB(wr[k])
                        });
                    }
                    rows = rows.OrderByDescending(x => x.CpuSeconds).ToList();

                    Dispatcher.BeginInvoke(new Action(delegate { _grid.ItemsSource = rows; }));
                }
                catch { }
            });
        }

        private static string FormatMB(ulong bytes)
        {
            double mb = bytes / (1024.0 * 1024.0);
            if (mb >= 1024.0) return string.Format("{0:0.0} GB", mb / 1024.0);
            return string.Format("{0:0.0} MB", mb);
        }
    }

    // ==================== 2. STARTUP APPS VIEW ====================
    public class StartupAppItem
    {
        public string Name { get; set; }
        public string Publisher { get; set; }
        public string Status { get; set; }
        public bool IsEnabled { get; set; }
        public string Scope { get; set; }
        public string Command { get; set; }
        public string ExePath { get; set; }
        public bool IsMachine { get; set; }
        public bool IsFolder { get; set; }
        public Brush StatusFg { get { return IsEnabled ? Theme.PowerEco : Theme.TextMuted; } }
    }

    public class StartupAppsView : Grid
    {
        private DataGrid _grid;
        private Button _btnToggle;

        public StartupAppsView()
        {
            Background = Theme.BgWindow;
            RowDefinitions.Add(new RowDefinition { Height = new GridLength(48) });
            RowDefinitions.Add(new RowDefinition { Height = new GridLength(1) });
            RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            Grid bar = new Grid { Margin = new Thickness(18, 0, 14, 0) };
            bar.Children.Add(new TextBlock
            {
                Text = "Startup apps",
                FontFamily = Theme.DisplayFont,
                FontSize = 16,
                FontWeight = FontWeights.SemiBold,
                Foreground = Theme.TextPrimary,
                VerticalAlignment = VerticalAlignment.Center
            });

            StackPanel right = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
            _btnToggle = new Button { Content = "Enable / Disable", Style = (Style)Application.Current.FindResource("ToolbarButton"), IsEnabled = false, Margin = new Thickness(0, 0, 4, 0) };
            _btnToggle.Click += delegate { ToggleSelected(); };
            Button btnRef = new Button { Content = "Refresh", Style = (Style)Application.Current.FindResource("ToolbarButton") };
            btnRef.Click += delegate { Refresh(); };
            right.Children.Add(_btnToggle);
            right.Children.Add(btnRef);
            bar.Children.Add(right);
            Grid.SetRow(bar, 0);
            Children.Add(bar);

            Border sep = new Border { Background = Theme.Brush(Color.FromRgb(0x2C, 0x2C, 0x2C)) };
            Grid.SetRow(sep, 1);
            Children.Add(sep);

            _grid = new DataGrid();
            _grid.SelectionChanged += delegate
            {
                StartupAppItem sel = _grid.SelectedItem as StartupAppItem;
                _btnToggle.IsEnabled = sel != null && !sel.IsFolder;
                if (sel != null) _btnToggle.Content = sel.IsEnabled ? "Disable" : "Enable";
            };
            _grid.Columns.Add(new DataGridTextColumn { Header = "Name", Binding = new Binding("Name"), Width = new DataGridLength(1.4, DataGridLengthUnitType.Star) });
            _grid.Columns.Add(new DataGridTextColumn { Header = "Publisher", Binding = new Binding("Publisher"), Width = new DataGridLength(1.2, DataGridLengthUnitType.Star) });

            DataGridTextColumn colSt = new DataGridTextColumn { Header = "Status", Binding = new Binding("Status"), Width = new DataGridLength(95) };
            Style s = new Style(typeof(TextBlock));
            s.Setters.Add(new Setter(TextBlock.ForegroundProperty, new Binding("StatusFg")));
            colSt.ElementStyle = s;
            _grid.Columns.Add(colSt);

            _grid.Columns.Add(new DataGridTextColumn { Header = "Scope", Binding = new Binding("Scope"), Width = new DataGridLength(90) });
            _grid.Columns.Add(new DataGridTextColumn { Header = "Command line", Binding = new Binding("Command"), Width = new DataGridLength(2.2, DataGridLengthUnitType.Star) });

            ContextMenu cm = new ContextMenu();
            MenuItem miTog = new MenuItem { Header = "Enable / Disable" };
            miTog.Click += delegate { ToggleSelected(); };
            MenuItem miOpen = new MenuItem { Header = "Open file location" };
            miOpen.Click += delegate
            {
                StartupAppItem sel = _grid.SelectedItem as StartupAppItem;
                if (sel != null && !string.IsNullOrEmpty(sel.ExePath)) NativeApi.OpenFileLocation(sel.ExePath);
            };
            MenuItem miProp = new MenuItem { Header = "Properties" };
            miProp.Click += delegate
            {
                StartupAppItem sel = _grid.SelectedItem as StartupAppItem;
                if (sel != null && !string.IsNullOrEmpty(sel.ExePath))
                    NativeApi.ShowFileProperties(new WindowInteropHelper(Window.GetWindow(this)).Handle, sel.ExePath);
            };
            cm.Items.Add(miTog);
            cm.Items.Add(new Separator());
            cm.Items.Add(miOpen);
            cm.Items.Add(miProp);
            _grid.ContextMenu = cm;

            Grid.SetRow(_grid, 2);
            Children.Add(_grid);
        }

        public void Refresh()
        {
            List<StartupAppItem> list = new List<StartupAppItem>();
            ReadRunKey(Registry.CurrentUser, false, "Current User", list);
            ReadRunKey(Registry.LocalMachine, true, "All Users", list);
            ReadStartupFolder(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "Startup Folder", list);
            _grid.ItemsSource = list.OrderBy(x => x.Name).ToList();
        }

        private void ReadRunKey(RegistryKey root, bool isMachine, string scope, List<StartupAppItem> list)
        {
            try
            {
                using (RegistryKey runKey = root.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))
                {
                    if (runKey == null) return;
                    using (RegistryKey appKey = root.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run"))
                    {
                        foreach (string name in runKey.GetValueNames())
                        {
                            string cmd = Convert.ToString(runKey.GetValue(name)) ?? "";
                            bool enabled = true;
                            if (appKey != null)
                            {
                                byte[] data = appKey.GetValue(name) as byte[];
                                if (data != null && data.Length >= 1 && (data[0] == 3 || data[0] == 1))
                                    enabled = false;
                            }
                            string exe = ExtractExePath(cmd);
                            list.Add(new StartupAppItem
                            {
                                Name = name,
                                Command = cmd,
                                ExePath = exe,
                                Publisher = ReadPublisher(exe),
                                IsEnabled = enabled,
                                Status = enabled ? "Enabled" : "Disabled",
                                Scope = scope,
                                IsMachine = isMachine,
                                IsFolder = false
                            });
                        }
                    }
                }
            }
            catch { }
        }

        private void ReadStartupFolder(string folder, string scope, List<StartupAppItem> list)
        {
            try
            {
                if (!Directory.Exists(folder)) return;
                foreach (string f in Directory.GetFiles(folder))
                {
                    if (Path.GetFileName(f).Equals("desktop.ini", StringComparison.OrdinalIgnoreCase)) continue;
                    list.Add(new StartupAppItem
                    {
                        Name = Path.GetFileNameWithoutExtension(f),
                        Command = f,
                        ExePath = f,
                        Publisher = ReadPublisher(f),
                        IsEnabled = true,
                        Status = "Enabled",
                        Scope = scope,
                        IsFolder = true
                    });
                }
            }
            catch { }
        }

        private void ToggleSelected()
        {
            StartupAppItem sel = _grid.SelectedItem as StartupAppItem;
            if (sel == null || sel.IsFolder) return;

            try
            {
                RegistryKey root = sel.IsMachine ? Registry.LocalMachine : Registry.CurrentUser;
                using (RegistryKey k = root.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run"))
                {
                    if (k != null)
                    {
                        byte[] val = new byte[12];
                        val[0] = sel.IsEnabled ? (byte)3 : (byte)2; // 2 = Enabled, 3 = Disabled (exact Windows Task Manager format!)
                        k.SetValue(sel.Name, val, RegistryValueKind.Binary);
                    }
                }
                Refresh();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not modify startup item: " + ex.Message +
                    (sel.IsMachine && !NativeApi.IsAdministrator() ? "\n\nMachine-wide startup items require Administrator privileges." : ""),
                    "Startup apps", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private static string ExtractExePath(string cmd)
        {
            if (string.IsNullOrWhiteSpace(cmd)) return "";
            string s = cmd.Trim();
            if (s.StartsWith("\""))
            {
                int end = s.IndexOf('"', 1);
                if (end > 1) return s.Substring(1, end - 1);
            }
            int exeIdx = s.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
            if (exeIdx > 0) return s.Substring(0, exeIdx + 4).Trim('"');
            return s.Split(' ')[0];
        }

        private static string ReadPublisher(string exe)
        {
            try
            {
                if (!string.IsNullOrEmpty(exe) && File.Exists(exe))
                {
                    FileVersionInfo fv = FileVersionInfo.GetVersionInfo(exe);
                    if (!string.IsNullOrWhiteSpace(fv.CompanyName)) return fv.CompanyName.Trim();
                }
            }
            catch { }
            return "";
        }
    }

    // ==================== 3. USERS VIEW ====================
    public class UserSessionItem
    {
        public string UserName { get; set; }
        public string Status { get; set; }
        public int SessionId { get; set; }
        public int ProcessCount { get; set; }
        public string CpuText { get; set; }
        public string MemoryText { get; set; }
    }

    public class UsersView : Grid
    {
        private DataGrid _grid;

        public UsersView()
        {
            Background = Theme.BgWindow;
            RowDefinitions.Add(new RowDefinition { Height = new GridLength(48) });
            RowDefinitions.Add(new RowDefinition { Height = new GridLength(1) });
            RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            Grid bar = new Grid { Margin = new Thickness(18, 0, 14, 0) };
            bar.Children.Add(new TextBlock { Text = "Users", FontFamily = Theme.DisplayFont, FontSize = 16, FontWeight = FontWeights.SemiBold, Foreground = Theme.TextPrimary, VerticalAlignment = VerticalAlignment.Center });
            Button btnRef = new Button { Content = "Refresh", Style = (Style)Application.Current.FindResource("ToolbarButton"), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
            btnRef.Click += delegate { RefreshAsync(); };
            bar.Children.Add(btnRef);
            Grid.SetRow(bar, 0);
            Children.Add(bar);

            Border sep = new Border { Background = Theme.Brush(Color.FromRgb(0x2C, 0x2C, 0x2C)) };
            Grid.SetRow(sep, 1);
            Children.Add(sep);

            _grid = new DataGrid();
            _grid.Columns.Add(new DataGridTextColumn { Header = "User", Binding = new Binding("UserName"), Width = new DataGridLength(1.8, DataGridLengthUnitType.Star) });
            _grid.Columns.Add(new DataGridTextColumn { Header = "Session ID", Binding = new Binding("SessionId"), Width = new DataGridLength(90) });
            _grid.Columns.Add(new DataGridTextColumn { Header = "Status", Binding = new Binding("Status"), Width = new DataGridLength(100) });
            _grid.Columns.Add(new DataGridTextColumn { Header = "Processes", Binding = new Binding("ProcessCount"), Width = new DataGridLength(100) });
            _grid.Columns.Add(new DataGridTextColumn { Header = "Memory", Binding = new Binding("MemoryText"), Width = new DataGridLength(130) });
            Grid.SetRow(_grid, 2);
            Children.Add(_grid);
        }

        public void RefreshAsync()
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    int mySess = Process.GetCurrentProcess().SessionId;
                    Dictionary<int, int> counts = new Dictionary<int, int>();
                    Dictionary<int, double> mems = new Dictionary<int, double>();

                    foreach (Process p in Process.GetProcesses())
                    {
                        try
                        {
                            int sid = p.SessionId;
                            if (!counts.ContainsKey(sid)) { counts[sid] = 0; mems[sid] = 0; }
                            counts[sid]++;
                            mems[sid] += p.WorkingSet64 / (1024.0 * 1024.0);
                        }
                        catch { }
                        finally { p.Dispose(); }
                    }

                    List<UserSessionItem> rows = new List<UserSessionItem>();
                    foreach (int sid in counts.Keys.OrderByDescending(k => k))
                    {
                        string uName = sid == mySess
                            ? (Environment.UserDomainName + "\\" + Environment.UserName)
                            : (sid == 0 ? "SYSTEM (Services)" : "Session " + sid);
                        rows.Add(new UserSessionItem
                        {
                            UserName = uName,
                            SessionId = sid,
                            Status = sid == mySess ? "Active" : (sid == 0 ? "System" : "Connected"),
                            ProcessCount = counts[sid],
                            MemoryText = string.Format("{0:0.0} MB", mems[sid])
                        });
                    }
                    Dispatcher.BeginInvoke(new Action(delegate { _grid.ItemsSource = rows; }));
                }
                catch { }
            });
        }
    }

    // ==================== 4. DETAILS VIEW (Priority + Affinity + End Task) ====================
    public class DetailRowItem
    {
        public string Name { get; set; }
        public int Pid { get; set; }
        public string Status { get; set; }
        public string Priority { get; set; }
        public long MemoryKB { get; set; }
        public string MemoryKBText { get { return string.Format("{0:N0} K", MemoryKB); } }
        public int Threads { get; set; }
        public int Handles { get; set; }
        public string Description { get; set; }
    }

    public class DetailsView : Grid
    {
        private TextBox _txtSearch;
        private DataGrid _grid;
        private List<DetailRowItem> _all = new List<DetailRowItem>();
        private int _highlightPid = -1;

        public DetailsView()
        {
            Background = Theme.BgWindow;
            RowDefinitions.Add(new RowDefinition { Height = new GridLength(48) });
            RowDefinitions.Add(new RowDefinition { Height = new GridLength(1) });
            RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            Grid bar = new Grid { Margin = new Thickness(18, 0, 14, 0) };
            bar.Children.Add(new TextBlock { Text = "Details", FontFamily = Theme.DisplayFont, FontSize = 16, FontWeight = FontWeights.SemiBold, Foreground = Theme.TextPrimary, VerticalAlignment = VerticalAlignment.Center });

            StackPanel right = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
            _txtSearch = new TextBox { Width = 230, Height = 28, Margin = new Thickness(0, 0, 8, 0) };
            _txtSearch.TextChanged += delegate { ApplyFilter(); };
            Button btnRef = new Button { Content = "Refresh", Style = (Style)Application.Current.FindResource("ToolbarButton") };
            btnRef.Click += delegate { RefreshAsync(); };
            right.Children.Add(_txtSearch);
            right.Children.Add(btnRef);
            bar.Children.Add(right);
            Grid.SetRow(bar, 0);
            Children.Add(bar);

            Border sep = new Border { Background = Theme.Brush(Color.FromRgb(0x2C, 0x2C, 0x2C)) };
            Grid.SetRow(sep, 1);
            Children.Add(sep);

            _grid = new DataGrid();
            _grid.Columns.Add(new DataGridTextColumn { Header = "Name", Binding = new Binding("Name"), Width = new DataGridLength(1.6, DataGridLengthUnitType.Star) });
            _grid.Columns.Add(new DataGridTextColumn { Header = "PID", Binding = new Binding("Pid"), Width = new DataGridLength(72) });
            _grid.Columns.Add(new DataGridTextColumn { Header = "Status", Binding = new Binding("Status"), Width = new DataGridLength(90) });
            _grid.Columns.Add(new DataGridTextColumn { Header = "Priority", Binding = new Binding("Priority"), Width = new DataGridLength(100) });
            _grid.Columns.Add(new DataGridTextColumn { Header = "Memory (Working set)", Binding = new Binding("MemoryKBText"), Width = new DataGridLength(135) });
            _grid.Columns.Add(new DataGridTextColumn { Header = "Threads", Binding = new Binding("Threads"), Width = new DataGridLength(72) });
            _grid.Columns.Add(new DataGridTextColumn { Header = "Handles", Binding = new Binding("Handles"), Width = new DataGridLength(78) });

            ContextMenu cm = new ContextMenu();
            MenuItem miEnd = new MenuItem { Header = "End task" };
            miEnd.Click += delegate { EndSelected(false); };
            MenuItem miTree = new MenuItem { Header = "End process tree" };
            miTree.Click += delegate { EndSelected(true); };

            MenuItem miPrio = new MenuItem { Header = "Set priority" };
            AddPrioItem(miPrio, "Realtime", ProcessPriorityClass.RealTime);
            AddPrioItem(miPrio, "High", ProcessPriorityClass.High);
            AddPrioItem(miPrio, "Above normal", ProcessPriorityClass.AboveNormal);
            AddPrioItem(miPrio, "Normal", ProcessPriorityClass.Normal);
            AddPrioItem(miPrio, "Below normal", ProcessPriorityClass.BelowNormal);
            AddPrioItem(miPrio, "Low", ProcessPriorityClass.Idle);

            MenuItem miAff = new MenuItem { Header = "Set affinity" };
            miAff.Click += delegate
            {
                DetailRowItem sel = _grid.SelectedItem as DetailRowItem;
                if (sel != null) SimpleDialogs.ShowAffinityDialog(Window.GetWindow(this), sel.Pid, sel.Name);
            };
            MenuItem miLoc = new MenuItem { Header = "Open file location" };
            miLoc.Click += delegate
            {
                DetailRowItem sel = _grid.SelectedItem as DetailRowItem;
                if (sel != null) { string p = NativeApi.GetProcessImagePath(sel.Pid); if (!string.IsNullOrEmpty(p)) NativeApi.OpenFileLocation(p); }
            };
            MenuItem miProp = new MenuItem { Header = "Properties" };
            miProp.Click += delegate
            {
                DetailRowItem sel = _grid.SelectedItem as DetailRowItem;
                if (sel != null) { string p = NativeApi.GetProcessImagePath(sel.Pid); if (!string.IsNullOrEmpty(p)) NativeApi.ShowFileProperties(new WindowInteropHelper(Window.GetWindow(this)).Handle, p); }
            };

            cm.Items.Add(miEnd);
            cm.Items.Add(miTree);
            cm.Items.Add(new Separator());
            cm.Items.Add(miPrio);
            cm.Items.Add(miAff);
            cm.Items.Add(new Separator());
            cm.Items.Add(miLoc);
            cm.Items.Add(miProp);
            _grid.ContextMenu = cm;

            Grid.SetRow(_grid, 2);
            Children.Add(_grid);
        }

        private void AddPrioItem(MenuItem parent, string label, ProcessPriorityClass prio)
        {
            MenuItem mi = new MenuItem { Header = label };
            mi.Click += delegate
            {
                DetailRowItem sel = _grid.SelectedItem as DetailRowItem;
                if (sel == null) return;
                try
                {
                    using (Process p = Process.GetProcessById(sel.Pid))
                        p.PriorityClass = prio;
                    RefreshAsync();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Unable to change priority: " + ex.Message, "Details", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            };
            parent.Items.Add(mi);
        }

        public void HighlightPid(int pid)
        {
            _highlightPid = pid;
            _txtSearch.Text = "";
            RefreshAsync();
        }

        public void RefreshAsync()
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    List<DetailRowItem> list = new List<DetailRowItem>();
                    foreach (Process p in Process.GetProcesses())
                    {
                        try
                        {
                            string prio = "Normal";
                            try { prio = p.PriorityClass.ToString(); } catch { prio = "System"; }
                            int thr = 0, hnd = 0;
                            try { thr = p.Threads.Count; } catch { }
                            try { hnd = p.HandleCount; } catch { }
                            list.Add(new DetailRowItem
                            {
                                Name = p.ProcessName + ".exe",
                                Pid = p.Id,
                                Status = "Running",
                                Priority = prio,
                                MemoryKB = p.WorkingSet64 / 1024L,
                                Threads = thr,
                                Handles = hnd
                            });
                        }
                        catch { }
                        finally { p.Dispose(); }
                    }
                    list = list.OrderBy(x => x.Name).ToList();
                    Dispatcher.BeginInvoke(new Action(delegate
                    {
                        _all = list;
                        ApplyFilter();
                        if (_highlightPid > 0)
                        {
                            DetailRowItem match = list.FirstOrDefault(x => x.Pid == _highlightPid);
                            if (match != null)
                            {
                                _grid.SelectedItem = match;
                                _grid.ScrollIntoView(match);
                            }
                            _highlightPid = -1;
                        }
                    }));
                }
                catch { }
            });
        }

        private void ApplyFilter()
        {
            string q = (_txtSearch.Text ?? "").Trim();
            if (string.IsNullOrEmpty(q))
                _grid.ItemsSource = _all;
            else
                _grid.ItemsSource = _all.Where(x => x.Name.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 || x.Pid.ToString().Contains(q)).ToList();
        }

        private void EndSelected(bool tree)
        {
            DetailRowItem sel = _grid.SelectedItem as DetailRowItem;
            if (sel == null) return;
            if (MessageBox.Show("End " + sel.Name + " (PID " + sel.Pid + ")?", "Task Manager", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
                return;
            try
            {
                if (tree)
                {
                    ProcessStartInfo psi = new ProcessStartInfo("taskkill.exe", "/PID " + sel.Pid + " /T /F") { CreateNoWindow = true, UseShellExecute = false };
                    using (Process kp = Process.Start(psi)) { if (kp != null) kp.WaitForExit(2000); }
                }
                else
                {
                    using (Process p = Process.GetProcessById(sel.Pid)) p.Kill();
                }
                RefreshAsync();
            }
            catch (Exception ex) { MessageBox.Show("Error: " + ex.Message, "Task Manager", MessageBoxButton.OK, MessageBoxImage.Error); }
        }
    }

    // ==================== 5. SERVICES VIEW ====================
    public class ServiceRowItem
    {
        public string Name { get; set; }
        public string PidText { get; set; }
        public int Pid { get; set; }
        public string Description { get; set; }
        public string Status { get; set; }
        public string StartMode { get; set; }
        public Brush StatusFg { get { return Status == "Running" ? Theme.PowerEco : Theme.TextMuted; } }
    }

    public class ServicesView : Grid
    {
        public event Action<int> RequestGoToDetails;
        private TextBox _txtSearch;
        private DataGrid _grid;
        private List<ServiceRowItem> _all = new List<ServiceRowItem>();

        public ServicesView()
        {
            Background = Theme.BgWindow;
            RowDefinitions.Add(new RowDefinition { Height = new GridLength(48) });
            RowDefinitions.Add(new RowDefinition { Height = new GridLength(1) });
            RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            Grid bar = new Grid { Margin = new Thickness(18, 0, 14, 0) };
            bar.Children.Add(new TextBlock { Text = "Services", FontFamily = Theme.DisplayFont, FontSize = 16, FontWeight = FontWeights.SemiBold, Foreground = Theme.TextPrimary, VerticalAlignment = VerticalAlignment.Center });

            StackPanel right = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
            _txtSearch = new TextBox { Width = 220, Height = 28, Margin = new Thickness(0, 0, 8, 0) };
            _txtSearch.TextChanged += delegate { ApplyFilter(); };
            Button btnRef = new Button { Content = "Refresh", Style = (Style)Application.Current.FindResource("ToolbarButton"), Margin = new Thickness(0, 0, 4, 0) };
            btnRef.Click += delegate { RefreshAsync(); };
            Button btnMsc = new Button { Content = "Open Services", Style = (Style)Application.Current.FindResource("ToolbarButton") };
            btnMsc.Click += delegate { try { Process.Start("services.msc"); } catch { } };
            right.Children.Add(_txtSearch);
            right.Children.Add(btnRef);
            right.Children.Add(btnMsc);
            bar.Children.Add(right);
            Grid.SetRow(bar, 0);
            Children.Add(bar);

            Border sep = new Border { Background = Theme.Brush(Color.FromRgb(0x2C, 0x2C, 0x2C)) };
            Grid.SetRow(sep, 1);
            Children.Add(sep);

            _grid = new DataGrid();
            _grid.Columns.Add(new DataGridTextColumn { Header = "Name", Binding = new Binding("Name"), Width = new DataGridLength(1.3, DataGridLengthUnitType.Star) });
            _grid.Columns.Add(new DataGridTextColumn { Header = "PID", Binding = new Binding("PidText"), Width = new DataGridLength(72) });
            _grid.Columns.Add(new DataGridTextColumn { Header = "Description", Binding = new Binding("Description"), Width = new DataGridLength(2.4, DataGridLengthUnitType.Star) });

            DataGridTextColumn colSt = new DataGridTextColumn { Header = "Status", Binding = new Binding("Status"), Width = new DataGridLength(95) };
            Style st = new Style(typeof(TextBlock));
            st.Setters.Add(new Setter(TextBlock.ForegroundProperty, new Binding("StatusFg")));
            colSt.ElementStyle = st;
            _grid.Columns.Add(colSt);

            _grid.Columns.Add(new DataGridTextColumn { Header = "Startup", Binding = new Binding("StartMode"), Width = new DataGridLength(95) });

            ContextMenu cm = new ContextMenu();
            MenuItem miStart = new MenuItem { Header = "Start" };
            miStart.Click += delegate { ControlSelectedService("start"); };
            MenuItem miStop = new MenuItem { Header = "Stop" };
            miStop.Click += delegate { ControlSelectedService("stop"); };
            MenuItem miRest = new MenuItem { Header = "Restart" };
            miRest.Click += delegate { ControlSelectedService("restart"); };
            MenuItem miDet = new MenuItem { Header = "Go to details" };
            miDet.Click += delegate
            {
                ServiceRowItem sel = _grid.SelectedItem as ServiceRowItem;
                if (sel != null && sel.Pid > 0 && RequestGoToDetails != null) RequestGoToDetails(sel.Pid);
            };
            cm.Items.Add(miStart);
            cm.Items.Add(miStop);
            cm.Items.Add(miRest);
            cm.Items.Add(new Separator());
            cm.Items.Add(miDet);
            _grid.ContextMenu = cm;

            Grid.SetRow(_grid, 2);
            Children.Add(_grid);
        }

        public void RefreshAsync()
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    List<ServiceRowItem> list = new List<ServiceRowItem>();
                    using (ManagementObjectSearcher s = new ManagementObjectSearcher("SELECT Name, DisplayName, ProcessId, State, StartMode FROM Win32_Service"))
                    {
                        foreach (ManagementObject o in s.Get())
                        {
                            int pid = o["ProcessId"] != null ? Convert.ToInt32(o["ProcessId"]) : 0;
                            list.Add(new ServiceRowItem
                            {
                                Name = Convert.ToString(o["Name"]) ?? "",
                                Description = Convert.ToString(o["DisplayName"]) ?? "",
                                Pid = pid,
                                PidText = pid > 0 ? pid.ToString() : "",
                                Status = Convert.ToString(o["State"]) ?? "",
                                StartMode = Convert.ToString(o["StartMode"]) ?? ""
                            });
                        }
                    }
                    list = list.OrderBy(x => x.Name).ToList();
                    Dispatcher.BeginInvoke(new Action(delegate { _all = list; ApplyFilter(); }));
                }
                catch { }
            });
        }

        private void ApplyFilter()
        {
            string q = (_txtSearch.Text ?? "").Trim();
            if (string.IsNullOrEmpty(q))
                _grid.ItemsSource = _all;
            else
                _grid.ItemsSource = _all.Where(x =>
                    x.Name.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    x.Description.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    x.PidText.Contains(q)).ToList();
        }

        private void ControlSelectedService(string action)
        {
            ServiceRowItem sel = _grid.SelectedItem as ServiceRowItem;
            if (sel == null) return;
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    using (ServiceController sc = new ServiceController(sel.Name))
                    {
                        if (action == "start" && sc.Status != ServiceControllerStatus.Running)
                        {
                            sc.Start();
                            sc.WaitForStatus(ServiceControllerStatus.Running, TimeSpan.FromSeconds(8));
                        }
                        else if (action == "stop" && sc.Status == ServiceControllerStatus.Running)
                        {
                            sc.Stop();
                            sc.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(8));
                        }
                        else if (action == "restart")
                        {
                            if (sc.Status == ServiceControllerStatus.Running)
                            {
                                sc.Stop();
                                sc.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(8));
                            }
                            sc.Start();
                            sc.WaitForStatus(ServiceControllerStatus.Running, TimeSpan.FromSeconds(8));
                        }
                    }
                    RefreshAsync();
                }
                catch (Exception ex)
                {
                    Dispatcher.BeginInvoke(new Action(delegate
                    {
                        MessageBox.Show("Unable to " + action + " service '" + sel.Name + "': " + ex.Message +
                            (NativeApi.IsAdministrator() ? "" : "\n\nManaging Windows services requires Administrator privileges (Settings -> Restart as Administrator)."),
                            "Services", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }));
                }
            });
        }
    }

    // ==================== 6. SETTINGS VIEW ====================
    public class AppSettings
    {
        public string StartPage { get; set; }
        public int UpdateIntervalMs { get; set; }
        public bool AlwaysOnTop { get; set; }
        public bool ShowQuickPowerBar { get; set; }
        public bool UseRealActualGhz { get; set; }

        public AppSettings()
        {
            StartPage = "Performance";
            UpdateIntervalMs = 1000;
            AlwaysOnTop = false;
            ShowQuickPowerBar = true;
            UseRealActualGhz = true;
        }

        private static string SettingsPath
        {
            get
            {
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TaskManagerPro");
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                return Path.Combine(dir, "settings.ini");
            }
        }

        public static AppSettings Load()
        {
            AppSettings s = new AppSettings();
            try
            {
                if (!File.Exists(SettingsPath)) return s;
                foreach (string line in File.ReadAllLines(SettingsPath))
                {
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string k = line.Substring(0, eq).Trim();
                    string v = line.Substring(eq + 1).Trim();
                    if (k == "StartPage") s.StartPage = v;
                    else if (k == "UpdateIntervalMs") { int iv; if (int.TryParse(v, out iv) && iv >= 250) s.UpdateIntervalMs = iv; }
                    else if (k == "AlwaysOnTop") s.AlwaysOnTop = v == "1";
                    else if (k == "ShowQuickPowerBar") s.ShowQuickPowerBar = v != "0";
                    else if (k == "UseRealActualGhz") s.UseRealActualGhz = v != "0";
                }
            }
            catch { }
            return s;
        }

        public void Save()
        {
            try
            {
                string[] lines = new string[]
                {
                    "StartPage=" + StartPage,
                    "UpdateIntervalMs=" + UpdateIntervalMs,
                    "AlwaysOnTop=" + (AlwaysOnTop ? "1" : "0"),
                    "ShowQuickPowerBar=" + (ShowQuickPowerBar ? "1" : "0"),
                    "UseRealActualGhz=" + (UseRealActualGhz ? "1" : "0")
                };
                File.WriteAllLines(SettingsPath, lines);
            }
            catch { }
        }
    }

    public class SettingsView : Grid
    {
        public event Action<AppSettings> SettingsChanged;
        public event Action RequestRestartAdmin;

        private readonly AppSettings _settings;

        public SettingsView(AppSettings settings)
        {
            _settings = settings;
            Background = Theme.BgWindow;
            RowDefinitions.Add(new RowDefinition { Height = new GridLength(48) });
            RowDefinitions.Add(new RowDefinition { Height = new GridLength(1) });
            RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            Grid bar = new Grid { Margin = new Thickness(18, 0, 14, 0) };
            bar.Children.Add(new TextBlock { Text = "Settings", FontFamily = Theme.DisplayFont, FontSize = 16, FontWeight = FontWeights.SemiBold, Foreground = Theme.TextPrimary, VerticalAlignment = VerticalAlignment.Center });
            Grid.SetRow(bar, 0);
            Children.Add(bar);

            Border sep = new Border { Background = Theme.Brush(Color.FromRgb(0x2C, 0x2C, 0x2C)) };
            Grid.SetRow(sep, 1);
            Children.Add(sep);

            ScrollViewer sv = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Padding = new Thickness(24, 18, 24, 24) };
            StackPanel root = new StackPanel { MaxWidth = 680, HorizontalAlignment = HorizontalAlignment.Left };

            // General section
            root.Children.Add(SectionTitle("General"));

            ComboBox cmbStart = new ComboBox { Width = 200 };
            string[] pages = new string[] { "Performance", "Processes", "Power", "App history", "Startup apps", "Users", "Details", "Services" };
            foreach (string p in pages) cmbStart.Items.Add(p);
            cmbStart.SelectedItem = pages.Contains(settings.StartPage) ? settings.StartPage : "Performance";
            cmbStart.SelectionChanged += delegate { _settings.StartPage = Convert.ToString(cmbStart.SelectedItem); NotifyChanged(); };
            root.Children.Add(MakeSettingCard("Default start page", "Choose which page opens when Task Manager launches.", cmbStart));

            ComboBox cmbSpeed = new ComboBox { Width = 200 };
            cmbSpeed.Items.Add("High (0.5 seconds)");
            cmbSpeed.Items.Add("Normal (1.0 second)");
            cmbSpeed.Items.Add("Low (2.0 seconds)");
            cmbSpeed.SelectedIndex = settings.UpdateIntervalMs <= 600 ? 0 : (settings.UpdateIntervalMs >= 1800 ? 2 : 1);
            cmbSpeed.SelectionChanged += delegate
            {
                _settings.UpdateIntervalMs = cmbSpeed.SelectedIndex == 0 ? 500 : (cmbSpeed.SelectedIndex == 2 ? 2000 : 1000);
                NotifyChanged();
            };
            root.Children.Add(MakeSettingCard("Real-time update speed", "Controls how frequently performance graphs and sensors refresh.", cmbSpeed));

            // Window & Sensors
            root.Children.Add(SectionTitle("Window & Sensors"));

            CheckBox chkTop = new CheckBox { Content = "Enabled", IsChecked = settings.AlwaysOnTop };
            chkTop.Click += delegate { _settings.AlwaysOnTop = chkTop.IsChecked == true; NotifyChanged(); };
            root.Children.Add(MakeSettingCard("Always on top", "Keep Task Manager visible above all other desktop windows.", chkTop));

            CheckBox chkRealGhz = new CheckBox { Content = "Enabled (Recommended)", IsChecked = settings.UseRealActualGhz };
            chkRealGhz.Click += delegate { _settings.UseRealActualGhz = chkRealGhz.IsChecked == true; NotifyChanged(); };
            root.Children.Add(MakeSettingCard("Use Real Actual CPU Frequency", "Reads true hardware MHz from 'Actual Frequency' counter instead of frozen Windows base clock.", chkRealGhz));

            CheckBox chkBar = new CheckBox { Content = "Visible", IsChecked = settings.ShowQuickPowerBar };
            chkBar.Click += delegate { _settings.ShowQuickPowerBar = chkBar.IsChecked == true; NotifyChanged(); };
            root.Children.Add(MakeSettingCard("Show Quick Power Bar in Performance", "Displays 1-click Power Plan switch buttons right below CPU/Hardware graphs.", chkBar));

            // Privileges
            root.Children.Add(SectionTitle("Permissions"));
            bool isAdmin = NativeApi.IsAdministrator();
            Button btnAdmin = new Button
            {
                Content = isAdmin ? "Running as Administrator" : "Restart as Administrator",
                Style = (Style)Application.Current.FindResource(isAdmin ? "FluentButton" : "AccentButton"),
                IsEnabled = !isAdmin
            };
            btnAdmin.Click += delegate { if (RequestRestartAdmin != null) RequestRestartAdmin(); };
            root.Children.Add(MakeSettingCard("Elevation Status",
                isAdmin ? "Full administrative access granted for system processes and services."
                        : "Running as standard user. Power Change works without admin; elevate only to control protected services/processes.",
                btnAdmin));

            sv.Content = root;
            Grid.SetRow(sv, 2);
            Children.Add(sv);
        }

        private TextBlock SectionTitle(string text)
        {
            return new TextBlock
            {
                Text = text,
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                Foreground = Theme.TextPrimary,
                Margin = new Thickness(0, 8, 0, 8)
            };
        }

        private Border MakeSettingCard(string title, string desc, UIElement rightControl)
        {
            Border b = new Border
            {
                Background = Theme.BgSurface,
                BorderBrush = Theme.BorderBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(14, 11, 14, 11),
                Margin = new Thickness(0, 0, 0, 8)
            };
            Grid g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 16, 0) };
            sp.Children.Add(new TextBlock { Text = title, FontSize = 13, Foreground = Theme.TextPrimary });
            sp.Children.Add(new TextBlock { Text = desc, FontSize = 11.5, Foreground = Theme.TextSecondary, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0) });
            Grid.SetColumn(sp, 0);
            g.Children.Add(sp);

            if (rightControl is FrameworkElement)
                ((FrameworkElement)rightControl).VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(rightControl, 1);
            g.Children.Add(rightControl);

            b.Child = g;
            return b;
        }

        private void NotifyChanged()
        {
            _settings.Save();
            if (SettingsChanged != null) SettingsChanged(_settings);
        }
    }
}
