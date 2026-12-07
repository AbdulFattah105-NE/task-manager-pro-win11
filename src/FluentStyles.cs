using System;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Media;

namespace TaskManagerPro
{
    public static class Theme
    {
        // Exact Windows 11 Task Manager Dark Mode Palette
        public static readonly Color C_BgRail        = Color.FromRgb(0x1C, 0x1C, 0x1C);
        public static readonly Color C_BgWindow      = Color.FromRgb(0x20, 0x20, 0x20);
        public static readonly Color C_BgSurface     = Color.FromRgb(0x27, 0x27, 0x27);
        public static readonly Color C_BgCardHover   = Color.FromRgb(0x2B, 0x2B, 0x2B);
        public static readonly Color C_BgCardSelect  = Color.FromRgb(0x2F, 0x2F, 0x2F);
        public static readonly Color C_BgGraph       = Color.FromRgb(0x19, 0x19, 0x19);
        public static readonly Color C_Border        = Color.FromRgb(0x36, 0x36, 0x36);
        public static readonly Color C_BorderLight   = Color.FromRgb(0x45, 0x45, 0x45);

        public static readonly Color C_TextPrimary   = Color.FromRgb(0xFF, 0xFF, 0xFF);
        public static readonly Color C_TextSecondary = Color.FromRgb(0xB4, 0xB4, 0xB4);
        public static readonly Color C_TextMuted     = Color.FromRgb(0x8E, 0x8E, 0x8E);

        public static readonly Color C_Accent        = Color.FromRgb(0x60, 0xCD, 0xFF);
        public static readonly Color C_AccentDark    = Color.FromRgb(0x00, 0x78, 0xD4);

        // Exact Task Manager Hardware Graph Colors
        public static readonly Color C_CpuStroke     = Color.FromRgb(0x2E, 0xA3, 0xD6);
        public static readonly Color C_CpuFill       = Color.FromArgb(0x3E, 0x11, 0x7D, 0xBB);
        public static readonly Color C_CpuKernel     = Color.FromArgb(0x62, 0x11, 0x7D, 0xBB);
        public static readonly Color C_CpuBorder     = Color.FromRgb(0x25, 0x5A, 0x74);

        public static readonly Color C_MemStroke     = Color.FromRgb(0xA4, 0x5C, 0xC9);
        public static readonly Color C_MemFill       = Color.FromArgb(0x3E, 0x8B, 0x12, 0xAE);
        public static readonly Color C_MemBorder     = Color.FromRgb(0x5E, 0x36, 0x74);

        public static readonly Color C_DiskStroke    = Color.FromRgb(0x5C, 0xB8, 0x2E);
        public static readonly Color C_DiskFill      = Color.FromArgb(0x3A, 0x4D, 0xA6, 0x0C);
        public static readonly Color C_DiskBorder    = Color.FromRgb(0x3C, 0x69, 0x22);

        public static readonly Color C_NetStroke     = Color.FromRgb(0xC9, 0x5B, 0x7E);
        public static readonly Color C_NetFill       = Color.FromArgb(0x3A, 0xB5, 0x3D, 0x62);
        public static readonly Color C_NetBorder     = Color.FromRgb(0x6E, 0x36, 0x48);

        public static readonly Color C_GpuStroke     = Color.FromRgb(0x4C, 0xB0, 0xE8);
        public static readonly Color C_GpuFill       = Color.FromArgb(0x3A, 0x26, 0x84, 0xC4);
        public static readonly Color C_GpuBorder     = Color.FromRgb(0x2B, 0x5B, 0x78);

        public static readonly Color C_PowerHigh     = Color.FromRgb(0xF8, 0x71, 0x71);
        public static readonly Color C_PowerBal      = Color.FromRgb(0x60, 0xCD, 0xFF);
        public static readonly Color C_PowerEco      = Color.FromRgb(0x4A, 0xDE, 0x80);
        public static readonly Color C_PowerWarn     = Color.FromRgb(0xFB, 0xBF, 0x24);

        public static SolidColorBrush Brush(Color c)
        {
            SolidColorBrush b = new SolidColorBrush(c);
            b.Freeze();
            return b;
        }

