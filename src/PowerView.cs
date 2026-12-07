using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace TaskManagerPro
{
    /// <summary>
    /// Dedicated real-time Windows Power Change & Processor Power Management Control Center.
    /// Uses native powrprof.dll APIs for instant zero-flicker switching and live CPU throttle/frequency/boost/cooling tuning.
    /// </summary>
    public class PowerView : Grid
    {
        public event Action PowerPlanChanged;

        private List<PowerPlanInfo> _plans = new List<PowerPlanInfo>();
        private PowerPlanInfo _editingPlan;
        private bool _editingAC = true;
        private bool _suppressSliderEvents = false;

        // Live Hero Telemetry
        private TextBlock _lblLiveGhz;
        private TextBlock _lblLiveMhzCpu;
        private TextBlock _lblLiveBattery;
        private TextBlock _lblLivePlan;
        private Button _btnOvEco, _btnOvBal, _btnOvPerf;

        // Plan Cards
        private WrapPanel _plansWrap;

        // Tuning Editor Controls
        private TextBlock _lblEditTitle;
        private Button _tabAC, _tabDC;
        private CheckBox _chkSyncBoth;
        private Slider _sldMinCpu, _sldMaxCpu, _sldMaxFreq, _sldCorePark;
        private TextBlock _valMinCpu, _valMaxCpu, _valMaxFreq, _valCorePark;
        private ComboBox _cmbBoost, _cmbCooling, _cmbDisplayOff, _cmbSleep;
        private TextBlock _lblStatus;

        private static readonly uint[] TimeoutOptionsSec = new uint[]
        {
            0, 60, 180, 300, 600, 900, 1800, 2700, 3600, 7200, 10800
        };

        public PowerView()
        {
            Background = Theme.BgWindow;
            RowDefinitions.Add(new RowDefinition { Height = new GridLength(48) });
            RowDefinitions.Add(new RowDefinition { Height = new GridLength(1) });
            RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            BuildHeader();

            Border sep = new Border { Background = Theme.Brush(Color.FromRgb(0x2C, 0x2C, 0x2C)) };
            Grid.SetRow(sep, 1);
            Children.Add(sep);

            BuildContent();
            ReloadAll();
        }

        private void BuildHeader()
        {
            Grid bar = new Grid { Margin = new Thickness(18, 0, 14, 0) };
            Grid.SetRow(bar, 0);

            StackPanel left = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            left.Children.Add(new TextBlock
            {
                Text = "\uE945",
                FontFamily = Theme.IconFont,
                FontSize = 16,
                Foreground = Theme.PowerWarn,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 8, 0)
            });
            left.Children.Add(new TextBlock
            {
                Text = "Power Change & CPU Control",
                FontFamily = Theme.DisplayFont,
                FontSize = 16,
                FontWeight = FontWeights.SemiBold,
                Foreground = Theme.TextPrimary,
                VerticalAlignment = VerticalAlignment.Center
            });
            bar.Children.Add(left);

            StackPanel right = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center
            };

            Button btnDup = MakeTopBtn("\uE710", "New Plan");
            btnDup.Click += delegate { DuplicateCurrentPlan(); };
            Button btnRen = MakeTopBtn("\uE8AC", "Rename");
            btnRen.Click += delegate { RenameSelectedPlan(); };
            Button btnDel = MakeTopBtn("\uE74D", "Delete");
            btnDel.Click += delegate { DeleteSelectedPlan(); };
            Button btnCpl = MakeTopBtn("\uE713", "Power Options");
            btnCpl.Click += delegate
            {
                try { Process.Start("control.exe", "powercfg.cpl"); } catch { }
            };

            right.Children.Add(btnDup);
            right.Children.Add(btnRen);
            right.Children.Add(btnDel);
            right.Children.Add(btnCpl);
            bar.Children.Add(right);
            Children.Add(bar);
        }

        private Button MakeTopBtn(string glyph, string label)
        {
            Button b = new Button { Style = (Style)Application.Current.FindResource("ToolbarButton"), Margin = new Thickness(2, 0, 2, 0) };
            StackPanel sp = new StackPanel { Orientation = Orientation.Horizontal };
            sp.Children.Add(new TextBlock { Text = glyph, FontFamily = Theme.IconFont, FontSize = 12, Foreground = Theme.TextPrimary, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) });
            sp.Children.Add(new TextBlock { Text = label, FontSize = 12.5, Foreground = Theme.TextPrimary, VerticalAlignment = VerticalAlignment.Center });
            b.Content = sp;
            return b;
        }

        private void BuildContent()
        {
            ScrollViewer sv = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Padding = new Thickness(20, 14, 20, 20)
            };
            Grid.SetRow(sv, 2);

            StackPanel root = new StackPanel();

            // 1. Live Telemetry Hero Card + Windows 11 Power Mode Overlay
            Border hero = new Border
            {
                Background = Theme.BgSurface,
                BorderBrush = Theme.BorderBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(16, 12, 16, 12),
                Margin = new Thickness(0, 0, 0, 14)
            };

            Grid hg = new Grid();
            hg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.2, GridUnitType.Star) });
            hg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.3, GridUnitType.Star) });
            hg.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel liveClock = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            liveClock.Children.Add(new TextBlock { Text = "REAL CPU CLOCK", FontSize = 10.5, FontWeight = FontWeights.SemiBold, Foreground = Theme.TextMuted });
            _lblLiveGhz = new TextBlock { Text = "-- GHz", FontFamily = Theme.DisplayFont, FontSize = 28, FontWeight = FontWeights.SemiBold, Foreground = Theme.Accent };
            _lblLiveMhzCpu = new TextBlock { Text = "-- MHz  |  CPU 0%", FontSize = 12, Foreground = Theme.TextSecondary };
            liveClock.Children.Add(_lblLiveGhz);
            liveClock.Children.Add(_lblLiveMhzCpu);
            Grid.SetColumn(liveClock, 0);
            hg.Children.Add(liveClock);

            StackPanel livePlan = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 10, 0) };
            livePlan.Children.Add(new TextBlock { Text = "ACTIVE POWER SCHEME", FontSize = 10.5, FontWeight = FontWeights.SemiBold, Foreground = Theme.TextMuted });
            _lblLivePlan = new TextBlock { Text = "Loading...", FontSize = 14.5, FontWeight = FontWeights.SemiBold, Foreground = Theme.TextPrimary, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 3, 0, 2) };
            _lblLiveBattery = new TextBlock { Text = "Battery: --", FontSize = 12, Foreground = Theme.TextSecondary };
            livePlan.Children.Add(_lblLivePlan);
            livePlan.Children.Add(_lblLiveBattery);
            Grid.SetColumn(livePlan, 1);
            hg.Children.Add(livePlan);

            // Windows 11 Power Mode Overlay quick switch
            StackPanel ovBox = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            ovBox.Children.Add(new TextBlock { Text = "WINDOWS POWER MODE OVERLAY", FontSize = 10.5, FontWeight = FontWeights.SemiBold, Foreground = Theme.TextMuted, Margin = new Thickness(0, 0, 0, 6) });
            StackPanel ovBtns = new StackPanel { Orientation = Orientation.Horizontal };
            _btnOvEco = MakeOverlayBtn("Efficiency", PowerManager.OVERLAY_BETTER_BATTERY);
            _btnOvBal = MakeOverlayBtn("Balanced", PowerManager.OVERLAY_BALANCED);
            _btnOvPerf = MakeOverlayBtn("Best Perf", PowerManager.OVERLAY_BEST_PERF);
            ovBtns.Children.Add(_btnOvEco);
            ovBtns.Children.Add(_btnOvBal);
            ovBtns.Children.Add(_btnOvPerf);
            ovBox.Children.Add(ovBtns);
            Grid.SetColumn(ovBox, 2);
            hg.Children.Add(ovBox);

            hero.Child = hg;
            root.Children.Add(hero);

            // 2. Power Schemes Section
            root.Children.Add(new TextBlock
            {
                Text = "Windows Power Plans (Click any plan to activate immediately)",
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                Foreground = Theme.TextPrimary,
                Margin = new Thickness(0, 0, 0, 8)
            });

            _plansWrap = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 14) };
            root.Children.Add(_plansWrap);

            // 3. Live Processor & Power Tuning Card
            Border tuneCard = new Border
            {
                Background = Theme.BgSurface,
                BorderBrush = Theme.BorderBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(16, 14, 16, 14)
            };

            StackPanel tuneStack = new StackPanel();

            // Header + AC/DC Mode Toggle
            Grid tuneHdr = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            tuneHdr.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            tuneHdr.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            _lblEditTitle = new TextBlock
            {
                Text = "Tuning Settings",
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                Foreground = Theme.TextPrimary,
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis,
                Margin = new Thickness(0, 0, 12, 0)
            };
            Grid.SetColumn(_lblEditTitle, 0);
            tuneHdr.Children.Add(_lblEditTitle);

            StackPanel acdcPanel = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(acdcPanel, 1);
            _tabAC = new Button { Content = "Plugged In (AC)", Style = (Style)Application.Current.FindResource("FluentButton"), Margin = new Thickness(0, 0, 6, 0) };
            _tabDC = new Button { Content = "On Battery (DC)", Style = (Style)Application.Current.FindResource("FluentButton"), Margin = new Thickness(0, 0, 12, 0) };
            _tabAC.Click += delegate { SwitchAcDcTab(true); };
            _tabDC.Click += delegate { SwitchAcDcTab(false); };
            _chkSyncBoth = new CheckBox { Content = "Apply to both AC & DC", IsChecked = false, VerticalAlignment = VerticalAlignment.Center };
            acdcPanel.Children.Add(_tabAC);
            acdcPanel.Children.Add(_tabDC);
            acdcPanel.Children.Add(_chkSyncBoth);
            tuneHdr.Children.Add(acdcPanel);
            tuneStack.Children.Add(tuneHdr);

            // Instant 1-click tuning presets row
            WrapPanel presetRow = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 14) };
            presetRow.Children.Add(new TextBlock
            {
                Text = "Quick Tuning Presets:",
                FontSize = 12,
                Foreground = Theme.TextSecondary,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 10, 0)
            });
            presetRow.Children.Add(MakePresetBtn("Max Turbo (Gaspol)", Theme.C_PowerHigh, 100, 100, 0, 2, 1, 100));
            presetRow.Children.Add(MakePresetBtn("Balance Adem (2.5 GHz Cap)", Theme.C_PowerBal, 5, 100, 2500, 1, 1, 50));
            presetRow.Children.Add(MakePresetBtn("Hemat Dingin (1.0 GHz / Boost Off)", Theme.C_PowerEco, 5, 60, 1000, 0, 0, 25));
            tuneStack.Children.Add(presetRow);

            // Sliders Grid (2 columns for clean ergonomic density!)
            Grid formGrid = new Grid();
            formGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            formGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(24) });
            formGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            StackPanel colLeft = new StackPanel();
            StackPanel colRight = new StackPanel();

            colLeft.Children.Add(MakeSliderRow("Minimum Processor State", 0, 100, 1, out _sldMinCpu, out _valMinCpu));
            colLeft.Children.Add(MakeSliderRow("Maximum Processor State", 5, 100, 1, out _sldMaxCpu, out _valMaxCpu));
            colLeft.Children.Add(MakeSliderRow("Maximum CPU Frequency Cap (0 = Unlimited)", 0, 4000, 100, out _sldMaxFreq, out _valMaxFreq));
            colLeft.Children.Add(MakeSliderRow("Core Parking Min Cores", 0, 100, 5, out _sldCorePark, out _valCorePark));

            _cmbBoost = MakeComboRow(colRight, "Processor Performance Boost Mode (Turbo)", PowerManager.BoostModeNames);
            _cmbCooling = MakeComboRow(colRight, "System Cooling Policy", new string[] { "Passive (Slow CPU before fan)", "Active (Increase fan before slowing CPU)" });

            string[] timeoutLabels = TimeoutOptionsSec.Select(s => PowerManager.FormatTimeoutMinutes(s)).ToArray();
            _cmbDisplayOff = MakeComboRow(colRight, "Turn Off Display After", timeoutLabels);
            _cmbSleep = MakeComboRow(colRight, "Put Computer to Sleep After", timeoutLabels);

            Grid.SetColumn(colLeft, 0);
            Grid.SetColumn(colRight, 2);
            formGrid.Children.Add(colLeft);
            formGrid.Children.Add(colRight);
            tuneStack.Children.Add(formGrid);

            // Wire slider readout updates
            _sldMinCpu.ValueChanged += delegate
            {
                if (_suppressSliderEvents) return;
                if (_sldMinCpu.Value > _sldMaxCpu.Value) _sldMaxCpu.Value = _sldMinCpu.Value;
                UpdateSliderLabels();
            };
            _sldMaxCpu.ValueChanged += delegate
            {
                if (_suppressSliderEvents) return;
                if (_sldMaxCpu.Value < _sldMinCpu.Value) _sldMinCpu.Value = _sldMaxCpu.Value;
                UpdateSliderLabels();
            };
            _sldMaxFreq.ValueChanged += delegate { if (!_suppressSliderEvents) UpdateSliderLabels(); };
            _sldCorePark.ValueChanged += delegate { if (!_suppressSliderEvents) UpdateSliderLabels(); };

            // Footer Apply Row
            Grid foot = new Grid { Margin = new Thickness(0, 14, 0, 0) };
            _lblStatus = new TextBlock
            {
                Text = "Adjust any setting above and click Apply Changes to take effect immediately.",
                FontSize = 12,
                Foreground = Theme.TextSecondary,
                VerticalAlignment = VerticalAlignment.Center
            };
            foot.Children.Add(_lblStatus);

            StackPanel applyBtns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            Button btnReset = new Button { Content = "Reload Values", Style = (Style)Application.Current.FindResource("FluentButton"), Margin = new Thickness(0, 0, 8, 0) };
            btnReset.Click += delegate { ReloadAll(); };
            Button btnApply = new Button { Content = "Apply Changes Now", Style = (Style)Application.Current.FindResource("AccentButton") };
            btnApply.Click += delegate { ApplyEdits(); };
            applyBtns.Children.Add(btnReset);
            applyBtns.Children.Add(btnApply);
            foot.Children.Add(applyBtns);
            tuneStack.Children.Add(foot);

            tuneCard.Child = tuneStack;
            root.Children.Add(tuneCard);

            sv.Content = root;
            Children.Add(sv);
        }

        private Button MakeOverlayBtn(string label, Guid overlayGuid)
        {
            Button b = new Button
            {
                Content = label,
                Style = (Style)Application.Current.FindResource("FluentButton"),
                Padding = new Thickness(10, 4, 10, 4),
                Margin = new Thickness(0, 0, 5, 0),
                FontSize = 11.5
            };
            b.Click += delegate
            {
                bool ok = PowerManager.SetActiveOverlay(overlayGuid);
                UpdateOverlayButtons();
                _lblStatus.Text = ok
                    ? "Windows Power Mode Overlay switched to: " + label
                    : "Power Mode Overlay only applies on Balanced scheme or supported ACPI profiles.";
                _lblStatus.Foreground = ok ? Theme.PowerEco : Theme.PowerWarn;
            };
            return b;
        }

        private Button MakePresetBtn(string label, Color accent, uint minCpu, uint maxCpu, uint maxFreq, uint boost, uint cooling, uint corePark)
        {
            Button b = new Button
            {
                Style = (Style)Application.Current.FindResource("FluentButton"),
                Margin = new Thickness(0, 0, 6, 4),
                Padding = new Thickness(10, 4, 10, 4),
                BorderBrush = Theme.Brush(Color.FromArgb(0x90, accent.R, accent.G, accent.B))
            };
            b.Content = new TextBlock { Text = label, FontSize = 11.5, Foreground = Theme.TextPrimary };
            b.Click += delegate
            {
                if (_editingPlan == null) return;
                _suppressSliderEvents = true;
                _sldMinCpu.Value = minCpu;
                _sldMaxCpu.Value = maxCpu;
                _sldMaxFreq.Value = maxFreq;
                _sldCorePark.Value = corePark;
                _cmbBoost.SelectedIndex = (int)Math.Min(boost, PowerManager.BoostModeNames.Length - 1);
                _cmbCooling.SelectedIndex = (int)Math.Min(cooling, 1);
                _suppressSliderEvents = false;
                UpdateSliderLabels();
                ApplyEdits();
            };
            return b;
        }

        private StackPanel MakeSliderRow(string title, double min, double max, double tick, out Slider slider, out TextBlock valLbl)
        {
            StackPanel sp = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
            Grid hdr = new Grid { Margin = new Thickness(0, 0, 0, 3) };
            hdr.Children.Add(new TextBlock { Text = title, FontSize = 12, Foreground = Theme.TextSecondary });
            valLbl = new TextBlock { Text = "", FontSize = 12, FontWeight = FontWeights.SemiBold, Foreground = Theme.Accent, HorizontalAlignment = HorizontalAlignment.Right };
            hdr.Children.Add(valLbl);
            sp.Children.Add(hdr);

            slider = new Slider
            {
                Minimum = min,
                Maximum = max,
                TickFrequency = tick,
                IsSnapToTickEnabled = true
            };
            sp.Children.Add(slider);
            return sp;
        }

        private ComboBox MakeComboRow(StackPanel parent, string title, string[] options)
        {
            StackPanel sp = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
            sp.Children.Add(new TextBlock { Text = title, FontSize = 12, Foreground = Theme.TextSecondary, Margin = new Thickness(0, 0, 0, 4) });
            ComboBox cb = new ComboBox();
            foreach (string o in options) cb.Items.Add(o);
            if (cb.Items.Count > 0) cb.SelectedIndex = 0;
            sp.Children.Add(cb);
            parent.Children.Add(sp);
            return cb;
        }

        public void ReloadAll()
        {
            _plans = PowerManager.GetAllPlans();
            Guid active = PowerManager.GetActivePlanGuid();

            if (_editingPlan != null)
                _editingPlan = _plans.FirstOrDefault(p => p.Id == _editingPlan.Id);
            if (_editingPlan == null)
                _editingPlan = _plans.FirstOrDefault(p => p.Id == active) ?? _plans.FirstOrDefault();

            RebuildPlanCards(active);
            LoadPlanIntoEditor();
            UpdateOverlayButtons();
        }

        private void RebuildPlanCards(Guid activeGuid)
        {
            _plansWrap.Children.Clear();
            foreach (PowerPlanInfo plan in _plans)
            {
                PowerPlanInfo captured = plan;
                bool isActive = plan.Id == activeGuid;
                Color accent = PerformanceView.GuessPlanColor(plan.Name);

                Border card = new Border
                {
                    Width = 262,
                    Margin = new Thickness(0, 0, 10, 10),
                    Padding = new Thickness(12, 10, 12, 10),
                    CornerRadius = new CornerRadius(6),
                    Cursor = Cursors.Hand,
                    BorderThickness = new Thickness(isActive ? 1.5 : 1.0),
                    Background = isActive
                        ? Theme.Brush(Color.FromArgb(0x2E, accent.R, accent.G, accent.B))
                        : Theme.BgSurface,
                    BorderBrush = isActive ? Theme.Brush(accent) : Theme.BorderBrush
                };

                StackPanel sp = new StackPanel();
                Grid top = new Grid();
                StackPanel titleSp = new StackPanel { Orientation = Orientation.Horizontal };
                titleSp.Children.Add(new Border
                {
                    Width = 8,
                    Height = 8,
                    CornerRadius = new CornerRadius(4),
                    Background = Theme.Brush(accent),
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, 0, 7, 0)
                });
                titleSp.Children.Add(new TextBlock
                {
                    Text = PowerManager.GetShortPlanLabel(plan.Name),
                    FontSize = 13,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = Theme.TextPrimary,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    MaxWidth = 170
                });
                top.Children.Add(titleSp);

                if (isActive)
                {
                    Border badge = new Border
                    {
                        Background = Theme.Brush(accent),
                        CornerRadius = new CornerRadius(3),
                        Padding = new Thickness(6, 1, 6, 1),
                        HorizontalAlignment = HorizontalAlignment.Right,
                        VerticalAlignment = VerticalAlignment.Center
                    };
                    badge.Child = new TextBlock { Text = "ACTIVE", FontSize = 9.5, FontWeight = FontWeights.Bold, Foreground = Theme.Brush(Color.FromRgb(0x10, 0x10, 0x10)) };
                    top.Children.Add(badge);
                }
                sp.Children.Add(top);

                sp.Children.Add(new TextBlock
                {
                    Text = plan.Name,
                    FontSize = 11,
                    Foreground = Theme.TextMuted,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    Margin = new Thickness(0, 3, 0, 6)
                });

                string capStr = plan.MaxFreqAC == 0 ? "No Cap" : (plan.MaxFreqAC + " MHz");
                sp.Children.Add(new TextBlock
                {
                    Text = string.Format("AC: {0}%-{1}%  |  {2}  |  {3}",
                        plan.MinCpuAC, plan.MaxCpuAC, capStr, PowerManager.FormatBoostMode(plan.BoostAC)),
                    FontSize = 11,
                    Foreground = Theme.TextSecondary
                });

                string capDc = plan.MaxFreqDC == 0 ? "No Cap" : (plan.MaxFreqDC + " MHz");
                sp.Children.Add(new TextBlock
                {
                    Text = string.Format("DC: {0}%-{1}%  |  {2}  |  {3}",
                        plan.MinCpuDC, plan.MaxCpuDC, capDc, PowerManager.FormatBoostMode(plan.BoostDC)),
                    FontSize = 11,
                    Foreground = Theme.TextMuted,
                    Margin = new Thickness(0, 1, 0, 0)
                });

                card.Child = sp;
                card.MouseLeftButtonDown += delegate
                {
                    PowerManager.SetActivePlan(captured.Id);
                    _editingPlan = captured;
                    ReloadAll();
                    _lblStatus.Text = "Switched active power plan to: " + captured.Name;
                    _lblStatus.Foreground = Theme.PowerEco;
                    if (PowerPlanChanged != null) PowerPlanChanged();
                };

                _plansWrap.Children.Add(card);
            }
        }

        private void SwitchAcDcTab(bool isAC)
        {
            SaveEditorFieldsIntoModel(_editingAC);
            _editingAC = isAC;
            LoadPlanIntoEditor();
        }

        private void LoadPlanIntoEditor()
        {
            if (_editingPlan == null) return;
            _lblEditTitle.Text = "Power Tuning: " + _editingPlan.Name;

            _tabAC.Background = _editingAC ? Theme.Brush(Color.FromRgb(0x30, 0x45, 0x54)) : Theme.Brush(Color.FromRgb(0x2D, 0x2D, 0x2D));
            _tabAC.BorderBrush = _editingAC ? Theme.Accent : Theme.BorderBrush;
            _tabDC.Background = !_editingAC ? Theme.Brush(Color.FromRgb(0x30, 0x45, 0x54)) : Theme.Brush(Color.FromRgb(0x2D, 0x2D, 0x2D));
            _tabDC.BorderBrush = !_editingAC ? Theme.Accent : Theme.BorderBrush;

            _suppressSliderEvents = true;
            if (_editingAC)
            {
                _sldMinCpu.Value = Math.Min(100, _editingPlan.MinCpuAC);
                _sldMaxCpu.Value = Math.Max(5, Math.Min(100, _editingPlan.MaxCpuAC));
                _sldMaxFreq.Value = Math.Min(4000, _editingPlan.MaxFreqAC);
                _sldCorePark.Value = Math.Min(100, _editingPlan.CoreParkAC);
                _cmbBoost.SelectedIndex = (int)Math.Min(_editingPlan.BoostAC, PowerManager.BoostModeNames.Length - 1);
                _cmbCooling.SelectedIndex = (int)Math.Min(_editingPlan.CoolingAC, 1);
                _cmbDisplayOff.SelectedIndex = NearestTimeoutIndex(_editingPlan.DisplayOffAC);
                _cmbSleep.SelectedIndex = NearestTimeoutIndex(_editingPlan.SleepAC);
            }
            else
            {
                _sldMinCpu.Value = Math.Min(100, _editingPlan.MinCpuDC);
                _sldMaxCpu.Value = Math.Max(5, Math.Min(100, _editingPlan.MaxCpuDC));
                _sldMaxFreq.Value = Math.Min(4000, _editingPlan.MaxFreqDC);
                _sldCorePark.Value = Math.Min(100, _editingPlan.CoreParkDC);
                _cmbBoost.SelectedIndex = (int)Math.Min(_editingPlan.BoostDC, PowerManager.BoostModeNames.Length - 1);
                _cmbCooling.SelectedIndex = (int)Math.Min(_editingPlan.CoolingDC, 1);
                _cmbDisplayOff.SelectedIndex = NearestTimeoutIndex(_editingPlan.DisplayOffDC);
                _cmbSleep.SelectedIndex = NearestTimeoutIndex(_editingPlan.SleepDC);
            }
            _suppressSliderEvents = false;
            UpdateSliderLabels();
        }

        private void SaveEditorFieldsIntoModel(bool targetAC)
        {
            if (_editingPlan == null) return;
            uint minC = (uint)Math.Round(_sldMinCpu.Value);
            uint maxC = (uint)Math.Round(_sldMaxCpu.Value);
            uint maxF = (uint)Math.Round(_sldMaxFreq.Value);
            uint park = (uint)Math.Round(_sldCorePark.Value);
            uint boost = (uint)Math.Max(0, _cmbBoost.SelectedIndex);
            uint cool = (uint)Math.Max(0, _cmbCooling.SelectedIndex);
            uint disp = TimeoutOptionsSec[Math.Max(0, _cmbDisplayOff.SelectedIndex)];
            uint sleep = TimeoutOptionsSec[Math.Max(0, _cmbSleep.SelectedIndex)];

            if (targetAC)
            {
                _editingPlan.MinCpuAC = minC;
                _editingPlan.MaxCpuAC = maxC;
                _editingPlan.MaxFreqAC = maxF;
                _editingPlan.CoreParkAC = park;
                _editingPlan.BoostAC = boost;
                _editingPlan.CoolingAC = cool;
                _editingPlan.DisplayOffAC = disp;
                _editingPlan.SleepAC = sleep;
            }
            else
            {
                _editingPlan.MinCpuDC = minC;
                _editingPlan.MaxCpuDC = maxC;
                _editingPlan.MaxFreqDC = maxF;
                _editingPlan.CoreParkDC = park;
                _editingPlan.BoostDC = boost;
                _editingPlan.CoolingDC = cool;
                _editingPlan.DisplayOffDC = disp;
                _editingPlan.SleepDC = sleep;
            }
        }

        private void ApplyEdits()
        {
            if (_editingPlan == null) return;
            if (_chkSyncBoth.IsChecked == true)
            {
                SaveEditorFieldsIntoModel(true);
                SaveEditorFieldsIntoModel(false);
            }
            else
            {
                SaveEditorFieldsIntoModel(_editingAC);
            }

            bool ok = PowerManager.ApplyPlanSettings(_editingPlan, true);
            ReloadAll();
            _lblStatus.Text = ok
                ? string.Format("Applied instantly to '{0}' at {1:HH:mm:ss}!", PowerManager.GetShortPlanLabel(_editingPlan.Name), DateTime.Now)
                : "Some settings could not be written. Try running as Administrator if restricted by Group Policy.";
            _lblStatus.Foreground = ok ? Theme.PowerEco : Theme.PowerWarn;
            if (PowerPlanChanged != null) PowerPlanChanged();
        }

        private void UpdateSliderLabels()
        {
            _valMinCpu.Text = string.Format("{0:0}%", _sldMinCpu.Value);
            _valMaxCpu.Text = string.Format("{0:0}%", _sldMaxCpu.Value);
            double f = _sldMaxFreq.Value;
            _valMaxFreq.Text = f < 50 ? "Unlimited (Auto Turbo)" : string.Format("{0:0} MHz ({1:0.00} GHz)", f, f / 1000.0);
            _valCorePark.Text = string.Format("{0:0}%", _sldCorePark.Value);
        }

        private void UpdateOverlayButtons()
        {
            Guid cur = PowerManager.GetEffectiveOverlay();
            StyleOverlayBtn(_btnOvEco, cur == PowerManager.OVERLAY_BETTER_BATTERY, Theme.C_PowerEco);
            StyleOverlayBtn(_btnOvBal, cur == PowerManager.OVERLAY_BALANCED || (cur != PowerManager.OVERLAY_BETTER_BATTERY && cur != PowerManager.OVERLAY_BEST_PERF), Theme.C_PowerBal);
            StyleOverlayBtn(_btnOvPerf, cur == PowerManager.OVERLAY_BEST_PERF, Theme.C_PowerHigh);
        }

        private void StyleOverlayBtn(Button b, bool active, Color col)
        {
            b.Background = active ? Theme.Brush(Color.FromArgb(0x45, col.R, col.G, col.B)) : Theme.Brush(Color.FromRgb(0x2D, 0x2D, 0x2D));
            b.BorderBrush = active ? Theme.Brush(col) : Theme.BorderBrush;
        }

        private static int NearestTimeoutIndex(uint seconds)
        {
            int best = 0;
            long bestDiff = long.MaxValue;
            for (int i = 0; i < TimeoutOptionsSec.Length; i++)
            {
                long diff = Math.Abs((long)TimeoutOptionsSec[i] - (long)seconds);
                if (diff < bestDiff) { bestDiff = diff; best = i; }
            }
            return best;
        }

        private void DuplicateCurrentPlan()
        {
            if (_editingPlan == null) return;
            string name = SimpleDialogs.ShowInput(Window.GetWindow(this), "Create Custom Power Plan",
                "Enter name for new power plan (cloned from '" + PowerManager.GetShortPlanLabel(_editingPlan.Name) + "'):",
                "Custom Power Plan");
            if (string.IsNullOrWhiteSpace(name)) return;

            Guid newId = PowerManager.DuplicatePlan(_editingPlan.Id, name);
            if (newId != Guid.Empty)
            {
                PowerManager.SetActivePlan(newId);
                ReloadAll();
                _lblStatus.Text = "Created and activated new power plan: " + name;
                _lblStatus.Foreground = Theme.PowerEco;
                if (PowerPlanChanged != null) PowerPlanChanged();
            }
        }

        private void RenameSelectedPlan()
        {
            if (_editingPlan == null) return;
            string name = SimpleDialogs.ShowInput(Window.GetWindow(this), "Rename Power Plan",
                "Enter new friendly name:", _editingPlan.Name);
            if (string.IsNullOrWhiteSpace(name)) return;

            if (PowerManager.RenamePlan(_editingPlan.Id, name))
            {
                ReloadAll();
                _lblStatus.Text = "Renamed power plan to: " + name;
                _lblStatus.Foreground = Theme.PowerEco;
                if (PowerPlanChanged != null) PowerPlanChanged();
            }
        }

        private void DeleteSelectedPlan()
        {
            if (_editingPlan == null) return;
            if (_plans.Count <= 1)
            {
                MessageBox.Show("Cannot delete the only remaining power plan.", "Power Change", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (_editingPlan.Id == PowerManager.GetActivePlanGuid())
            {
                MessageBox.Show("Switch to a different power plan before deleting the currently active plan.", "Power Change", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            if (MessageBox.Show("Delete power plan '" + _editingPlan.Name + "'?", "Confirm Delete", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
            {
                if (PowerManager.DeletePlan(_editingPlan.Id))
                {
                    _editingPlan = null;
                    ReloadAll();
                    if (PowerPlanChanged != null) PowerPlanChanged();
                }
            }
        }

        public void UpdateLiveTelemetry(TelemetrySnapshot snap)
        {
            if (snap == null) return;
            Color accent = PerformanceView.GuessPlanColor(snap.ActivePlanName);
            _lblLiveGhz.Text = string.Format("{0:0.00} GHz", snap.CpuActualMHz / 1000.0);
            _lblLiveGhz.Foreground = Theme.Brush(accent);
            _lblLiveMhzCpu.Text = string.Format("{0:0} MHz  |  CPU Utilization: {1:0}%", snap.CpuActualMHz, snap.CpuPercent);
            _lblLivePlan.Text = snap.ActivePlanName;
            _lblLiveBattery.Text = "Power Source: " + snap.Battery.SummaryText + (snap.Battery.IsBatterySaverOn ? "  [Battery Saver ON]" : "");
        }
    }
}
