using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Shell;

namespace TaskManagerPro
{
    public class MainWindow : Window
    {
        private class NavItem
        {
            public string Key;
            public Border Root;
            public Border Indicator;
            public TextBlock Icon;
            public TextBlock Label;
            public Color? CustomIconColor;
        }

        private readonly AppSettings _settings;
        private readonly TelemetryEngine _engine;

        private Border _rootFrame;
        private ColumnDefinition _navCol;
        private bool _navCollapsed = false;
        private Border _watermarkBadge;
        private readonly Dictionary<string, NavItem> _navItems = new Dictionary<string, NavItem>();
        private string _activePage = "Performance";

        private TextBlock _txtMaxGlyph;
        private Grid _pageHost;

        private PerformanceView _perfView;
        private ProcessesView _procView;
        private PowerView _powerView;
        private AppHistoryView _appHistView;
        private StartupAppsView _startupView;
        private UsersView _usersView;
        private DetailsView _detailsView;
        private ServicesView _servicesView;
        private SettingsView _settingsView;

        public MainWindow()
        {
            _settings = AppSettings.Load();
            _engine = new TelemetryEngine();

            Title = "Task Manager";
            Width = 1020;
            Height = 632;
            MinWidth = 820;
            MinHeight = 520;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Background = Theme.BgRail;
            Foreground = Theme.TextPrimary;
            FontFamily = Theme.UiFont;
            Topmost = _settings.AlwaysOnTop;

            WindowChrome chrome = new WindowChrome
            {
                CaptionHeight = 36,
                ResizeBorderThickness = new Thickness(6),
                CornerRadius = new CornerRadius(8),
                GlassFrameThickness = new Thickness(0),
                UseAeroCaptionButtons = false
            };
            WindowChrome.SetWindowChrome(this, chrome);

            SourceInitialized += delegate
            {
                NativeApi.ApplyWindows11DarkFrame(new WindowInteropHelper(this).Handle);
            };
            StateChanged += delegate { UpdateMaximizeState(); };

            BuildShell();
            ApplySettings(_settings);

            // Start live telemetry engine on background thread
            _engine.OnSnapshot += OnTelemetrySnapshot;
            _engine.Start(_settings.UpdateIntervalMs);

            // Keyboard shortcuts (Ctrl+Shift+N Run new task, F5 Refresh)
            KeyDown += OnMainKeyDown;

            Closed += delegate
            {
                _engine.OnSnapshot -= OnTelemetrySnapshot;
                _engine.Dispose();
            };

            NavigateTo(_settings.StartPage);
        }

        private void BuildShell()
        {
            _rootFrame = new Border
            {
                Background = Theme.BgRail,
                BorderBrush = Theme.Brush(Color.FromRgb(0x36, 0x36, 0x36)),
                BorderThickness = new Thickness(1)
            };

            Grid outer = new Grid();
            outer.RowDefinitions.Add(new RowDefinition { Height = new GridLength(38) }); // Titlebar
            outer.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // Body

            // ==================== TITLEBAR ====================
            Grid titleBar = new Grid { Background = Theme.BgRail };
            Grid.SetRow(titleBar, 0);

            StackPanel titleLeft = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(14, 0, 0, 0)
            };
            titleLeft.Children.Add(BuildTaskManagerMiniLogo());
            titleLeft.Children.Add(new TextBlock
            {
                Text = NativeApi.IsAdministrator() ? "Task Manager (Administrator)" : "Task Manager",
                FontSize = 12,
                Foreground = Theme.TextPrimary,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(10, 0, 0, 0)
            });
            titleBar.Children.Add(titleLeft);

            // Native-style Windows 11 Caption Buttons
            StackPanel captionBtns = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Stretch
            };

            Button btnMin = MakeCaptionBtn("\uE921", false);
            btnMin.ToolTip = "Minimize";
            btnMin.Click += delegate { WindowState = WindowState.Minimized; };