        public static readonly SolidColorBrush BgRail        = Brush(C_BgRail);
        public static readonly SolidColorBrush BgWindow      = Brush(C_BgWindow);
        public static readonly SolidColorBrush BgSurface     = Brush(C_BgSurface);
        public static readonly SolidColorBrush BgCardHover   = Brush(C_BgCardHover);
        public static readonly SolidColorBrush BgCardSelect  = Brush(C_BgCardSelect);
        public static readonly SolidColorBrush BgGraph       = Brush(C_BgGraph);
        public static readonly SolidColorBrush BorderBrush   = Brush(C_Border);
        public static readonly SolidColorBrush BorderLight   = Brush(C_BorderLight);
        public static readonly SolidColorBrush TextPrimary   = Brush(C_TextPrimary);
        public static readonly SolidColorBrush TextSecondary = Brush(C_TextSecondary);
        public static readonly SolidColorBrush TextMuted     = Brush(C_TextMuted);
        public static readonly SolidColorBrush Accent        = Brush(C_Accent);
        public static readonly SolidColorBrush PowerHigh     = Brush(C_PowerHigh);
        public static readonly SolidColorBrush PowerBal      = Brush(C_PowerBal);
        public static readonly SolidColorBrush PowerEco      = Brush(C_PowerEco);
        public static readonly SolidColorBrush PowerWarn     = Brush(C_PowerWarn);

        public static readonly FontFamily UiFont = new FontFamily("Segoe UI Variable Text, Segoe UI");
        public static readonly FontFamily DisplayFont = new FontFamily("Segoe UI Variable Display, Segoe UI");
        public static readonly FontFamily IconFont = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");

