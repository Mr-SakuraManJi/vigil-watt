using System.Numerics;
using System.Runtime.InteropServices;
using VigilWatt.App.Services;
using VigilWatt.App.Views;
using VigilWatt.Core.Utils;
using Microsoft.UI;
using Microsoft.UI.Composition;
using Microsoft.UI.Composition.SystemBackdrops;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using WinRT;

namespace VigilWatt.App;

/// <summary>
/// 功 能： 主窗口：居中内容柱 + 底部毛玻璃圆形导航。
/// 2026/10/06 15:53:36 xliu
/// 2026/12/24 08:15:00 SakuraManJi 底部玻璃圆标导航独立成行 + 柔光氛围层（见 docs/dev/ui-style.md §11）
/// </summary>
public sealed partial class MainWindow : Window
{
    [DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(IntPtr hwnd);

    private string _currentTag = "devices";
    private Button[]? _navButtons;
    private DesktopAcrylicController? _acrylicController;
    private SystemBackdropConfiguration? _backdropConfig;

    public MainWindow()
    {
        InitializeComponent();

        Title = "VigilWatt";
        AppWindow.Title = "VigilWatt";
        ApplyWindowIcon();
        // AppWindow.Resize 用物理像素，按 DPI 换算成 DIP（runtime-pitfalls §6）
        var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
        var dpiScale = GetDpiForWindow(hwnd) / 96.0;
        AppWindow.Resize(new Windows.Graphics.SizeInt32(
            (int)(880 * dpiScale), (int)(640 * dpiScale)));

        // 标题栏融入内容：Win11 / Win10 都做，与背景材质无关（runtime-pitfalls §13）
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);

        ApplyBackdrop();
        SyncTitleBarButtonColors();
        // Clip 兜底：页面内容在窗口压矮时可能溢出布局槽，不裁会压到导航行
        ContentShell.SizeChanged += (_, _) => ContentShell.Clip = new RectangleGeometry
        {
            Rect = new Windows.Foundation.Rect(0, 0, ContentShell.ActualWidth, ContentShell.ActualHeight),
        };
        Activated += (_, e) =>
        {
            App.OnMainWindowActivated();
            if (_backdropConfig is not null)
                _backdropConfig.IsInputActive = e.WindowActivationState != WindowActivationState.Deactivated;
        };
        Root.Loaded += OnRootLoaded;
        Root.ActualThemeChanged += (_, _) =>
        {
            SyncTitleBarButtonColors();
            SyncGlassNavSelection(_currentTag);
            ApplyBackdrop();
        };

        AppWindow.Closing += (s, e) =>
        {
            e.Cancel = true;
            HideToTray();
        };

        _navButtons = [NavDevices, NavStats, NavHistory, NavCapture, NavSettings, NavAbout];
        NavigateTo("devices");
    }

    private void OnRootLoaded(object sender, RoutedEventArgs e)
    {
        // 构造期内容岛尚未就绪，控制器挂接可能空转；加载后再挂一次（幂等）
        ApplyBackdrop();
        SyncTitleBarButtonColors();
        // ThemeShadow 要 Z 位移才看得见；数值过大在 Win10 上偶发裁切
        GlassDock.Translation = new Vector3(0, 0, 32);
        SyncGlassNavSelection(_currentTag);
    }

    /// <summary>隐藏到托盘并安排一次工作集修剪：用户 2026-11-25 明确，隐藏后要的就是任务管理器那个数字。</summary>
    public void HideToTray()
    {
        AppWindow.Hide();
        WorkingSetTrim.Queue();
    }

    /// <summary>
    /// 按用户设置 + 本机能力应用窗口背景材质（设置页改完也会调这里即时生效）。
    /// 三级回退：Acrylic（毛玻璃优先）→ Mica → 纯色分层底。
    /// </summary>
    public void ApplyBackdrop()
    {
        try
        {
            var resolved = WindowBackdrop.Resolve(
                App.Services.Settings.WindowBackdrop,
                WindowBackdrop.IsMicaSupported,
                WindowBackdrop.IsAcrylicSupported);

            ReleaseAcrylic();
            // 通透玻璃走控制器而不是 DesktopAcrylicBackdrop：后者没有 TintOpacity/LuminosityOpacity，
            // 默认白色调太浓，桌面壁纸几乎透不出来（见 dev/ui-style.md §11）
            if (resolved == WindowBackdrop.Acrylic)
            {
                var dark = Root.ActualTheme == ElementTheme.Dark;
                var config = new SystemBackdropConfiguration
                {
                    IsInputActive = true,
                    Theme = dark ? SystemBackdropTheme.Dark : SystemBackdropTheme.Light,
                };
                var controller = WindowBackdrop.CreateAcrylicController(dark);
                controller.SetSystemBackdropConfiguration(config);
                controller.AddSystemBackdropTarget(this.As<ICompositionSupportsSystemBackdrop>());
                _backdropConfig = config;
                _acrylicController = controller;
                SystemBackdrop = null;
                Root.Background = null;
                Log.Info($"窗口材质: Acrylic(控制器), State={controller.State}, TintOpacity={controller.TintOpacity}");
                return;
            }

            Log.Info($"窗口材质: {resolved}（Mica={WindowBackdrop.IsMicaSupported}, Acrylic={WindowBackdrop.IsAcrylicSupported}）");
            var backdrop = WindowBackdrop.Create(resolved);
            SystemBackdrop = backdrop;

            // 关键：有材质时 Root 必须透明，铺任何不透明背景都会把材质整个盖住（包括 Mica）。
            Root.Background = backdrop == null
                ? (Brush)Application.Current.Resources["SolidBackgroundFillColorBaseBrush"]
                : null;
        }
        catch (Exception ex)
        {
            Log.Warn($"应用窗口背景失败，回退纯色: {ex.Message}");
            ReleaseAcrylic();
            SystemBackdrop = null;
            try
            {
                Root.Background = (Brush)Application.Current.Resources["SolidBackgroundFillColorBaseBrush"];
            }
            catch { /* 连资源都拿不到就保持现状 */ }
        }
    }

