using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Xunit;
using static VelopackUpdateDialog.TestSupport;

namespace VelopackUpdateDialog;

// 互換のために残した外観オプションへ何を渡しても、UpdateDialogWindow の外観が変わらないこと。
[Collection(AvaloniaWindowCollection.Name)]
public class WindowAppearanceTests
{
    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheAppearance_IsFixedRegardlessOfTheLegacyOptions(bool setLegacyOptions)
    {
        var options = new UpdateDialogOptions();
        if (setLegacyOptions)
        {
            options.ChromeMode = WindowChromeMode.System;
            options.ResizeMode = WindowResizeMode.Resizable;
            options.InitialSize = new Size(700, 400);
            options.MinSize = new Size(560, 200);
            options.MaxSize = new Size(900, 600);
            options.AccentBrush = Brushes.Red;
        }

        var window = new UpdateDialogWindow(CreateViewModel(new ControlledUpdateManager(), _ => { }, options));

        Assert.True(window.ExtendClientAreaToDecorationsHint);
        Assert.Equal(-1, window.ExtendClientAreaTitleBarHeightHint);
        Assert.Equal(WindowDecorations.BorderOnly, window.WindowDecorations);
        Assert.True(window.FindControl<Control>("CustomTitleBar")!.IsVisible);
        Assert.Equal(SizeToContent.WidthAndHeight, window.SizeToContent);
        Assert.False(window.CanResize);
        Assert.Equal(UpdateDialogDefaults.ContentWidth, window.MinWidth);
        Assert.Equal(UpdateDialogDefaults.ContentWidth, window.MaxWidth);
        Assert.Equal(0, window.MinHeight);
        Assert.Equal(double.PositiveInfinity, window.MaxHeight);
        var body = window.FindControl<UpdateDialogView>("DialogBody")!;
        Assert.True(body.TryFindResource("UpdateDialog.AccentBrush", body.ActualThemeVariant, out var accent));
        Assert.NotEqual(Colors.Red, Assert.IsAssignableFrom<ISolidColorBrush>(accent).Color);
    }
}