        public static ResourceDictionary BuildFluentDarkResources()
        {
            string xaml = @"
<ResourceDictionary xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation""
                    xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml"">

    <!-- Dark Thin ScrollBar -->
    <Style TargetType=""{x:Type ScrollBar}"">
        <Setter Property=""Background"" Value=""Transparent""/>
        <Setter Property=""Width"" Value=""8""/>
        <Setter Property=""MinWidth"" Value=""8""/>
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""{x:Type ScrollBar}"">
                    <Grid Background=""Transparent"" SnapsToDevicePixels=""True"">
                        <Track x:Name=""PART_Track"" IsDirectionReversed=""True"">
                            <Track.DecreaseRepeatButton>
                                <RepeatButton Command=""ScrollBar.PageUpCommand"" Opacity=""0"" Focusable=""False""/>
                            </Track.DecreaseRepeatButton>
                            <Track.Thumb>
                                <Thumb>
                                    <Thumb.Template>
                                        <ControlTemplate TargetType=""Thumb"">
                                            <Border x:Name=""bd"" Background=""#555555"" CornerRadius=""3"" Margin=""1,2,1,2""/>
                                            <ControlTemplate.Triggers>
                                                <Trigger Property=""IsMouseOver"" Value=""True"">
                                                    <Setter TargetName=""bd"" Property=""Background"" Value=""#777777""/>
                                                </Trigger>
                                                <Trigger Property=""IsDragging"" Value=""True"">
                                                    <Setter TargetName=""bd"" Property=""Background"" Value=""#999999""/>
                                                </Trigger>
                                            </ControlTemplate.Triggers>
                                        </ControlTemplate>
                                    </Thumb.Template>
                                </Thumb>
                            </Track.Thumb>
                            <Track.IncreaseRepeatButton>
                                <RepeatButton Command=""ScrollBar.PageDownCommand"" Opacity=""0"" Focusable=""False""/>
                            </Track.IncreaseRepeatButton>
                        </Track>
                    </Grid>
                    <ControlTemplate.Triggers>
                        <Trigger Property=""Orientation"" Value=""Horizontal"">
                            <Setter Property=""Width"" Value=""Auto""/>
                            <Setter Property=""Height"" Value=""8""/>
                            <Setter Property=""MinHeight"" Value=""8""/>
                            <Setter TargetName=""PART_Track"" Property=""IsDirectionReversed"" Value=""False""/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <!-- Fluent Subtle Dark Button -->
    <Style x:Key=""FluentButton"" TargetType=""Button"">
        <Setter Property=""Background"" Value=""#2D2D2D""/>
        <Setter Property=""Foreground"" Value=""#F3F3F3""/>
        <Setter Property=""BorderBrush"" Value=""#3D3D3D""/>
        <Setter Property=""BorderThickness"" Value=""1""/>
        <Setter Property=""Padding"" Value=""12,5""/>
        <Setter Property=""FontSize"" Value=""12.5""/>
        <Setter Property=""Cursor"" Value=""Hand""/>
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""Button"">
                    <Border x:Name=""bd"" Background=""{TemplateBinding Background}"" BorderBrush=""{TemplateBinding BorderBrush}""
                            BorderThickness=""{TemplateBinding BorderThickness}"" CornerRadius=""4"" Padding=""{TemplateBinding Padding}"">
                        <ContentPresenter HorizontalAlignment=""Center"" VerticalAlignment=""Center""/>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property=""IsMouseOver"" Value=""True"">
                            <Setter TargetName=""bd"" Property=""Background"" Value=""#383838""/>
                            <Setter TargetName=""bd"" Property=""BorderBrush"" Value=""#4D4D4D""/>
                        </Trigger>
                        <Trigger Property=""IsPressed"" Value=""True"">
                            <Setter TargetName=""bd"" Property=""Background"" Value=""#242424""/>
                        </Trigger>
                        <Trigger Property=""IsEnabled"" Value=""False"">
                            <Setter Property=""Opacity"" Value=""0.45""/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <!-- Fluent Toolbar Ghost Button (like 'Run new task' in Task Manager) -->
    <Style x:Key=""ToolbarButton"" TargetType=""Button"">
        <Setter Property=""Background"" Value=""Transparent""/>
        <Setter Property=""Foreground"" Value=""#F3F3F3""/>
        <Setter Property=""BorderBrush"" Value=""Transparent""/>
        <Setter Property=""BorderThickness"" Value=""1""/>
        <Setter Property=""Padding"" Value=""10,5""/>
        <Setter Property=""FontSize"" Value=""12.5""/>
        <Setter Property=""Cursor"" Value=""Hand""/>
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""Button"">
                    <Border x:Name=""bd"" Background=""{TemplateBinding Background}"" BorderBrush=""{TemplateBinding BorderBrush}""
                            BorderThickness=""{TemplateBinding BorderThickness}"" CornerRadius=""4"" Padding=""{TemplateBinding Padding}"">
                        <ContentPresenter HorizontalAlignment=""Center"" VerticalAlignment=""Center""/>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property=""IsMouseOver"" Value=""True"">
                            <Setter TargetName=""bd"" Property=""Background"" Value=""#2E2E2E""/>
                        </Trigger>
                        <Trigger Property=""IsPressed"" Value=""True"">
                            <Setter TargetName=""bd"" Property=""Background"" Value=""#252525""/>
                        </Trigger>
                        <Trigger Property=""IsEnabled"" Value=""False"">
                            <Setter Property=""Opacity"" Value=""0.4""/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <!-- Fluent Accent Button -->
    <Style x:Key=""AccentButton"" TargetType=""Button"">
        <Setter Property=""Background"" Value=""#60CDFF""/>
        <Setter Property=""Foreground"" Value=""#0D0D0D""/>
        <Setter Property=""FontWeight"" Value=""SemiBold""/>
        <Setter Property=""Padding"" Value=""14,6""/>
        <Setter Property=""FontSize"" Value=""12.5""/>
        <Setter Property=""Cursor"" Value=""Hand""/>
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""Button"">
                    <Border x:Name=""bd"" Background=""{TemplateBinding Background}"" CornerRadius=""4"" Padding=""{TemplateBinding Padding}"">
                        <ContentPresenter HorizontalAlignment=""Center"" VerticalAlignment=""Center""/>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property=""IsMouseOver"" Value=""True"">
                            <Setter TargetName=""bd"" Property=""Background"" Value=""#7AD6FF""/>
                        </Trigger>
                        <Trigger Property=""IsPressed"" Value=""True"">
                            <Setter TargetName=""bd"" Property=""Background"" Value=""#47B8EC""/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <!-- Dark TextBox -->
    <Style TargetType=""{x:Type TextBox}"">
        <Setter Property=""Background"" Value=""#272727""/>
        <Setter Property=""Foreground"" Value=""#FFFFFF""/>
        <Setter Property=""CaretBrush"" Value=""#60CDFF""/>
        <Setter Property=""BorderBrush"" Value=""#3D3D3D""/>
        <Setter Property=""BorderThickness"" Value=""1""/>
        <Setter Property=""Padding"" Value=""8,5""/>
        <Setter Property=""FontSize"" Value=""12.5""/>
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""TextBox"">
                    <Border x:Name=""bd"" Background=""{TemplateBinding Background}"" BorderBrush=""{TemplateBinding BorderBrush}""
                            BorderThickness=""1"" CornerRadius=""4"">
                        <ScrollViewer x:Name=""PART_ContentHost"" VerticalAlignment=""Center"" Margin=""2,0""/>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property=""IsKeyboardFocused"" Value=""True"">
                            <Setter TargetName=""bd"" Property=""BorderBrush"" Value=""#60CDFF""/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <!-- Dark ContextMenu & MenuItem -->
    <Style TargetType=""{x:Type ContextMenu}"">
        <Setter Property=""Background"" Value=""#2B2B2B""/>
        <Setter Property=""Foreground"" Value=""#F3F3F3""/>
        <Setter Property=""BorderBrush"" Value=""#424242""/>
        <Setter Property=""BorderThickness"" Value=""1""/>
        <Setter Property=""Padding"" Value=""4""/>
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""ContextMenu"">
                    <Border Background=""{TemplateBinding Background}"" BorderBrush=""{TemplateBinding BorderBrush}""
                            BorderThickness=""1"" CornerRadius=""6"" Padding=""4"" SnapsToDevicePixels=""True"">
                        <Border.Effect>
                            <DropShadowEffect Color=""Black"" BlurRadius=""14"" ShadowDepth=""4"" Opacity=""0.55""/>
                        </Border.Effect>
                        <StackPanel IsItemsHost=""True"" KeyboardNavigation.DirectionalNavigation=""Cycle""/>
                    </Border>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <Style TargetType=""{x:Type MenuItem}"">
        <Setter Property=""Foreground"" Value=""#F3F3F3""/>
        <Setter Property=""Background"" Value=""Transparent""/>
        <Setter Property=""FontSize"" Value=""12.5""/>
        <Setter Property=""Padding"" Value=""10,6""/>
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""MenuItem"">
                    <Border x:Name=""bd"" Background=""{TemplateBinding Background}"" CornerRadius=""4"" Padding=""{TemplateBinding Padding}"" Margin=""0,1"">
                        <Grid>
                            <Grid.ColumnDefinitions>
                                <ColumnDefinition Width=""22""/>
                                <ColumnDefinition Width=""*""/>
                                <ColumnDefinition Width=""Auto""/>
                            </Grid.ColumnDefinitions>
                            <TextBlock x:Name=""chk"" Grid.Column=""0"" Text=""&#xE73E;"" FontFamily=""Segoe Fluent Icons, Segoe MDL2 Assets""
                                       FontSize=""11"" Foreground=""#60CDFF"" VerticalAlignment=""Center"" Visibility=""Collapsed""/>
                            <ContentPresenter Grid.Column=""1"" ContentSource=""Header"" VerticalAlignment=""Center"" RecognizesAccessKey=""True""/>
                            <TextBlock x:Name=""arrow"" Grid.Column=""2"" Text=""&#xE76C;"" FontFamily=""Segoe Fluent Icons, Segoe MDL2 Assets""
                                       FontSize=""10"" Foreground=""#A0A0A0"" Margin=""14,0,0,0"" VerticalAlignment=""Center"" Visibility=""Collapsed""/>
                            <Popup x:Name=""PART_Popup"" Placement=""Right"" IsOpen=""{TemplateBinding IsSubmenuOpen}"" AllowsTransparency=""True"" Focusable=""False"">
                                <Border Background=""#2B2B2B"" BorderBrush=""#424242"" BorderThickness=""1"" CornerRadius=""6"" Padding=""4"">
                                    <StackPanel IsItemsHost=""True""/>
                                </Border>
                            </Popup>
                        </Grid>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property=""IsHighlighted"" Value=""True"">
                            <Setter TargetName=""bd"" Property=""Background"" Value=""#3A3A3A""/>
                        </Trigger>
                        <Trigger Property=""IsChecked"" Value=""True"">
                            <Setter TargetName=""chk"" Property=""Visibility"" Value=""Visible""/>
                        </Trigger>
                        <Trigger Property=""HasItems"" Value=""True"">
                            <Setter TargetName=""arrow"" Property=""Visibility"" Value=""Visible""/>
                        </Trigger>
                        <Trigger Property=""IsEnabled"" Value=""False"">
                            <Setter Property=""Opacity"" Value=""0.4""/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <Style TargetType=""{x:Type Separator}"">
        <Setter Property=""Background"" Value=""#3D3D3D""/>
        <Setter Property=""Height"" Value=""1""/>
        <Setter Property=""Margin"" Value=""6,4""/>
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""Separator"">
                    <Border Background=""{TemplateBinding Background}"" Height=""1""/>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <!-- Dark CheckBox -->
    <Style TargetType=""{x:Type CheckBox}"">
        <Setter Property=""Foreground"" Value=""#F3F3F3""/>
        <Setter Property=""FontSize"" Value=""12.5""/>
        <Setter Property=""Cursor"" Value=""Hand""/>
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""CheckBox"">
                    <StackPanel Orientation=""Horizontal"" VerticalAlignment=""Center"">
                        <Border x:Name=""box"" Width=""18"" Height=""18"" CornerRadius=""3"" Background=""#232323""
                                BorderBrush=""#666666"" BorderThickness=""1"" Margin=""0,0,8,0"">
                            <TextBlock x:Name=""mark"" Text=""&#xE73E;"" FontFamily=""Segoe Fluent Icons, Segoe MDL2 Assets""
                                       FontSize=""11"" Foreground=""#0D0D0D"" HorizontalAlignment=""Center"" VerticalAlignment=""Center"" Visibility=""Collapsed""/>
                        </Border>
                        <ContentPresenter VerticalAlignment=""Center""/>
                    </StackPanel>
                    <ControlTemplate.Triggers>
                        <Trigger Property=""IsChecked"" Value=""True"">
                            <Setter TargetName=""box"" Property=""Background"" Value=""#60CDFF""/>
                            <Setter TargetName=""box"" Property=""BorderBrush"" Value=""#60CDFF""/>
                            <Setter TargetName=""mark"" Property=""Visibility"" Value=""Visible""/>
                        </Trigger>
                        <Trigger Property=""IsMouseOver"" Value=""True"">
                            <Setter TargetName=""box"" Property=""BorderBrush"" Value=""#8CD8FF""/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <!-- Dark Fluent Slider -->
    <Style TargetType=""{x:Type Slider}"">
        <Setter Property=""Height"" Value=""24""/>
        <Setter Property=""IsMoveToPointEnabled"" Value=""True""/>
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""Slider"">
                    <Grid VerticalAlignment=""Center"">
                        <Border Height=""4"" CornerRadius=""2"" Background=""#404040"" VerticalAlignment=""Center""/>
                        <Track x:Name=""PART_Track"">
                            <Track.DecreaseRepeatButton>
                                <RepeatButton Command=""Slider.DecreaseLarge"" Focusable=""False"">
                                    <RepeatButton.Template>
                                        <ControlTemplate TargetType=""RepeatButton"">
                                            <Border Height=""4"" CornerRadius=""2"" Background=""#60CDFF"" VerticalAlignment=""Center""/>
                                        </ControlTemplate>
                                    </RepeatButton.Template>
                                </RepeatButton>
                            </Track.DecreaseRepeatButton>
                            <Track.Thumb>
                                <Thumb Width=""16"" Height=""16"" Cursor=""Hand"">
                                    <Thumb.Template>
                                        <ControlTemplate TargetType=""Thumb"">
                                            <Grid>
                                                <Ellipse Fill=""#3A3A3A"" Stroke=""#5A5A5A"" StrokeThickness=""1""/>
                                                <Ellipse x:Name=""inner"" Width=""9"" Height=""9"" Fill=""#60CDFF""/>
                                            </Grid>
                                            <ControlTemplate.Triggers>
                                                <Trigger Property=""IsMouseOver"" Value=""True"">
                                                    <Setter TargetName=""inner"" Property=""Width"" Value=""11""/>
                                                    <Setter TargetName=""inner"" Property=""Height"" Value=""11""/>
                                                </Trigger>
                                            </ControlTemplate.Triggers>
                                        </ControlTemplate>
                                    </Thumb.Template>
                                </Thumb>
                            </Track.Thumb>
                            <Track.IncreaseRepeatButton>
                                <RepeatButton Command=""Slider.IncreaseLarge"" Focusable=""False"" Opacity=""0""/>
                            </Track.IncreaseRepeatButton>
                        </Track>
                    </Grid>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <!-- Dark Fluent ComboBox -->
    <Style TargetType=""{x:Type ComboBox}"">
        <Setter Property=""Background"" Value=""#2B2B2B""/>
        <Setter Property=""Foreground"" Value=""#F3F3F3""/>
        <Setter Property=""BorderBrush"" Value=""#424242""/>
        <Setter Property=""BorderThickness"" Value=""1""/>
        <Setter Property=""Padding"" Value=""10,5""/>
        <Setter Property=""FontSize"" Value=""12.5""/>
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""ComboBox"">
                    <Grid>
                        <ToggleButton x:Name=""toggle"" IsChecked=""{Binding IsDropDownOpen, Mode=TwoWay, RelativeSource={RelativeSource TemplatedParent}}""
                                      Focusable=""False"" ClickMode=""Press"" Cursor=""Hand"">
                            <ToggleButton.Template>
                                <ControlTemplate TargetType=""ToggleButton"">
                                    <Border x:Name=""bd"" Background=""#2B2B2B"" BorderBrush=""#424242"" BorderThickness=""1"" CornerRadius=""4"">
                                        <Grid>
                                            <Grid.ColumnDefinitions>
                                                <ColumnDefinition Width=""*""/>
                                                <ColumnDefinition Width=""26""/>
                                            </Grid.ColumnDefinitions>
                                            <TextBlock Grid.Column=""1"" Text=""&#xE70D;"" FontFamily=""Segoe Fluent Icons, Segoe MDL2 Assets""
                                                       FontSize=""10"" Foreground=""#C0C0C0"" HorizontalAlignment=""Center"" VerticalAlignment=""Center""/>
                                        </Grid>
                                    </Border>
                                    <ControlTemplate.Triggers>
                                        <Trigger Property=""IsMouseOver"" Value=""True"">
                                            <Setter TargetName=""bd"" Property=""Background"" Value=""#353535""/>
                                        </Trigger>
                                    </ControlTemplate.Triggers>
                                </ControlTemplate>
                            </ToggleButton.Template>
                        </ToggleButton>
                        <ContentPresenter IsHitTestVisible=""False"" Content=""{TemplateBinding SelectionBoxItem}""
                                          ContentTemplate=""{TemplateBinding SelectionBoxItemTemplate}""
                                          Margin=""10,5,28,5"" VerticalAlignment=""Center"" HorizontalAlignment=""Left""/>
                        <Popup x:Name=""Popup"" Placement=""Bottom"" IsOpen=""{TemplateBinding IsDropDownOpen}"" AllowsTransparency=""True"" Focusable=""False"">
                            <Border MinWidth=""{TemplateBinding ActualWidth}"" MaxHeight=""260"" Margin=""0,2,0,0""
                                    Background=""#2B2B2B"" BorderBrush=""#454545"" BorderThickness=""1"" CornerRadius=""6"" Padding=""3"">
                                <ScrollViewer>
                                    <StackPanel IsItemsHost=""True""/>
                                </ScrollViewer>
                            </Border>
                        </Popup>
                    </Grid>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
        <Setter Property=""ItemContainerStyle"">
            <Setter.Value>
                <Style TargetType=""ComboBoxItem"">
                    <Setter Property=""Foreground"" Value=""#F3F3F3""/>
                    <Setter Property=""Background"" Value=""Transparent""/>
                    <Setter Property=""Padding"" Value=""10,6""/>
                    <Setter Property=""Template"">
                        <Setter.Value>
                            <ControlTemplate TargetType=""ComboBoxItem"">
                                <Border x:Name=""bd"" Background=""{TemplateBinding Background}"" CornerRadius=""4"" Padding=""{TemplateBinding Padding}"">
                                    <ContentPresenter/>
                                </Border>
                                <ControlTemplate.Triggers>
                                    <Trigger Property=""IsHighlighted"" Value=""True"">
                                        <Setter TargetName=""bd"" Property=""Background"" Value=""#3C3C3C""/>
                                    </Trigger>
                                    <Trigger Property=""IsSelected"" Value=""True"">
                                        <Setter TargetName=""bd"" Property=""Background"" Value=""#344652""/>
                                    </Trigger>
                                </ControlTemplate.Triggers>
                            </ControlTemplate>
                        </Setter.Value>
                    </Setter>
                </Style>
            </Setter.Value>
        </Setter>
    </Style>

    <!-- Dark Fluent DataGrid -->
    <Style TargetType=""{x:Type DataGrid}"">
        <Setter Property=""Background"" Value=""#1F1F1F""/>
        <Setter Property=""Foreground"" Value=""#F3F3F3""/>
        <Setter Property=""BorderThickness"" Value=""0""/>
        <Setter Property=""RowBackground"" Value=""#1F1F1F""/>
        <Setter Property=""AlternatingRowBackground"" Value=""#222222""/>
        <Setter Property=""HorizontalGridLinesBrush"" Value=""#2A2A2A""/>
        <Setter Property=""VerticalGridLinesBrush"" Value=""#2A2A2A""/>
        <Setter Property=""GridLinesVisibility"" Value=""Horizontal""/>
        <Setter Property=""HeadersVisibility"" Value=""Column""/>
        <Setter Property=""RowHeaderWidth"" Value=""0""/>
        <Setter Property=""SelectionMode"" Value=""Single""/>
        <Setter Property=""SelectionUnit"" Value=""FullRow""/>
        <Setter Property=""IsReadOnly"" Value=""True""/>
        <Setter Property=""CanUserAddRows"" Value=""False""/>
        <Setter Property=""CanUserDeleteRows"" Value=""False""/>
        <Setter Property=""CanUserResizeRows"" Value=""False""/>
        <Setter Property=""AutoGenerateColumns"" Value=""False""/>
        <Setter Property=""FontSize"" Value=""12.5""/>
    </Style>

    <Style TargetType=""{x:Type DataGridColumnHeader}"">
        <Setter Property=""Background"" Value=""#242424""/>
        <Setter Property=""Foreground"" Value=""#CCCCCC""/>
        <Setter Property=""BorderBrush"" Value=""#323232""/>
        <Setter Property=""BorderThickness"" Value=""0,0,1,1""/>
        <Setter Property=""Padding"" Value=""10,7""/>
        <Setter Property=""FontSize"" Value=""12""/>
        <Setter Property=""FontWeight"" Value=""SemiBold""/>
        <Setter Property=""HorizontalContentAlignment"" Value=""Left""/>
        <Setter Property=""Cursor"" Value=""Hand""/>
        <Style.Triggers>
            <Trigger Property=""IsMouseOver"" Value=""True"">
                <Setter Property=""Background"" Value=""#2E2E2E""/>
            </Trigger>
        </Style.Triggers>
    </Style>

    <Style TargetType=""{x:Type DataGridRow}"">
        <Setter Property=""Background"" Value=""#1F1F1F""/>
        <Setter Property=""Foreground"" Value=""#F3F3F3""/>
        <Setter Property=""MinHeight"" Value=""28""/>
        <Setter Property=""BorderThickness"" Value=""0""/>
        <Style.Triggers>
            <Trigger Property=""IsMouseOver"" Value=""True"">
                <Setter Property=""Background"" Value=""#2A2A2A""/>
            </Trigger>
            <Trigger Property=""IsSelected"" Value=""True"">
                <Setter Property=""Background"" Value=""#303C46""/>
                <Setter Property=""Foreground"" Value=""#FFFFFF""/>
            </Trigger>
        </Style.Triggers>
    </Style>

    <Style TargetType=""{x:Type DataGridCell}"">
        <Setter Property=""BorderThickness"" Value=""0""/>
        <Setter Property=""Padding"" Value=""8,4""/>
        <Setter Property=""FocusVisualStyle"" Value=""{x:Null}""/>
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""DataGridCell"">
                    <Border Background=""{TemplateBinding Background}"" Padding=""{TemplateBinding Padding}"">
                        <ContentPresenter VerticalAlignment=""Center""/>
                    </Border>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
        <Style.Triggers>
            <Trigger Property=""IsSelected"" Value=""True"">
                <Setter Property=""Background"" Value=""Transparent""/>
                <Setter Property=""Foreground"" Value=""#FFFFFF""/>
            </Trigger>
        </Style.Triggers>
    </Style>

</ResourceDictionary>";
            return (ResourceDictionary)XamlReader.Parse(xaml);
        }
    }
}