    private void ReleaseAcrylic()
    {
        _acrylicController?.RemoveAllSystemBackdropTargets();
        _acrylicController?.Dispose();
        _acrylicController = null;
        _backdropConfig = null;
    }

    /// <summary>
    /// ExtendsContentIntoTitleBar 之后，右上角系统按钮由 DWM 绘制、颜色不自动跟随主题
    /// （Win10 深色下会变成"黑按钮配深底"，几乎看不见），这里按当前主题显式刷一遍前景色。
    /// </summary>
    private void SyncTitleBarButtonColors()
    {
        try
        {
            var bar = AppWindow.TitleBar;
            var dark = Root.ActualTheme == ElementTheme.Dark;
            var fg = dark ? Microsoft.UI.Colors.White : Microsoft.UI.Colors.Black;
            bar.ButtonForegroundColor = fg;
            bar.ButtonHoverForegroundColor = fg;
            bar.ButtonPressedForegroundColor = fg;
            bar.ButtonInactiveForegroundColor = Microsoft.UI.Colors.Gray;
        }
        catch (Exception ex)
        {
            Log.Warn($"同步标题栏按钮配色失败: {ex.Message}");
        }
    }

    /// <summary>
    /// 运行时再设一次窗口图标：非打包 WinUI 3 有时不继承 exe 的 Win32 图标资源，
    /// 任务栏 / Alt-Tab 会显示成空白方块。
    /// ⚠ 本方法在窗口构造期调用，异常必须自己吞掉（构造期抛出会让应用起不来）。
    /// </summary>
    private void ApplyWindowIcon()
    {
        try
        {
            var path = Path.Combine(AppContext.BaseDirectory, "Assets", "VigilWatt.ico");
            if (File.Exists(path))
            {
                AppWindow.SetIcon(path);
            }
            else
            {
                Log.Warn($"窗口图标文件不存在，跳过 SetIcon: {path}");
            }
        }
        catch (Exception ex)
        {
            Log.Warn($"设置窗口图标失败: {ex.Message}");
        }
    }

    private void GlassNav_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string tag }) return;
        NavigateTo(tag);
    }

    private void NavigateTo(string tag)
    {
        if (tag == _currentTag
            && ContentFrame.Content is not DeviceDetailPage
            && ContentFrame.Content is not null)
        {
            SyncGlassNavSelection(tag);
            return;
        }

        ContentFrame.Navigate(tag switch
        {
            "devices" => typeof(DevicesPage),
            "stats" => typeof(StatsPage),
            "history" => typeof(HistoryPage),
            "capture" => typeof(CapturePage),
            "settings" => typeof(SettingsPage),
            "about" => typeof(AboutPage),
            _ => typeof(DevicesPage),
        });
        // 各页都已 NavigationCacheMode.Required 常驻，BackStack 只剩无界累积的簿记（CR-65）
        ContentFrame.BackStack.Clear();
        _currentTag = tag;
        SyncGlassNavSelection(tag);
    }

    /// <summary>选中圆标用浅色玻璃底；未选中保持透明，只留描边圆。</summary>
    private void SyncGlassNavSelection(string tag)
    {
        if (_navButtons is null) return;

        var dark = Root.ActualTheme == ElementTheme.Dark;
        var selectedFill = dark
            ? ColorHelper.FromArgb(0x55, 0xFF, 0xFF, 0xFF)
            : ColorHelper.FromArgb(0x55, 0x00, 0x00, 0x00);
        var idleStroke = dark
            ? ColorHelper.FromArgb(0x40, 0xFF, 0xFF, 0xFF)
            : ColorHelper.FromArgb(0x28, 0x00, 0x00, 0x00);

        foreach (var btn in _navButtons)
        {
            var selected = Equals(btn.Tag, tag);
            btn.Background = selected
                ? new SolidColorBrush(selectedFill)
                : new SolidColorBrush(Microsoft.UI.Colors.Transparent);
            btn.BorderBrush = new SolidColorBrush(idleStroke);
            btn.BorderThickness = new Thickness(1);
            btn.Opacity = selected ? 1.0 : 0.78;
        }
    }
}