            _txtMaxGlyph = new TextBlock
            {
                Text = "\uE922",
                FontFamily = Theme.IconFont,
                FontSize = 10,
                Foreground = Theme.TextPrimary,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            Button btnMax = MakeCaptionBtn(null, false);
            btnMax.Content = _txtMaxGlyph;
            btnMax.ToolTip = "Maximize";
            btnMax.Click += delegate
            {
                WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
            };

            Button btnClose = MakeCaptionBtn("\uE8BB", true);
            btnClose.ToolTip = "Close";
            btnClose.Click += delegate { Close(); };

            captionBtns.Children.Add(btnMin);
            captionBtns.Children.Add(btnMax);
            captionBtns.Children.Add(btnClose);
            titleBar.Children.Add(captionBtns);
            outer.Children.Add(titleBar);

            // ==================== BODY (NAV RAIL + CONTENT) ====================
            Grid body = new Grid();
            Grid.SetRow(body, 1);
            _navCol = new ColumnDefinition { Width = new GridLength(202) };
            body.ColumnDefinitions.Add(_navCol);
            body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // Left Navigation Rail
            Grid navRail = new Grid { Background = Theme.BgRail, Margin = new Thickness(4, 2, 4, 8) };
            navRail.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Hamburger
            navRail.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // Main items
            navRail.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Settings pinned bottom

            // Hamburger Button
            Button btnBurger = new Button
            {
                Style = (Style)Application.Current.FindResource("ToolbarButton"),
                HorizontalAlignment = HorizontalAlignment.Left,
                Width = 40,
                Height = 36,
                Margin = new Thickness(2, 2, 0, 8),
                ToolTip = "Toggle navigation pane"
            };
            btnBurger.Content = new TextBlock
            {
                Text = "\uE700",
                FontFamily = Theme.IconFont,
                FontSize = 14,
                Foreground = Theme.TextPrimary
            };
            btnBurger.Click += delegate { ToggleNavRail(); };
            Grid.SetRow(btnBurger, 0);
            navRail.Children.Add(btnBurger);

            // Main Nav List
            StackPanel navStack = new StackPanel();
            AddNavItem(navStack, "Processes", "\uE71D", "Processes", null);
            AddNavItem(navStack, "Performance", "\uE9D9", "Performance", null);
            AddNavItem(navStack, "App history", "\uE81C", "App history", null);
            AddNavItem(navStack, "Startup apps", "\uE7B5", "Startup apps", null);
            AddNavItem(navStack, "Users", "\uE716", "Users", null);
            AddNavItem(navStack, "Details", "\uE8FD", "Details", null);
            AddNavItem(navStack, "Services", "\uE912", "Services", null);

            navStack.Children.Add(new Border
            {
                Height = 1,
                Background = Theme.Brush(Color.FromRgb(0x2E, 0x2E, 0x2E)),
                Margin = new Thickness(10, 8, 10, 8)
            });

            AddNavItem(navStack, "Power", "\uE945", "Power Change", Theme.C_PowerWarn);

            // Subtle developer watermark below Power Change
            TextBlock wmText = new TextBlock
            {
                FontSize = 11,
                FontFamily = Theme.UiFont,
                TextAlignment = TextAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            wmText.Inlines.Add(new System.Windows.Documents.Run("dev by ") { Foreground = Theme.Brush(Color.FromRgb(0x78, 0x82, 0x8E)) });
            wmText.Inlines.Add(new System.Windows.Documents.Run("Abdul Fattah") { Foreground = Theme.Brush(Color.FromRgb(0x9C, 0xCA, 0xE8)), FontWeight = FontWeights.SemiBold });

            _watermarkBadge = new Border
            {
                Background = Theme.Brush(Color.FromRgb(0x1B, 0x1D, 0x20)),
                BorderBrush = Theme.Brush(Color.FromRgb(0x2E, 0x33, 0x3A)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(6),
                Margin = new Thickness(8, 14, 8, 0),
                Padding = new Thickness(8, 6, 8, 6),
                IsHitTestVisible = false,
                Child = wmText
            };
            navStack.Children.Add(_watermarkBadge);

            Grid.SetRow(navStack, 1);
            navRail.Children.Add(navStack);

            // Bottom Settings Item
            StackPanel botNav = new StackPanel();
            AddNavItem(botNav, "Settings", "\uE713", "Settings", null);
            Grid.SetRow(botNav, 2);
            navRail.Children.Add(botNav);

            Grid.SetColumn(navRail, 0);
            body.Children.Add(navRail);

            // Right Page Surface (Windows 11 rounded top-left content pane!)
            Border contentWrap = new Border
            {
                Background = Theme.BgWindow,
                BorderBrush = Theme.Brush(Color.FromRgb(0x2B, 0x2B, 0x2B)),
                BorderThickness = new Thickness(1, 1, 0, 0),
                CornerRadius = new CornerRadius(8, 0, 0, 0),
                ClipToBounds = true
            };
            _pageHost = new Grid();
            BuildViews();
            contentWrap.Child = _pageHost;

            Grid.SetColumn(contentWrap, 1);
            body.Children.Add(contentWrap);

            outer.Children.Add(body);
            _rootFrame.Child = outer;
            Content = _rootFrame;
        }

        private UIElement BuildTaskManagerMiniLogo()
        {
            // Authentic Windows 11 Task Manager mini icon (blue-teal monitor with pulse line)
            Border b = new Border
            {
                Width = 18,
                Height = 15,
                CornerRadius = new CornerRadius(2.5),
                Background = Theme.Brush(Color.FromRgb(0x0E, 0x63, 0x9C)),
                BorderBrush = Theme.Brush(Color.FromRgb(0x4C, 0xC2, 0xFF)),
                BorderThickness = new Thickness(1),
                VerticalAlignment = VerticalAlignment.Center
            };
            Polyline pl = new Polyline
            {
                Stroke = Theme.Brush(Color.FromRgb(0xE0, 0xF7, 0xFF)),
                StrokeThickness = 1.3,
                StrokeLineJoin = PenLineJoin.Round,
                Points = new PointCollection
                {
                    new Point(1, 9),
                    new Point(4.5, 9),
                    new Point(6.5, 4),
                    new Point(9, 11),
                    new Point(11.5, 6),
                    new Point(13.5, 9),
                    new Point(15.5, 9)
                }
            };
            Canvas cv = new Canvas { Width = 16, Height = 13 };
            cv.Children.Add(pl);
            b.Child = cv;
            return b;
        }

        private Button MakeCaptionBtn(string glyph, bool isClose)
        {
            Button b = new Button
            {
                Width = 46,
                Height = 36,
                Focusable = false,
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Cursor = Cursors.Arrow
            };
            WindowChrome.SetIsHitTestVisibleInChrome(b, true);

            if (glyph != null)
            {
                b.Content = new TextBlock
                {
                    Text = glyph,
                    FontFamily = Theme.IconFont,
                    FontSize = 10,
                    Foreground = Theme.TextPrimary,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
            }

            ControlTemplate tpl = new ControlTemplate(typeof(Button));
            FrameworkElementFactory bd = new FrameworkElementFactory(typeof(Border));
            bd.Name = "capBd";
            bd.SetValue(Border.BackgroundProperty, Brushes.Transparent);
            FrameworkElementFactory cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            cp.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            bd.AppendChild(cp);
            tpl.VisualTree = bd;

            Trigger hover = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
            hover.Setters.Add(new Setter(Border.BackgroundProperty,
                isClose ? Theme.Brush(Color.FromRgb(0xC4, 0x2B, 0x1C)) : Theme.Brush(Color.FromRgb(0x2D, 0x2D, 0x2D)),
                "capBd"));
            tpl.Triggers.Add(hover);

            b.Template = tpl;
            return b;
        }

        private void AddNavItem(Panel parent, string key, string glyph, string label, Color? customIconCol)
        {
            Border root = new Border
            {
                Height = 38,
                CornerRadius = new CornerRadius(4),
                Margin = new Thickness(2, 1, 2, 1),
                Background = Brushes.Transparent,
                Cursor = Cursors.Hand,
                ToolTip = label
            };

            Grid g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(4) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(36) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            Border ind = new Border
            {
                Width = 3,
                Height = 16,
                CornerRadius = new CornerRadius(1.5),
                Background = Theme.Accent,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center,
                Visibility = Visibility.Hidden
            };
            Grid.SetColumn(ind, 0);
            g.Children.Add(ind);

            TextBlock ico = new TextBlock
            {
                Text = glyph,
                FontFamily = Theme.IconFont,
                FontSize = 15,
                Foreground = customIconCol.HasValue ? Theme.Brush(customIconCol.Value) : Theme.TextPrimary,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(ico, 1);
            g.Children.Add(ico);

            TextBlock lbl = new TextBlock
            {
                Text = label,
                FontSize = 13,
                Foreground = Theme.TextPrimary,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(4, 0, 8, 0),
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            Grid.SetColumn(lbl, 2);
            g.Children.Add(lbl);

            root.Child = g;

            string captured = key;
            root.MouseEnter += delegate
            {
                if (_activePage != captured)
                    root.Background = Theme.Brush(Color.FromRgb(0x26, 0x26, 0x26));
            };
            root.MouseLeave += delegate
            {
                if (_activePage != captured)
                    root.Background = Brushes.Transparent;
            };
            root.MouseLeftButtonDown += delegate { NavigateTo(captured); };

            _navItems[key] = new NavItem
            {
                Key = key,
                Root = root,
                Indicator = ind,
                Icon = ico,
                Label = lbl,
                CustomIconColor = customIconCol
            };
            parent.Children.Add(root);
        }

        private void ToggleNavRail()
        {
            _navCollapsed = !_navCollapsed;
            _navCol.Width = new GridLength(_navCollapsed ? 52 : 202);
            foreach (NavItem item in _navItems.Values)
                item.Label.Visibility = _navCollapsed ? Visibility.Collapsed : Visibility.Visible;
            if (_watermarkBadge != null)
                _watermarkBadge.Visibility = _navCollapsed ? Visibility.Collapsed : Visibility.Visible;
        }

        private void BuildViews()
        {
            _perfView = new PerformanceView();
            _perfView.RequestRunNewTask += delegate { SimpleDialogs.ShowRunNewTask(this); };
            _perfView.RequestOpenPowerTab += delegate { NavigateTo("Power"); };
            _perfView.RequestUpdateSpeedChange += delegate(int ms, bool paused) { _engine.SetUpdateInterval(ms, paused); };
            _perfView.PowerPlanChanged += delegate { _powerView.ReloadAll(); };

            _procView = new ProcessesView();
            _procView.RequestRunNewTask += delegate { SimpleDialogs.ShowRunNewTask(this); };
            _procView.RequestGoToDetails += delegate(int pid) { NavigateTo("Details"); _detailsView.HighlightPid(pid); };

            _powerView = new PowerView();
            _powerView.PowerPlanChanged += delegate { _perfView.RefreshPowerPlans(); };

            _appHistView = new AppHistoryView();
            _startupView = new StartupAppsView();
            _usersView = new UsersView();
            _detailsView = new DetailsView();

            _servicesView = new ServicesView();
            _servicesView.RequestGoToDetails += delegate(int pid) { NavigateTo("Details"); _detailsView.HighlightPid(pid); };

            _settingsView = new SettingsView(_settings);
            _settingsView.SettingsChanged += ApplySettings;
            _settingsView.RequestRestartAdmin += delegate
            {
                if (NativeApi.RestartAsAdministrator()) Close();
            };

            _pageHost.Children.Add(_procView);
            _pageHost.Children.Add(_perfView);
            _pageHost.Children.Add(_appHistView);
            _pageHost.Children.Add(_startupView);
            _pageHost.Children.Add(_usersView);
            _pageHost.Children.Add(_detailsView);
            _pageHost.Children.Add(_servicesView);
            _pageHost.Children.Add(_powerView);
            _pageHost.Children.Add(_settingsView);
        }

        private void NavigateTo(string page)
        {
            if (!_navItems.ContainsKey(page)) page = "Performance";
            _activePage = page;

            foreach (KeyValuePair<string, NavItem> kv in _navItems)
            {
                bool sel = kv.Key == page;
                kv.Value.Root.Background = sel ? Theme.BgCardSelect : Brushes.Transparent;
                kv.Value.Indicator.Visibility = sel ? Visibility.Visible : Visibility.Hidden;
                if (!kv.Value.CustomIconColor.HasValue)
                    kv.Value.Icon.Foreground = sel ? Theme.Accent : Theme.TextPrimary;
            }

            _procView.Visibility = page == "Processes" ? Visibility.Visible : Visibility.Collapsed;
            _perfView.Visibility = page == "Performance" ? Visibility.Visible : Visibility.Collapsed;
            _appHistView.Visibility = page == "App history" ? Visibility.Visible : Visibility.Collapsed;
            _startupView.Visibility = page == "Startup apps" ? Visibility.Visible : Visibility.Collapsed;
            _usersView.Visibility = page == "Users" ? Visibility.Visible : Visibility.Collapsed;
            _detailsView.Visibility = page == "Details" ? Visibility.Visible : Visibility.Collapsed;
            _servicesView.Visibility = page == "Services" ? Visibility.Visible : Visibility.Collapsed;
            _powerView.Visibility = page == "Power" ? Visibility.Visible : Visibility.Collapsed;
            _settingsView.Visibility = page == "Settings" ? Visibility.Visible : Visibility.Collapsed;

            // Trigger lazy fresh data load on tab entry
            if (page == "Processes") _procView.TriggerRefreshAsync();
            else if (page == "Performance") _perfView.RefreshPowerPlans();
            else if (page == "Power") _powerView.ReloadAll();
            else if (page == "App history") _appHistView.RefreshAsync();
            else if (page == "Startup apps") _startupView.Refresh();
            else if (page == "Users") _usersView.RefreshAsync();
            else if (page == "Details") _detailsView.RefreshAsync();
            else if (page == "Services") _servicesView.RefreshAsync();
        }

        private void ApplySettings(AppSettings s)
        {
            Topmost = s.AlwaysOnTop;
            _perfView.ShowQuickPowerBar = s.ShowQuickPowerBar;
            _perfView.UseRealActualGhz = s.UseRealActualGhz;
            _engine.SetUpdateInterval(s.UpdateIntervalMs, false);
        }

        private void OnTelemetrySnapshot(TelemetrySnapshot snap)
        {
            if (snap == null) return;
            Dispatcher.BeginInvoke(new Action(delegate
            {
                try
                {
                    if (_perfView.Visibility == Visibility.Visible)
                        _perfView.UpdateTelemetry(snap);

                    if (_procView.Visibility == Visibility.Visible)
                        _procView.UpdateHeaderTotals(snap);

                    if (_powerView.Visibility == Visibility.Visible)
                        _powerView.UpdateLiveTelemetry(snap);
                }
                catch { }
            }));
        }

        private void OnMainKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.F5)
            {
                if (_activePage == "Processes") _procView.TriggerRefreshAsync();
                else if (_activePage == "Power") _powerView.ReloadAll();
                else if (_activePage == "App history") _appHistView.RefreshAsync();
                else if (_activePage == "Startup apps") _startupView.Refresh();
                else if (_activePage == "Users") _usersView.RefreshAsync();
                else if (_activePage == "Details") _detailsView.RefreshAsync();
                else if (_activePage == "Services") _servicesView.RefreshAsync();
                else if (_activePage == "Performance") _perfView.RefreshPowerPlans();
            }
            else if (e.Key == Key.N && (Keyboard.Modifiers & (ModifierKeys.Control | ModifierKeys.Shift)) == (ModifierKeys.Control | ModifierKeys.Shift))
            {
                SimpleDialogs.ShowRunNewTask(this);
            }
        }

        private void UpdateMaximizeState()
        {
            bool isMax = WindowState == WindowState.Maximized;
            _rootFrame.BorderThickness = isMax ? new Thickness(7) : new Thickness(1);
            _rootFrame.BorderBrush = isMax ? Theme.BgRail : Theme.Brush(Color.FromRgb(0x36, 0x36, 0x36));
            if (_txtMaxGlyph != null)
                _txtMaxGlyph.Text = isMax ? "\uE923" : "\uE922";
        }
    }
}
