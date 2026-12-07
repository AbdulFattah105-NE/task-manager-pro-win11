using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace TaskManagerPro
{
    public class PerformanceView : Grid
    {
        private class SidebarCard
        {
            public string Key;
            public Border Root;
            public TaskGraphControl Spark;
            public TextBlock Title;
            public TextBlock Line1;
            public TextBlock Line2;
        }

        public event Action RequestRunNewTask;
        public event Action RequestOpenPowerTab;
        public event Action<int, bool> RequestUpdateSpeedChange;
        public event Action PowerPlanChanged;

        private bool _useRealActualGhz = true;
        private bool _showLogicalCores = false;
        private bool _showKernelTimes = false;
        private bool _showQuickPowerBar = true;

        private string _selectedKey = "CPU";
        private TelemetrySnapshot _lastSnap;

        // Top Bar
        private Button _btnPowerPill;
        private TextBlock _txtPowerPill;
        private ContextMenu _powerDropdown;
        private ContextMenu _moreMenu;
        private MenuItem _miLogical;
        private MenuItem _miKernel;
        private MenuItem _miQuickBar;

        // Left Sidebar
        private StackPanel _sidebarStack;
        private readonly Dictionary<string, SidebarCard> _cards = new Dictionary<string, SidebarCard>();
        private string _diskNetStructureKey = "";

        // Right Detail Area
        private TextBlock _lblDetailTitle;
        private TextBlock _lblDetailSubtitle;
        private Grid _graphHost;

        // CPU Graph controls
        private Grid _cpuOverallPanel;
        private TaskGraphControl _cpuMainGraph;
        private TextBlock _cpuTopLeft;
        private TextBlock _cpuTopRight;
        private UniformGrid _cpuCoresGrid;
        private readonly List<TaskGraphControl> _coreGraphs = new List<TaskGraphControl>();
        private readonly List<TextBlock> _coreLabels = new List<TextBlock>();

        // Memory Graph controls
        private Grid _memPanel;
        private TaskGraphControl _memMainGraph;
        private TextBlock _memTopRight;
        private MemoryCompositionBar _memCompBar;

        // Disk Graph controls
        private Grid _diskPanel;
        private TaskGraphControl _diskActiveGraph;
        private TaskGraphControl _diskTransferGraph;
        private TextBlock _diskTransferTopRight;

        // Network Graph controls
        private Grid _netPanel;
        private TaskGraphControl _netMainGraph;
        private TextBlock _netTopRight;

        // GPU Graph controls
        private Grid _gpuPanel;
        private TaskGraphControl _gpu3dGraph;
        private TaskGraphControl _gpuCopyGraph;
        private TaskGraphControl _gpuDecGraph;
        private TaskGraphControl _gpuProcGraph;
        private TaskGraphControl _gpuMemGraph;
        private TextBlock _gpuMemTopRight;

        // Stats Area (Left big KPIs + Right 2-column spec table)
        private StackPanel _leftStatsStack;
        private Grid _rightSpecGrid;

        // Quick Power Bar at bottom
        private Border _quickPowerBar;
        private WrapPanel _quickPlanButtons;
        private TextBlock _txtQuickPowerInfo;
        private List<PowerPlanInfo> _cachedPlans = new List<PowerPlanInfo>();

        public bool UseRealActualGhz
        {
            get { return _useRealActualGhz; }
            set { _useRealActualGhz = value; if (_lastSnap != null) UpdateTelemetry(_lastSnap); }
        }

        public bool ShowQuickPowerBar
        {
            get { return _showQuickPowerBar; }
            set
            {
                _showQuickPowerBar = value;
                if (_quickPowerBar != null)
                    _quickPowerBar.Visibility = value ? Visibility.Visible : Visibility.Collapsed;
                if (_miQuickBar != null)
                    _miQuickBar.IsChecked = value;
            }
        }

        public PerformanceView()
        {
            Background = Theme.BgWindow;
            RowDefinitions.Add(new RowDefinition { Height = new GridLength(48) });
            RowDefinitions.Add(new RowDefinition { Height = new GridLength(1) });
            RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            BuildTopBar();

            Border sep = new Border { Background = Theme.Brush(Color.FromRgb(0x2C, 0x2C, 0x2C)) };
            Grid.SetRow(sep, 1);
            Children.Add(sep);

            BuildMainBody();
            RefreshPowerPlans();
        }

        private void BuildTopBar()
        {
            Grid bar = new Grid { Margin = new Thickness(18, 0, 14, 0) };
            Grid.SetRow(bar, 0);

            TextBlock title = new TextBlock
            {
                Text = "Performance",
                FontFamily = Theme.DisplayFont,
                FontSize = 16,
                FontWeight = FontWeights.SemiBold,
                Foreground = Theme.TextPrimary,
                VerticalAlignment = VerticalAlignment.Center
            };
            bar.Children.Add(title);

            StackPanel rightBtns = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center
            };

            // Quick Power Switcher Pill
            _btnPowerPill = new Button
            {
                Style = (Style)Application.Current.FindResource("FluentButton"),
                Margin = new Thickness(0, 0, 8, 0),
                Padding = new Thickness(10, 4, 10, 4),
                ToolTip = "Click to instantly switch Windows Power Plan"
            };
            StackPanel pillSp = new StackPanel { Orientation = Orientation.Horizontal };
            pillSp.Children.Add(new TextBlock
            {
                Text = "\uE945",
                FontFamily = Theme.IconFont,
                FontSize = 13,
                Foreground = Theme.PowerWarn,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 6, 0)
            });
            _txtPowerPill = new TextBlock
            {
                Text = "Power Plan",
                FontSize = 12,
                Foreground = Theme.TextPrimary,
                VerticalAlignment = VerticalAlignment.Center
            };
            pillSp.Children.Add(_txtPowerPill);
            pillSp.Children.Add(new TextBlock
            {
                Text = "\uE70D",
                FontFamily = Theme.IconFont,
                FontSize = 9,
                Foreground = Theme.TextSecondary,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(6, 1, 0, 0)
            });
            _btnPowerPill.Content = pillSp;
            _powerDropdown = new ContextMenu();
            _btnPowerPill.Click += delegate
            {
                RebuildPowerDropdown();
                _powerDropdown.PlacementTarget = _btnPowerPill;
                _powerDropdown.Placement = PlacementMode.Bottom;
                _powerDropdown.IsOpen = true;
            };
            rightBtns.Children.Add(_btnPowerPill);

            // Run new task button (exact Task Manager look!)
            Button btnRun = new Button
            {
                Style = (Style)Application.Current.FindResource("ToolbarButton"),
                Margin = new Thickness(0, 0, 4, 0)
            };
            StackPanel runSp = new StackPanel { Orientation = Orientation.Horizontal };
            runSp.Children.Add(new TextBlock
            {
                Text = "\uE710",
                FontFamily = Theme.IconFont,
                FontSize = 13,
                Foreground = Theme.TextPrimary,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 7, 0)
            });
            runSp.Children.Add(new TextBlock
            {
                Text = "Run new task",
                FontSize = 12.5,
                Foreground = Theme.TextPrimary,
                VerticalAlignment = VerticalAlignment.Center
            });
            btnRun.Content = runSp;
            btnRun.Click += delegate { if (RequestRunNewTask != null) RequestRunNewTask(); };
            rightBtns.Children.Add(btnRun);

            // "..." More menu button
            Button btnMore = new Button
            {
                Style = (Style)Application.Current.FindResource("ToolbarButton"),
                Width = 34,
                Padding = new Thickness(4)
            };
            btnMore.Content = new TextBlock
            {
                Text = "\uE712",
                FontFamily = Theme.IconFont,
                FontSize = 14,
                Foreground = Theme.TextPrimary,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            BuildMoreMenu();
            btnMore.Click += delegate
            {
                _moreMenu.PlacementTarget = btnMore;
                _moreMenu.Placement = PlacementMode.Bottom;
                _moreMenu.IsOpen = true;
            };
            rightBtns.Children.Add(btnMore);

            bar.Children.Add(rightBtns);
            Children.Add(bar);
        }

        private void BuildMoreMenu()
        {
            _moreMenu = new ContextMenu();

            _miLogical = new MenuItem { Header = "CPU: Show logical processors", IsCheckable = true, IsChecked = false };
            _miLogical.Click += delegate
            {
                _showLogicalCores = _miLogical.IsChecked;
                UpdateGraphVisibility();
                if (_lastSnap != null) UpdateTelemetry(_lastSnap);
            };
            _moreMenu.Items.Add(_miLogical);

            _miKernel = new MenuItem { Header = "CPU: Show kernel times", IsCheckable = true, IsChecked = false };
            _miKernel.Click += delegate
            {
                _showKernelTimes = _miKernel.IsChecked;
                if (_lastSnap != null) UpdateTelemetry(_lastSnap);
            };
            _moreMenu.Items.Add(_miKernel);

            _miQuickBar = new MenuItem { Header = "Show Quick Power Bar", IsCheckable = true, IsChecked = _showQuickPowerBar };
            _miQuickBar.Click += delegate { ShowQuickPowerBar = _miQuickBar.IsChecked; };
            _moreMenu.Items.Add(_miQuickBar);

            _moreMenu.Items.Add(new Separator());

            MenuItem miSpeed = new MenuItem { Header = "Update speed" };
            MenuItem miHigh = new MenuItem { Header = "High (0.5s)" };
            miHigh.Click += delegate { if (RequestUpdateSpeedChange != null) RequestUpdateSpeedChange(500, false); };
            MenuItem miNorm = new MenuItem { Header = "Normal (1s)" };
            miNorm.Click += delegate { if (RequestUpdateSpeedChange != null) RequestUpdateSpeedChange(1000, false); };
            MenuItem miLow = new MenuItem { Header = "Low (2s)" };
            miLow.Click += delegate { if (RequestUpdateSpeedChange != null) RequestUpdateSpeedChange(2000, false); };
            MenuItem miPause = new MenuItem { Header = "Paused" };
            miPause.Click += delegate { if (RequestUpdateSpeedChange != null) RequestUpdateSpeedChange(1000, true); };
            miSpeed.Items.Add(miHigh);
            miSpeed.Items.Add(miNorm);
            miSpeed.Items.Add(miLow);
            miSpeed.Items.Add(miPause);
            _moreMenu.Items.Add(miSpeed);

            MenuItem miCopy = new MenuItem { Header = "Copy summary" };
            miCopy.Click += delegate { CopySummaryToClipboard(); };
            _moreMenu.Items.Add(miCopy);
        }

        private void BuildMainBody()
        {
            Grid body = new Grid();
            Grid.SetRow(body, 2);
            body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(242) });
            body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1) });
            body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // Left Hardware Sidebar
            ScrollViewer leftScroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Padding = new Thickness(8, 10, 6, 10)
            };
            _sidebarStack = new StackPanel();
            leftScroll.Content = _sidebarStack;
            Grid.SetColumn(leftScroll, 0);
            body.Children.Add(leftScroll);

            // Subtle vertical divider
            Border vdiv = new Border { Background = Theme.Brush(Color.FromRgb(0x2C, 0x2C, 0x2C)) };
            Grid.SetColumn(vdiv, 1);
            body.Children.Add(vdiv);

            // Right Detail Container
            Grid rightGrid = new Grid { Margin = new Thickness(20, 14, 20, 12) };
            rightGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Header
            rightGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star), MinHeight = 195 }); // Graph(s)
            rightGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Stats + Specs
            rightGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Quick Power Bar
            Grid.SetColumn(rightGrid, 2);

            // Row 0: Detail Header ("CPU" + "Intel(R) Core(TM) i5-8250U CPU @ 1.60GHz")
            Grid hdr = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            hdr.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            hdr.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            _lblDetailTitle = new TextBlock
            {
                Text = "CPU",
                FontFamily = Theme.DisplayFont,
                FontSize = 25,
                FontWeight = FontWeights.Normal,
                Foreground = Theme.TextPrimary,
                VerticalAlignment = VerticalAlignment.Bottom
            };
            _lblDetailSubtitle = new TextBlock
            {
                Text = "",
                FontFamily = Theme.UiFont,
                FontSize = 13.5,
                Foreground = Theme.Brush(Color.FromRgb(0xE6, 0xE6, 0xE6)),
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(12, 0, 0, 4),
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            Grid.SetColumn(_lblDetailSubtitle, 1);
            hdr.Children.Add(_lblDetailTitle);
            hdr.Children.Add(_lblDetailSubtitle);
            Grid.SetRow(hdr, 0);
            rightGrid.Children.Add(hdr);

            // Row 1: Graph Host (swaps cleanly among CPU/Mem/Disk/Net/GPU panels)
            _graphHost = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            BuildCpuGraphPanels();
            BuildMemGraphPanel();
            BuildDiskGraphPanel();
            BuildNetGraphPanel();
            BuildGpuGraphPanel();
            Grid.SetRow(_graphHost, 1);
            rightGrid.Children.Add(_graphHost);

            // Row 2: Stats + Specs (exact Windows 11 Task Manager 2-column layout!)
            Grid statsRow = new Grid { Margin = new Thickness(0, 4, 0, 8) };
            statsRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.38, GridUnitType.Star) });
            statsRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
            statsRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0.95, GridUnitType.Star) });

            _leftStatsStack = new StackPanel();
            Grid.SetColumn(_leftStatsStack, 0);
            statsRow.Children.Add(_leftStatsStack);

            _rightSpecGrid = new Grid { VerticalAlignment = VerticalAlignment.Top };
            _rightSpecGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(128) });
            _rightSpecGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            Grid.SetColumn(_rightSpecGrid, 2);
            statsRow.Children.Add(_rightSpecGrid);

            Grid.SetRow(statsRow, 2);
            rightGrid.Children.Add(statsRow);

            // Row 3: Quick Power Switcher Strip (clean, compact, toggleable)
            BuildQuickPowerBar();
            Grid.SetRow(_quickPowerBar, 3);
            rightGrid.Children.Add(_quickPowerBar);

            body.Children.Add(rightGrid);
            Children.Add(body);

            // Seed initial CPU + Memory cards so first frame isn't empty
            EnsureBaseSidebarCards();
            SelectCard("CPU");
        }

        private void BuildCpuGraphPanels()
        {
            // Right-click menu on CPU graph (exact Task Manager UX!)
            ContextMenu cpuMenu = new ContextMenu();
            MenuItem miChange = new MenuItem { Header = "Change graph to" };
            MenuItem miOverall = new MenuItem { Header = "Overall utilization" };
            miOverall.Click += delegate { _showLogicalCores = false; if (_miLogical != null) _miLogical.IsChecked = false; UpdateGraphVisibility(); };
            MenuItem miLogi = new MenuItem { Header = "Logical processors" };
            miLogi.Click += delegate { _showLogicalCores = true; if (_miLogical != null) _miLogical.IsChecked = true; UpdateGraphVisibility(); };
            miChange.Items.Add(miOverall);
            miChange.Items.Add(miLogi);
            cpuMenu.Items.Add(miChange);

            MenuItem miKern = new MenuItem { Header = "Show kernel times", IsCheckable = true };
            miKern.Click += delegate
            {
                _showKernelTimes = miKern.IsChecked;
                if (_miKernel != null) _miKernel.IsChecked = _showKernelTimes;
                if (_lastSnap != null) UpdateTelemetry(_lastSnap);
            };
            cpuMenu.Items.Add(miKern);
            cpuMenu.Items.Add(new Separator());
            MenuItem miCopy = new MenuItem { Header = "Copy" };
            miCopy.Click += delegate { CopySummaryToClipboard(); };
            cpuMenu.Items.Add(miCopy);

            // 1. Overall CPU Graph Panel
            _cpuOverallPanel = new Grid { ContextMenu = cpuMenu };
            _cpuOverallPanel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            _cpuOverallPanel.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            _cpuOverallPanel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            Grid topCap = new Grid { Margin = new Thickness(0, 0, 0, 3) };
            _cpuTopLeft = new TextBlock { Text = "% Utilization", FontSize = 11.5, Foreground = Theme.TextSecondary };
            _cpuTopRight = new TextBlock { Text = "100%", FontSize = 11.5, Foreground = Theme.TextSecondary, HorizontalAlignment = HorizontalAlignment.Right };
            topCap.Children.Add(_cpuTopLeft);
            topCap.Children.Add(_cpuTopRight);
            Grid.SetRow(topCap, 0);
            _cpuOverallPanel.Children.Add(topCap);

            _cpuMainGraph = new TaskGraphControl { SecondaryIsFilledOverlay = true };
            _cpuMainGraph.SetColors(Theme.C_CpuStroke, Theme.C_CpuFill, Theme.C_CpuBorder, Theme.C_CpuKernel);
            Grid.SetRow(_cpuMainGraph, 1);
            _cpuOverallPanel.Children.Add(_cpuMainGraph);

            Grid botCap = new Grid { Margin = new Thickness(0, 3, 0, 0) };
            botCap.Children.Add(new TextBlock { Text = "60 seconds", FontSize = 11.5, Foreground = Theme.TextSecondary });
            botCap.Children.Add(new TextBlock { Text = "0", FontSize = 11.5, Foreground = Theme.TextSecondary, HorizontalAlignment = HorizontalAlignment.Right });
            Grid.SetRow(botCap, 2);
            _cpuOverallPanel.Children.Add(botCap);

            // 2. Logical Processors Multi-Core Grid
            _cpuCoresGrid = new UniformGrid { Visibility = Visibility.Collapsed, ContextMenu = cpuMenu };
            int nCores = Math.Max(1, Environment.ProcessorCount);
            _cpuCoresGrid.Columns = nCores >= 8 ? 4 : (nCores >= 4 ? 2 : nCores);
            for (int i = 0; i < nCores; i++)
            {
                Grid cell = new Grid { Margin = new Thickness(2) };
                TaskGraphControl g = new TaskGraphControl { ShowGrid = true, StrokeThickness = 1.2 };
                g.SetColors(Theme.C_CpuStroke, Theme.C_CpuFill, Theme.C_CpuBorder, Theme.C_CpuKernel);
                TextBlock lbl = new TextBlock
                {
                    Text = "CPU " + i,
                    FontSize = 10,
                    Foreground = Theme.TextSecondary,
                    Margin = new Thickness(5, 3, 0, 0),
                    IsHitTestVisible = false
                };
                cell.Children.Add(g);
                cell.Children.Add(lbl);
                _coreGraphs.Add(g);
                _coreLabels.Add(lbl);
                _cpuCoresGrid.Children.Add(cell);
            }

            _graphHost.Children.Add(_cpuOverallPanel);
            _graphHost.Children.Add(_cpuCoresGrid);
        }

        private void BuildMemGraphPanel()
        {
            _memPanel = new Grid { Visibility = Visibility.Collapsed };
            _memPanel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            _memPanel.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            _memPanel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            _memPanel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            _memPanel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            Grid topCap = new Grid { Margin = new Thickness(0, 0, 0, 3) };
            topCap.Children.Add(new TextBlock { Text = "Memory usage", FontSize = 11.5, Foreground = Theme.TextSecondary });
            _memTopRight = new TextBlock { Text = "24.0 GB", FontSize = 11.5, Foreground = Theme.TextSecondary, HorizontalAlignment = HorizontalAlignment.Right };
            topCap.Children.Add(_memTopRight);
            Grid.SetRow(topCap, 0);
            _memPanel.Children.Add(topCap);

            _memMainGraph = new TaskGraphControl();
            _memMainGraph.SetColors(Theme.C_MemStroke, Theme.C_MemFill, Theme.C_MemBorder, Theme.C_MemStroke);
            Grid.SetRow(_memMainGraph, 1);
            _memPanel.Children.Add(_memMainGraph);

            Grid botCap = new Grid { Margin = new Thickness(0, 3, 0, 6) };
            botCap.Children.Add(new TextBlock { Text = "60 seconds", FontSize = 11.5, Foreground = Theme.TextSecondary });
            botCap.Children.Add(new TextBlock { Text = "0", FontSize = 11.5, Foreground = Theme.TextSecondary, HorizontalAlignment = HorizontalAlignment.Right });
            Grid.SetRow(botCap, 2);
            _memPanel.Children.Add(botCap);

            TextBlock compLbl = new TextBlock { Text = "Memory composition", FontSize = 11.5, Foreground = Theme.TextSecondary, Margin = new Thickness(0, 0, 0, 3) };
            Grid.SetRow(compLbl, 3);
            _memPanel.Children.Add(compLbl);

            _memCompBar = new MemoryCompositionBar();
            Grid.SetRow(_memCompBar, 4);
            _memPanel.Children.Add(_memCompBar);

            _graphHost.Children.Add(_memPanel);
        }

        private void BuildDiskGraphPanel()
        {
            _diskPanel = new Grid { Visibility = Visibility.Collapsed };
            _diskPanel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            _diskPanel.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1.4, GridUnitType.Star) });
            _diskPanel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            _diskPanel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            _diskPanel.RowDefinitions.Add(new RowDefinition { Height = new GridLength(0.9, GridUnitType.Star) });
            _diskPanel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            Grid top1 = new Grid { Margin = new Thickness(0, 0, 0, 3) };
            top1.Children.Add(new TextBlock { Text = "Active time", FontSize = 11.5, Foreground = Theme.TextSecondary });
            top1.Children.Add(new TextBlock { Text = "100%", FontSize = 11.5, Foreground = Theme.TextSecondary, HorizontalAlignment = HorizontalAlignment.Right });
            Grid.SetRow(top1, 0);
            _diskPanel.Children.Add(top1);

            _diskActiveGraph = new TaskGraphControl();
            _diskActiveGraph.SetColors(Theme.C_DiskStroke, Theme.C_DiskFill, Theme.C_DiskBorder, Theme.C_DiskStroke);
            Grid.SetRow(_diskActiveGraph, 1);
            _diskPanel.Children.Add(_diskActiveGraph);

            Grid bot1 = new Grid { Margin = new Thickness(0, 2, 0, 8) };
            bot1.Children.Add(new TextBlock { Text = "60 seconds", FontSize = 11, Foreground = Theme.TextSecondary });
            bot1.Children.Add(new TextBlock { Text = "0", FontSize = 11, Foreground = Theme.TextSecondary, HorizontalAlignment = HorizontalAlignment.Right });
            Grid.SetRow(bot1, 2);
            _diskPanel.Children.Add(bot1);

            Grid top2 = new Grid { Margin = new Thickness(0, 0, 0, 3) };
            top2.Children.Add(new TextBlock { Text = "Disk transfer rate (Read solid / Write dashed)", FontSize = 11.5, Foreground = Theme.TextSecondary });
            _diskTransferTopRight = new TextBlock { Text = "10 MB/s", FontSize = 11.5, Foreground = Theme.TextSecondary, HorizontalAlignment = HorizontalAlignment.Right };
            top2.Children.Add(_diskTransferTopRight);
            Grid.SetRow(top2, 3);
            _diskPanel.Children.Add(top2);

            _diskTransferGraph = new TaskGraphControl { SecondaryIsDashedLine = true };
            _diskTransferGraph.SetColors(Theme.C_DiskStroke, Theme.C_DiskFill, Theme.C_DiskBorder, Color.FromRgb(0x9A, 0xE6, 0x6E));
            Grid.SetRow(_diskTransferGraph, 4);
            _diskPanel.Children.Add(_diskTransferGraph);

            Grid bot2 = new Grid { Margin = new Thickness(0, 2, 0, 0) };
            bot2.Children.Add(new TextBlock { Text = "60 seconds", FontSize = 11, Foreground = Theme.TextSecondary });
            bot2.Children.Add(new TextBlock { Text = "0", FontSize = 11, Foreground = Theme.TextSecondary, HorizontalAlignment = HorizontalAlignment.Right });
            Grid.SetRow(bot2, 5);
            _diskPanel.Children.Add(bot2);

            _graphHost.Children.Add(_diskPanel);
        }

        private void BuildNetGraphPanel()
        {
            _netPanel = new Grid { Visibility = Visibility.Collapsed };
            _netPanel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            _netPanel.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            _netPanel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            Grid topCap = new Grid { Margin = new Thickness(0, 0, 0, 3) };
            topCap.Children.Add(new TextBlock { Text = "Throughput (Receive solid / Send dashed)", FontSize = 11.5, Foreground = Theme.TextSecondary });
            _netTopRight = new TextBlock { Text = "100 Kbps", FontSize = 11.5, Foreground = Theme.TextSecondary, HorizontalAlignment = HorizontalAlignment.Right };
            topCap.Children.Add(_netTopRight);
            Grid.SetRow(topCap, 0);
            _netPanel.Children.Add(topCap);

            _netMainGraph = new TaskGraphControl { SecondaryIsDashedLine = true };
            _netMainGraph.SetColors(Theme.C_NetStroke, Theme.C_NetFill, Theme.C_NetBorder, Color.FromRgb(0xF0, 0x9C, 0xB8));
            Grid.SetRow(_netMainGraph, 1);
            _netPanel.Children.Add(_netMainGraph);

            Grid botCap = new Grid { Margin = new Thickness(0, 3, 0, 0) };
            botCap.Children.Add(new TextBlock { Text = "60 seconds", FontSize = 11.5, Foreground = Theme.TextSecondary });
            botCap.Children.Add(new TextBlock { Text = "0", FontSize = 11.5, Foreground = Theme.TextSecondary, HorizontalAlignment = HorizontalAlignment.Right });
            Grid.SetRow(botCap, 2);
            _netPanel.Children.Add(botCap);

            _graphHost.Children.Add(_netPanel);
        }

        private void BuildGpuGraphPanel()
        {
            _gpuPanel = new Grid { Visibility = Visibility.Collapsed };
            _gpuPanel.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1.6, GridUnitType.Star) });
            _gpuPanel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            _gpuPanel.RowDefinitions.Add(new RowDefinition { Height = new GridLength(0.8, GridUnitType.Star) });

            UniformGrid engGrid = new UniformGrid { Columns = 2, Rows = 2 };
            _gpu3dGraph = AddMiniGpuBox(engGrid, "3D");
            _gpuCopyGraph = AddMiniGpuBox(engGrid, "Copy");
            _gpuDecGraph = AddMiniGpuBox(engGrid, "Video Decode");
            _gpuProcGraph = AddMiniGpuBox(engGrid, "Video Processing");
            Grid.SetRow(engGrid, 0);
            _gpuPanel.Children.Add(engGrid);

            Grid memHdr = new Grid { Margin = new Thickness(0, 8, 0, 3) };
            memHdr.Children.Add(new TextBlock { Text = "Shared GPU memory usage", FontSize = 11.5, Foreground = Theme.TextSecondary });
            _gpuMemTopRight = new TextBlock { Text = "12.0 GB", FontSize = 11.5, Foreground = Theme.TextSecondary, HorizontalAlignment = HorizontalAlignment.Right };
            memHdr.Children.Add(_gpuMemTopRight);
            Grid.SetRow(memHdr, 1);
            _gpuPanel.Children.Add(memHdr);

            _gpuMemGraph = new TaskGraphControl();
            _gpuMemGraph.SetColors(Theme.C_GpuStroke, Theme.C_GpuFill, Theme.C_GpuBorder, Theme.C_GpuStroke);
            Grid.SetRow(_gpuMemGraph, 2);
            _gpuPanel.Children.Add(_gpuMemGraph);

            _graphHost.Children.Add(_gpuPanel);
        }

        private TaskGraphControl AddMiniGpuBox(UniformGrid parent, string title)
        {
            Grid cell = new Grid { Margin = new Thickness(2) };
            cell.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            cell.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            Grid hdr = new Grid { Margin = new Thickness(0, 0, 0, 2) };
            hdr.Children.Add(new TextBlock { Text = title, FontSize = 11, Foreground = Theme.TextSecondary });
            hdr.Children.Add(new TextBlock { Text = "100%", FontSize = 10.5, Foreground = Theme.TextMuted, HorizontalAlignment = HorizontalAlignment.Right });
            Grid.SetRow(hdr, 0);
            cell.Children.Add(hdr);

            TaskGraphControl g = new TaskGraphControl { StrokeThickness = 1.2 };
            g.SetColors(Theme.C_GpuStroke, Theme.C_GpuFill, Theme.C_GpuBorder, Theme.C_GpuStroke);
            Grid.SetRow(g, 1);
            cell.Children.Add(g);

            parent.Children.Add(cell);
            return g;
        }

        private void BuildQuickPowerBar()
        {
            _quickPowerBar = new Border
            {
                Background = Theme.Brush(Color.FromRgb(0x25, 0x25, 0x25)),
                BorderBrush = Theme.BorderBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(12, 8, 12, 8),
                Margin = new Thickness(0, 2, 0, 0)
            };

            Grid g = new Grid();
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            Grid top = new Grid { Margin = new Thickness(0, 0, 0, 6) };
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            Grid leftInfo = new Grid { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) };
            leftInfo.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            leftInfo.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            TextBlock bolt = new TextBlock
            {
                Text = "\uE945",
                FontFamily = Theme.IconFont,
                FontSize = 13,
                Foreground = Theme.PowerWarn,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 6, 0)
            };
            Grid.SetColumn(bolt, 0);
            leftInfo.Children.Add(bolt);
            _txtQuickPowerInfo = new TextBlock
            {
                Text = "Power Change  |  Loading power plans...",
                FontSize = 11.8,
                FontWeight = FontWeights.SemiBold,
                Foreground = Theme.TextPrimary,
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            Grid.SetColumn(_txtQuickPowerInfo, 1);
            leftInfo.Children.Add(_txtQuickPowerInfo);
            Grid.SetColumn(leftInfo, 0);
            top.Children.Add(leftInfo);

            Button btnTune = new Button
            {
                Style = (Style)Application.Current.FindResource("ToolbarButton"),
                HorizontalAlignment = HorizontalAlignment.Right,
                Padding = new Thickness(8, 2, 8, 2)
            };
            Grid.SetColumn(btnTune, 1);
            StackPanel tsp = new StackPanel { Orientation = Orientation.Horizontal };
            tsp.Children.Add(new TextBlock
            {
                Text = "\uE9E9",
                FontFamily = Theme.IconFont,
                FontSize = 11.5,
                Foreground = Theme.Accent,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 5, 0)
            });
            tsp.Children.Add(new TextBlock
            {
                Text = "Advanced Power Tuning",
                FontSize = 11.5,
                Foreground = Theme.Accent,
                VerticalAlignment = VerticalAlignment.Center
            });
            btnTune.Content = tsp;
            btnTune.Click += delegate { if (RequestOpenPowerTab != null) RequestOpenPowerTab(); };
            top.Children.Add(btnTune);

            Grid.SetRow(top, 0);
            g.Children.Add(top);

            _quickPlanButtons = new WrapPanel { Orientation = Orientation.Horizontal };
            Grid.SetRow(_quickPlanButtons, 1);
            g.Children.Add(_quickPlanButtons);

            _quickPowerBar.Child = g;
        }

        public void RefreshPowerPlans()
        {
            _cachedPlans = PowerManager.GetAllPlans();
            Guid activeId = PowerManager.GetActivePlanGuid();

            _quickPlanButtons.Children.Clear();
            string activeShort = "Power Plan";

            foreach (PowerPlanInfo plan in _cachedPlans)
            {
                PowerPlanInfo captured = plan;
                bool isActive = plan.Id == activeId;
                string shortLabel = PowerManager.GetShortPlanLabel(plan.Name);
                if (isActive) activeShort = shortLabel;

                Color accentCol = GuessPlanColor(plan.Name);

                Button b = new Button
                {
                    Margin = new Thickness(0, 0, 6, 3),
                    Padding = new Thickness(10, 4, 10, 4),
                    Cursor = Cursors.Hand,
                    ToolTip = string.Format("{0}\nAC: Min {1}%, Max {2}%, Cap {3}, Boost: {4}",
                        plan.Name, plan.MinCpuAC, plan.MaxCpuAC,
                        plan.MaxFreqAC == 0 ? "Unlimited" : (plan.MaxFreqAC + " MHz"),
                        PowerManager.FormatBoostMode(plan.BoostAC))
                };

                Border bd = new Border
                {
                    CornerRadius = new CornerRadius(4),
                    Padding = new Thickness(9, 4, 9, 4),
                    BorderThickness = new Thickness(1),
                    Background = isActive
                        ? Theme.Brush(Color.FromArgb(0x45, accentCol.R, accentCol.G, accentCol.B))
                        : Theme.Brush(Color.FromRgb(0x2D, 0x2D, 0x2D)),
                    BorderBrush = isActive ? Theme.Brush(accentCol) : Theme.BorderBrush
                };

                StackPanel sp = new StackPanel { Orientation = Orientation.Horizontal };
                Border dot = new Border
                {
                    Width = 7,
                    Height = 7,
                    CornerRadius = new CornerRadius(4),
                    Background = Theme.Brush(accentCol),
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, 0, 6, 0)
                };
                sp.Children.Add(dot);
                sp.Children.Add(new TextBlock
                {
                    Text = shortLabel,
                    FontSize = 11.5,
                    FontWeight = isActive ? FontWeights.SemiBold : FontWeights.Normal,
                    Foreground = isActive ? Theme.TextPrimary : Theme.TextSecondary,
                    VerticalAlignment = VerticalAlignment.Center
                });
                bd.Child = sp;

                // Minimal clean template
                ControlTemplate tpl = new ControlTemplate(typeof(Button));
                FrameworkElementFactory presenter = new FrameworkElementFactory(typeof(ContentPresenter));
                tpl.VisualTree = presenter;
                b.Template = tpl;
                b.Content = bd;

                b.Click += delegate
                {
                    PowerManager.SetActivePlan(captured.Id);
                    RefreshPowerPlans();
                    if (PowerPlanChanged != null) PowerPlanChanged();
                };
                _quickPlanButtons.Children.Add(b);
            }

            _txtPowerPill.Text = activeShort;
        }

        private void RebuildPowerDropdown()
        {
            _powerDropdown.Items.Clear();
            _cachedPlans = PowerManager.GetAllPlans();
            Guid active = PowerManager.GetActivePlanGuid();

            foreach (PowerPlanInfo plan in _cachedPlans)
            {
                PowerPlanInfo captured = plan;
                MenuItem mi = new MenuItem
                {
                    Header = plan.Name,
                    IsCheckable = true,
                    IsChecked = (plan.Id == active)
                };
                mi.Click += delegate
                {
                    PowerManager.SetActivePlan(captured.Id);
                    RefreshPowerPlans();
                    if (PowerPlanChanged != null) PowerPlanChanged();
                };
                _powerDropdown.Items.Add(mi);
            }

            _powerDropdown.Items.Add(new Separator());
            MenuItem miTune = new MenuItem { Header = "Open Power Change tuning..." };
            miTune.Click += delegate { if (RequestOpenPowerTab != null) RequestOpenPowerTab(); };
            _powerDropdown.Items.Add(miTune);
        }

        public static Color GuessPlanColor(string name)
        {
            string u = (name ?? "").ToUpperInvariant();
            if (u.Contains("HIGH") || u.Contains("MAX") || u.Contains("ULTIMATE") || u.Contains("GASPOL") || u.Contains("PERF"))
                return Theme.C_PowerHigh;
            if (u.Contains("HEMAT") || u.Contains("ECO") || u.Contains("SAVER") || u.Contains("MACBOOK") || u.Contains("LOW"))
                return Theme.C_PowerEco;
            return Theme.C_PowerBal;
        }

        private void EnsureBaseSidebarCards()
        {
            if (!_cards.ContainsKey("CPU"))
                AddSidebarCard("CPU", "CPU", "0%  -- GHz", "", Theme.C_CpuStroke, Theme.C_CpuFill, Theme.C_CpuBorder);
            if (!_cards.ContainsKey("Memory"))
                AddSidebarCard("Memory", "Memory", "-- / -- GB", "", Theme.C_MemStroke, Theme.C_MemFill, Theme.C_MemBorder);
        }

        private void RebuildDynamicSidebarCards(TelemetrySnapshot snap)
        {
            string structKey = string.Join("|", snap.Disks.Select(d => d.InstanceName).ToArray())
                + "||" + string.Join("|", snap.Networks.Select(n => n.Id).ToArray())
                + "||" + snap.Gpu.Name;
            if (structKey == _diskNetStructureKey) return;
            _diskNetStructureKey = structKey;

            _sidebarStack.Children.Clear();
            _cards.Clear();

            AddSidebarCard("CPU", "CPU", "0%  -- GHz", "", Theme.C_CpuStroke, Theme.C_CpuFill, Theme.C_CpuBorder);
            AddSidebarCard("Memory", "Memory", "-- / -- GB", "", Theme.C_MemStroke, Theme.C_MemFill, Theme.C_MemBorder);

            foreach (DiskTelemetry d in snap.Disks)
                AddSidebarCard("DISK:" + d.InstanceName, d.DisplayTitle, d.DiskType, "0%", Theme.C_DiskStroke, Theme.C_DiskFill, Theme.C_DiskBorder);

            foreach (NetTelemetry n in snap.Networks)
                AddSidebarCard("NET:" + n.Id, n.CategoryTitle, n.Name, "S: 0 R: 0 Kbps", Theme.C_NetStroke, Theme.C_NetFill, Theme.C_NetBorder);

            AddSidebarCard("GPU", "GPU 0", snap.Gpu.Name, "0%", Theme.C_GpuStroke, Theme.C_GpuFill, Theme.C_GpuBorder);

            if (!_cards.ContainsKey(_selectedKey))
                _selectedKey = "CPU";
            SelectCard(_selectedKey);
        }

        private void AddSidebarCard(string key, string title, string line1, string line2, Color stroke, Color fill, Color border)
        {
            Border root = new Border
            {
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(8, 8, 8, 8),
                Margin = new Thickness(0, 0, 0, 3),
                Background = Brushes.Transparent,
                BorderBrush = Brushes.Transparent,
                BorderThickness = new Thickness(1),
                Cursor = Cursors.Hand
            };

            Grid g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(64) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            TaskGraphControl spark = new TaskGraphControl
            {
                Width = 62,
                Height = 42,
                ShowGrid = false,
                StrokeThickness = 1.1,
                VerticalAlignment = VerticalAlignment.Center
            };
            spark.SetColors(stroke, fill, border, stroke);
            Grid.SetColumn(spark, 0);
            g.Children.Add(spark);

            StackPanel txtStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            TextBlock tbTitle = new TextBlock
            {
                Text = title,
                FontSize = 13.5,
                FontWeight = FontWeights.Normal,
                Foreground = Theme.TextPrimary,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            TextBlock tbL1 = new TextBlock
            {
                Text = line1,
                FontSize = 11.5,
                Foreground = Theme.TextSecondary,
                TextTrimming = TextTrimming.CharacterEllipsis,
                Margin = new Thickness(0, 1, 0, 0)
            };
            TextBlock tbL2 = new TextBlock
            {
                Text = line2,
                FontSize = 11.5,
                Foreground = Theme.TextSecondary,
                TextTrimming = TextTrimming.CharacterEllipsis,
                Visibility = string.IsNullOrEmpty(line2) ? Visibility.Collapsed : Visibility.Visible
            };
            txtStack.Children.Add(tbTitle);
            txtStack.Children.Add(tbL1);
            txtStack.Children.Add(tbL2);
            Grid.SetColumn(txtStack, 2);
            g.Children.Add(txtStack);

            root.Child = g;

            string capturedKey = key;
            root.MouseEnter += delegate
            {
                if (_selectedKey != capturedKey)
                    root.Background = Theme.BgCardHover;
            };
            root.MouseLeave += delegate
            {
                if (_selectedKey != capturedKey)
                    root.Background = Brushes.Transparent;
            };
            root.MouseLeftButtonDown += delegate
            {
                SelectCard(capturedKey);
                if (_lastSnap != null) RenderDetail(_lastSnap);
            };

            SidebarCard card = new SidebarCard
            {
                Key = key,
                Root = root,
                Spark = spark,
                Title = tbTitle,
                Line1 = tbL1,
                Line2 = tbL2
            };
            _cards[key] = card;
            _sidebarStack.Children.Add(root);
        }

        private void SelectCard(string key)
        {
            _selectedKey = key;
            foreach (KeyValuePair<string, SidebarCard> kv in _cards)
            {
                bool sel = kv.Key == key;
                kv.Value.Root.Background = sel ? Theme.BgCardSelect : Brushes.Transparent;
                kv.Value.Root.BorderBrush = sel ? Theme.Brush(Color.FromRgb(0x3D, 0x3D, 0x3D)) : Brushes.Transparent;
            }
            UpdateGraphVisibility();
        }

        private void UpdateGraphVisibility()
        {
            bool isCpu = _selectedKey == "CPU";
            bool isMem = _selectedKey == "Memory";
            bool isDisk = _selectedKey.StartsWith("DISK:");
            bool isNet = _selectedKey.StartsWith("NET:");
            bool isGpu = _selectedKey == "GPU";

            _cpuOverallPanel.Visibility = (isCpu && !_showLogicalCores) ? Visibility.Visible : Visibility.Collapsed;
            _cpuCoresGrid.Visibility = (isCpu && _showLogicalCores) ? Visibility.Visible : Visibility.Collapsed;
            _memPanel.Visibility = isMem ? Visibility.Visible : Visibility.Collapsed;
            _diskPanel.Visibility = isDisk ? Visibility.Visible : Visibility.Collapsed;
            _netPanel.Visibility = isNet ? Visibility.Visible : Visibility.Collapsed;
            _gpuPanel.Visibility = isGpu ? Visibility.Visible : Visibility.Collapsed;
        }

        public void UpdateTelemetry(TelemetrySnapshot snap)
        {
            if (snap == null) return;
            _lastSnap = snap;

            RebuildDynamicSidebarCards(snap);

            double dispMhz = _useRealActualGhz ? snap.CpuActualMHz : snap.CpuStandardMHz;
            double dispGhz = dispMhz / 1000.0;

            // Update Left Sidebar Sparklines & Labels (ALWAYS running even if another card is selected!)
            SidebarCard cCpu;
            if (_cards.TryGetValue("CPU", out cCpu))
            {
                cCpu.Spark.SetData(snap.CpuHistory, null, 100.0, snap.TickCount);
                cCpu.Line1.Text = string.Format("{0:0}%  {1:0.00} GHz", snap.CpuPercent, dispGhz);
            }

            SidebarCard cMem;
            if (_cards.TryGetValue("Memory", out cMem))
            {
                cMem.Spark.SetData(snap.MemHistory, null, 100.0, snap.TickCount);
                cMem.Line1.Text = string.Format("{0:0.0}/{1:0.0} GB ({2:0}%)", snap.MemUsedGB, snap.MemTotalGB, snap.MemPercent);
            }

            foreach (DiskTelemetry d in snap.Disks)
            {
                SidebarCard cd;
                if (_cards.TryGetValue("DISK:" + d.InstanceName, out cd))
                {
                    cd.Spark.SetData(d.ActiveHistory.Snapshot(), null, 100.0, snap.TickCount);
                    cd.Line1.Text = d.DiskType;
                    cd.Line2.Text = string.Format("{0:0}%", d.ActivePercent);
                    cd.Line2.Visibility = Visibility.Visible;
                }
            }

            foreach (NetTelemetry n in snap.Networks)
            {
                SidebarCard cn;
                if (_cards.TryGetValue("NET:" + n.Id, out cn))
                {
                    cn.Spark.SecondaryIsDashedLine = true;
                    cn.Spark.SetData(n.RecvHistory.Snapshot(), n.SendHistory.Snapshot(), n.GraphScaleBps, snap.TickCount);
                    cn.Line1.Text = n.Name;
                    cn.Line2.Text = string.Format("S: {0} R: {1}",
                        CompactNetRate(n.SendBitsPerSec), CompactNetRate(n.RecvBitsPerSec));
                    cn.Line2.Visibility = Visibility.Visible;
                }
            }

            SidebarCard cGpu;
            if (_cards.TryGetValue("GPU", out cGpu))
            {
                cGpu.Spark.SetData(snap.Gpu.OverallHistory.Snapshot(), null, 100.0, snap.TickCount);
                cGpu.Line1.Text = snap.Gpu.Name;
                cGpu.Line2.Text = string.Format("{0:0}%", snap.Gpu.OverallPercent);
                cGpu.Line2.Visibility = Visibility.Visible;
            }

            // Update Quick Power Bar live status
            string shortPlan = PowerManager.GetShortPlanLabel(snap.ActivePlanName);
            _txtPowerPill.Text = shortPlan;
            _txtQuickPowerInfo.Text = string.Format("Power: {0}  |  {1:0.00} GHz ({2:0} MHz)  |  {3}",
                shortPlan, snap.CpuActualMHz / 1000.0, snap.CpuActualMHz, snap.Battery.SummaryText);

            RenderDetail(snap);
        }

        private void RenderDetail(TelemetrySnapshot snap)
        {
            double dispMhz = _useRealActualGhz ? snap.CpuActualMHz : snap.CpuStandardMHz;
            double dispGhz = dispMhz / 1000.0;

            if (_selectedKey == "CPU")
            {
                _lblDetailTitle.Text = "CPU";
                _lblDetailSubtitle.Text = snap.CpuName;

                if (_showLogicalCores)
                {
                    for (int i = 0; i < _coreGraphs.Count && i < snap.CoreHistories.Count; i++)
                    {
                        _coreGraphs[i].SetData(snap.CoreHistories[i], null, 100.0, snap.TickCount);
                        double cv = i < snap.CoreCurrents.Length ? snap.CoreCurrents[i] : 0;
                        _coreLabels[i].Text = string.Format("CPU {0}  ({1:0}%)", i, cv);
                    }
                }
                else
                {
                    _cpuMainGraph.SetData(snap.CpuHistory, _showKernelTimes ? snap.CpuKernelHistory : null, 100.0, snap.TickCount);
                }

                string upStr = string.Format("{0}:{1:00}:{2:00}:{3:00}",
                    snap.Uptime.Days, snap.Uptime.Hours, snap.Uptime.Minutes, snap.Uptime.Seconds);

                SetLeftStats(new List<List<KeyValuePair<string, string>>>
                {
                    new List<KeyValuePair<string, string>>
                    {
                        new KeyValuePair<string, string>("Utilization", string.Format("{0:0}%", snap.CpuPercent)),
                        new KeyValuePair<string, string>(_useRealActualGhz ? "Speed" : "Speed (Win)", string.Format("{0:0.00} GHz", dispGhz))
                    },
                    new List<KeyValuePair<string, string>>
                    {
                        new KeyValuePair<string, string>("Processes", snap.ProcessCount.ToString()),
                        new KeyValuePair<string, string>("Threads", snap.ThreadCount.ToString()),
                        new KeyValuePair<string, string>("Handles", snap.HandleCount.ToString())
                    },
                    new List<KeyValuePair<string, string>>
                    {
                        new KeyValuePair<string, string>("Up time", upStr)
                    }
                });

                SetRightSpecs(new List<KeyValuePair<string, string>>
                {
                    new KeyValuePair<string, string>("Base speed:", string.Format("{0:0.00} GHz", snap.CpuBaseGHz)),
                    new KeyValuePair<string, string>("Sockets:", snap.Sockets.ToString()),
                    new KeyValuePair<string, string>("Cores:", snap.Cores.ToString()),
                    new KeyValuePair<string, string>("Logical processors:", snap.LogicalProcessors.ToString()),
                    new KeyValuePair<string, string>("Virtualization:", snap.Virtualization),
                    new KeyValuePair<string, string>("L1 cache:", snap.L1Cache),
                    new KeyValuePair<string, string>("L2 cache:", snap.L2Cache),
                    new KeyValuePair<string, string>("L3 cache:", snap.L3Cache)
                });
            }
            else if (_selectedKey == "Memory")
            {
                _lblDetailTitle.Text = "Memory";
                _lblDetailSubtitle.Text = string.Format("{0:0.0} GB", snap.MemInstalledGB);
                _memTopRight.Text = string.Format("{0:0.0} GB", snap.MemTotalGB);
                _memMainGraph.SetData(snap.MemHistory, null, 100.0, snap.TickCount);
                _memCompBar.SetBreakdown(snap.MemUsedGB * 1024.0, snap.MemModifiedMB, snap.MemStandbyMB, snap.MemFreeMB);

                SetLeftStats(new List<List<KeyValuePair<string, string>>>
                {
                    new List<KeyValuePair<string, string>>
                    {
                        new KeyValuePair<string, string>("In use", string.Format("{0:0.0} GB", snap.MemUsedGB)),
                        new KeyValuePair<string, string>("Available", string.Format("{0:0.0} GB", snap.MemAvailGB))
                    },
                    new List<KeyValuePair<string, string>>
                    {
                        new KeyValuePair<string, string>("Committed", string.Format("{0:0.0}/{1:0.0} GB", snap.MemCommittedGB, snap.MemCommitLimitGB)),
                        new KeyValuePair<string, string>("Cached", string.Format("{0:0.0} GB", snap.MemCachedGB))
                    },
                    new List<KeyValuePair<string, string>>
                    {
                        new KeyValuePair<string, string>("Paged pool", string.Format("{0:0} MB", snap.MemPagedPoolMB)),
                        new KeyValuePair<string, string>("Non-paged pool", string.Format("{0:0} MB", snap.MemNonPagedPoolMB))
                    }
                });

                SetRightSpecs(new List<KeyValuePair<string, string>>
                {
                    new KeyValuePair<string, string>("Speed:", snap.MemSpeedText),
                    new KeyValuePair<string, string>("Slots used:", snap.MemSlotsText),
                    new KeyValuePair<string, string>("Form factor:", snap.MemFormFactor),
                    new KeyValuePair<string, string>("Hardware reserved:", snap.MemHwReservedText)
                });
            }
            else if (_selectedKey.StartsWith("DISK:"))
            {
                string inst = _selectedKey.Substring(5);
                DiskTelemetry d = snap.Disks.FirstOrDefault(x => x.InstanceName == inst);
                if (d == null) return;

                _lblDetailTitle.Text = d.DisplayTitle;
                _lblDetailSubtitle.Text = d.Model;

                _diskActiveGraph.SetData(d.ActiveHistory.Snapshot(), null, 100.0, snap.TickCount);
                double[] rHist = d.ReadHistory.Snapshot();
                double[] wHist = d.WriteHistory.Snapshot();
                double maxIo = Math.Max(1024.0 * 1024.0, Math.Max(rHist.Max(), wHist.Max()) * 1.25);
                _diskTransferTopRight.Text = TelemetryEngine.FormatBytesPerSec(maxIo);
                _diskTransferGraph.SetData(rHist, wHist, maxIo, snap.TickCount);

                SetLeftStats(new List<List<KeyValuePair<string, string>>>
                {
                    new List<KeyValuePair<string, string>>
                    {
                        new KeyValuePair<string, string>("Active time", string.Format("{0:0}%", d.ActivePercent)),
                        new KeyValuePair<string, string>("Average response time", string.Format("{0:0.0} ms", d.AvgResponseMs))
                    },
                    new List<KeyValuePair<string, string>>
                    {
                        new KeyValuePair<string, string>("Read speed", TelemetryEngine.FormatBytesPerSec(d.ReadBytesPerSec)),
                        new KeyValuePair<string, string>("Write speed", TelemetryEngine.FormatBytesPerSec(d.WriteBytesPerSec))
                    }
                });

                SetRightSpecs(new List<KeyValuePair<string, string>>
                {
                    new KeyValuePair<string, string>("Capacity:", string.Format("{0:0} GB", d.CapacityGB)),
                    new KeyValuePair<string, string>("Formatted:", string.Format("{0:0} GB", d.FormattedGB)),
                    new KeyValuePair<string, string>("System disk:", d.IsSystemDisk ? "Yes" : "No"),
                    new KeyValuePair<string, string>("Page file:", d.HasPageFile ? "Yes" : "No"),
                    new KeyValuePair<string, string>("Type:", d.DiskType)
                });
            }
            else if (_selectedKey.StartsWith("NET:"))
            {
                string id = _selectedKey.Substring(4);
                NetTelemetry n = snap.Networks.FirstOrDefault(x => x.Id == id);
                if (n == null) return;

                _lblDetailTitle.Text = n.CategoryTitle;
                _lblDetailSubtitle.Text = n.Description;
                _netTopRight.Text = TelemetryEngine.FormatBitsPerSec(n.GraphScaleBps);
                _netMainGraph.SetData(n.RecvHistory.Snapshot(), n.SendHistory.Snapshot(), n.GraphScaleBps, snap.TickCount);

                SetLeftStats(new List<List<KeyValuePair<string, string>>>
                {
                    new List<KeyValuePair<string, string>>
                    {
                        new KeyValuePair<string, string>("Send", TelemetryEngine.FormatBitsPerSec(n.SendBitsPerSec)),
                        new KeyValuePair<string, string>("Receive", TelemetryEngine.FormatBitsPerSec(n.RecvBitsPerSec))
                    }
                });

                List<KeyValuePair<string, string>> specs = new List<KeyValuePair<string, string>>
                {
                    new KeyValuePair<string, string>("Adapter name:", n.Name),
                    new KeyValuePair<string, string>("Connection type:", n.ConnectionType),
                    new KeyValuePair<string, string>("Status:", n.Status),
                    new KeyValuePair<string, string>("Link speed:", n.LinkSpeedBps > 0 ? TelemetryEngine.FormatBitsPerSec(n.LinkSpeedBps) : "Disconnected"),
                    new KeyValuePair<string, string>("IPv4 address:", string.IsNullOrEmpty(n.IPv4) ? "--" : n.IPv4),
                    new KeyValuePair<string, string>("IPv6 address:", string.IsNullOrEmpty(n.IPv6) ? "--" : n.IPv6)
                };
                if (n.IsWifi && !string.IsNullOrEmpty(n.Ssid))
                    specs.Insert(1, new KeyValuePair<string, string>("SSID:", n.Ssid));
                SetRightSpecs(specs);
            }
            else if (_selectedKey == "GPU")
            {
                GpuTelemetry g = snap.Gpu;
                _lblDetailTitle.Text = "GPU 0";
                _lblDetailSubtitle.Text = g.Name;

                _gpu3dGraph.SetData(g.Eng3DHistory.Snapshot(), null, 100.0, snap.TickCount);
                _gpuCopyGraph.SetData(g.EngCopyHistory.Snapshot(), null, 100.0, snap.TickCount);
                _gpuDecGraph.SetData(g.EngDecodeHistory.Snapshot(), null, 100.0, snap.TickCount);
                _gpuProcGraph.SetData(g.EngProcessHistory.Snapshot(), null, 100.0, snap.TickCount);
                _gpuMemTopRight.Text = string.Format("{0:0.0} GB", g.SharedTotalMB / 1024.0);
                _gpuMemGraph.SetData(g.SharedMemHistory.Snapshot(), null, 100.0, snap.TickCount);

                SetLeftStats(new List<List<KeyValuePair<string, string>>>
                {
                    new List<KeyValuePair<string, string>>
                    {
                        new KeyValuePair<string, string>("Utilization", string.Format("{0:0}%", g.OverallPercent)),
                        new KeyValuePair<string, string>("3D Engine", string.Format("{0:0}%", g.Eng3D))
                    },
                    new List<KeyValuePair<string, string>>
                    {
                        new KeyValuePair<string, string>("Dedicated GPU memory", string.Format("{0:0} MB / {1:0} MB", g.DedicatedUsedMB, g.DedicatedTotalMB)),
                        new KeyValuePair<string, string>("Shared GPU memory", string.Format("{0:0.0} / {1:0.0} GB", g.SharedUsedMB / 1024.0, g.SharedTotalMB / 1024.0))
                    }
                });

                SetRightSpecs(new List<KeyValuePair<string, string>>
                {
                    new KeyValuePair<string, string>("Driver version:", g.DriverVersion),
                    new KeyValuePair<string, string>("Driver date:", g.DriverDate),
                    new KeyValuePair<string, string>("DirectX version:", g.DirectXVersion),
                    new KeyValuePair<string, string>("Physical location:", g.PhysicalLocation)
                });
            }
        }

        private void SetLeftStats(List<List<KeyValuePair<string, string>>> rows)
        {
            _leftStatsStack.Children.Clear();
            foreach (List<KeyValuePair<string, string>> row in rows)
            {
                WrapPanel wp = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
                foreach (KeyValuePair<string, string> item in row)
                {
                    StackPanel sp = new StackPanel { Margin = new Thickness(0, 0, 16, 0), MinWidth = 64 };
                    sp.Children.Add(new TextBlock
                    {
                        Text = item.Key,
                        FontSize = 11.5,
                        Foreground = Theme.TextSecondary
                    });
                    sp.Children.Add(new TextBlock
                    {
                        Text = item.Value,
                        FontFamily = Theme.DisplayFont,
                        FontSize = 21,
                        FontWeight = FontWeights.Normal,
                        Foreground = Theme.TextPrimary,
                        Margin = new Thickness(0, 1, 0, 0)
                    });
                    wp.Children.Add(sp);
                }
                _leftStatsStack.Children.Add(wp);
            }
        }

        private void SetRightSpecs(List<KeyValuePair<string, string>> specs)
        {
            _rightSpecGrid.RowDefinitions.Clear();
            _rightSpecGrid.Children.Clear();

            for (int i = 0; i < specs.Count; i++)
            {
                _rightSpecGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

                TextBlock k = new TextBlock
                {
                    Text = specs[i].Key,
                    FontSize = 12,
                    Foreground = Theme.TextSecondary,
                    Margin = new Thickness(0, 1, 8, 2)
                };
                TextBlock v = new TextBlock
                {
                    Text = specs[i].Value,
                    FontSize = 12,
                    Foreground = Theme.TextPrimary,
                    Margin = new Thickness(0, 1, 0, 2),
                    TextTrimming = TextTrimming.CharacterEllipsis
                };
                Grid.SetRow(k, i);
                Grid.SetColumn(k, 0);
                Grid.SetRow(v, i);
                Grid.SetColumn(v, 1);
                _rightSpecGrid.Children.Add(k);
                _rightSpecGrid.Children.Add(v);
            }
        }

        private static string CompactNetRate(double bps)
        {
            if (bps < 1000000.0) return string.Format("{0:0.0} Kbps", bps / 1000.0);
            return string.Format("{0:0.0} Mbps", bps / 1000000.0);
        }

        private void CopySummaryToClipboard()
        {
            if (_lastSnap == null) return;
            try
            {
                string txt = string.Format(
                    "CPU: {0} | {1:0}% @ {2:0.00} GHz ({3:0} MHz)\r\nMemory: {4:0.0} / {5:0.0} GB ({6:0}%)\r\nProcesses: {7} | Threads: {8} | Handles: {9}\r\nPower Plan: {10} | {11}",
                    _lastSnap.CpuName, _lastSnap.CpuPercent, _lastSnap.CpuActualMHz / 1000.0, _lastSnap.CpuActualMHz,
                    _lastSnap.MemUsedGB, _lastSnap.MemTotalGB, _lastSnap.MemPercent,
                    _lastSnap.ProcessCount, _lastSnap.ThreadCount, _lastSnap.HandleCount,
                    _lastSnap.ActivePlanName, _lastSnap.Battery.SummaryText);
                Clipboard.SetText(txt);
            }
            catch { }
        }
    }
}
