using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using VigilWatt.App.Services;
using Windows.UI;

namespace VigilWatt.App.Controls;

/// <summary>
/// 功 能： 有线徽标里的线缆插头：每个容器各画一份，颜色跟徽标文字走。
/// 2026/12/24 01:45:00 SakuraManJi
/// 与 <see cref="DeviceIconPresenter"/> 同因：画好的元素放进行模型会被行复用带进第二个容器（runtime-pitfalls.md §22）。
/// </summary>
public sealed class WiredCableIconPresenter : ContentControl
{
    public static readonly DependencyProperty IconColorProperty = DependencyProperty.Register(
        nameof(IconColor), typeof(Color), typeof(WiredCableIconPresenter),
        new PropertyMetadata(Microsoft.UI.Colors.Gray, OnIconChanged));

    public Color IconColor
    {
        get => (Color)GetValue(IconColorProperty);
        set => SetValue(IconColorProperty, value);
    }

    public WiredCableIconPresenter()
    {
        Padding = new Thickness(0);
        HorizontalContentAlignment = HorizontalAlignment.Left;
        VerticalContentAlignment = VerticalAlignment.Center;
        Rebuild();
    }

    private static void OnIconChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        => ((WiredCableIconPresenter)d).Rebuild();

    private void Rebuild() => Content = WiredCableIconFactory.Scaled(
        IconColor, WiredCableIconFactory.BadgeWidth, WiredCableIconFactory.BadgeHeight);
}
