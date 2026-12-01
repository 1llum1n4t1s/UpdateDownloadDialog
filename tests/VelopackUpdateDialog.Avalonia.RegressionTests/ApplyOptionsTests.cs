using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Xunit;
using static VelopackUpdateDialog.TestSupport;

namespace VelopackUpdateDialog;

// UpdateDialogWindow のコンストラクターが UpdateDialogOptions を Window の外観へ反映する経路（ApplyOptions）。
[Collection(AvaloniaWindowCollection.Name)]
public class ApplyOptionsTests
{
    private static UpdateDialogWindow CreateWindow(UpdateDialogOptions options)
    {
        var viewModel = CreateViewModel(new ControlledUpdateManager(), _ => { }, options);
        return new UpdateDialogWindow(viewModel);
    }

    [AvaloniaFact]
    public void SystemChrome_UsesOsDecorationsAndASolidBackdrop()
    {
        var window = CreateWindow(new UpdateDialogOptions { ChromeMode = WindowChromeMode.System });

        Assert.False(window.ExtendClientAreaToDecorationsHint);
        Assert.Equal(WindowDecorations.Full, window.WindowDecorations);
        Assert.False(window.FindControl<Control>("CustomTitleBar")!.IsVisible);
        Assert.Equal([WindowTransparencyLevel.None], window.TransparencyLevelHint);
        Assert.False(window.FindControl<Control>("AcrylicBackdrop")!.IsVisible);
        Assert.True(window.FindControl<Control>("SolidBackdrop")!.IsVisible);
    }

    [AvaloniaFact]
    public void CustomChrome_ExtendsIntoTheTitleBarAndKeepsTheAcrylicBackdrop()
    {
        var window = CreateWindow(new UpdateDialogOptions { ChromeMode = WindowChromeMode.Custom });

        Assert.True(window.ExtendClientAreaToDecorationsHint);
        Assert.Equal(-1, window.ExtendClientAreaTitleBarHeightHint);
        Assert.Equal(WindowDecorations.BorderOnly, window.WindowDecorations);
        Assert.True(window.FindControl<Control>("CustomTitleBar")!.IsVisible);
        Assert.True(window.FindControl<Control>("AcrylicBackdrop")!.IsVisible);
    }

    [AvaloniaFact]
    public void AFixedWindowWithoutAnInitialSize_SizesToItsContent()
    {
        var window = CreateWindow(new UpdateDialogOptions { ResizeMode = WindowResizeMode.Fixed });

        Assert.Equal(SizeToContent.WidthAndHeight, window.SizeToContent);
        Assert.False(window.CanResize);
    }

    [AvaloniaFact]
    public void AFixedWindowWithoutAnInitialSizeOffMacOs_HasNoMinimumWidth()
    {
        Assert.SkipWhen(OperatingSystem.IsMacOS(), "macOS adds a minimum width floor; covered by the macOS test");

        var window = CreateWindow(new UpdateDialogOptions { ResizeMode = WindowResizeMode.Fixed });

        Assert.Equal(0, window.MinWidth);
    }

    [AvaloniaFact]
    public void AFixedWindowWithoutAnInitialSizeOnMacOs_FloorsTheWidthAtTheContentMinimum()
    {
        Assert.SkipUnless(OperatingSystem.IsMacOS(), "the minimum width floor exists only on macOS");

        var window = CreateWindow(new UpdateDialogOptions { ResizeMode = WindowResizeMode.Fixed });

        Assert.Equal(UpdateDialogDefaults.ContentMinWidth, window.MinWidth);
    }

    [AvaloniaFact]
    public void AFixedWindowWithAnInitialSize_UsesThatSizeManually()
    {
        var options = new UpdateDialogOptions
        {
            ResizeMode = WindowResizeMode.Fixed,
            InitialSize = new Size(600, 300),
        };

        var window = CreateWindow(options);

        Assert.Equal(SizeToContent.Manual, window.SizeToContent);
        Assert.False(window.CanResize);
        Assert.Equal(600, window.Width);
        Assert.Equal(300, window.Height);
        Assert.Equal(0, window.MinWidth);
    }

    [AvaloniaFact]
    public void AResizableWindowWithDefaults_UsesTheDefaultSizeAndMinimum()
    {
        var window = CreateWindow(new UpdateDialogOptions { ResizeMode = WindowResizeMode.Resizable });

        Assert.Equal(SizeToContent.Manual, window.SizeToContent);
        Assert.True(window.CanResize);
        Assert.Equal(UpdateDialogDefaults.InitialSize.Width, window.Width);
        Assert.Equal(UpdateDialogDefaults.InitialSize.Height, window.Height);
        Assert.Equal(UpdateDialogDefaults.MinSize.Width, window.MinWidth);
        Assert.Equal(UpdateDialogDefaults.MinSize.Height, window.MinHeight);
        Assert.Equal(double.PositiveInfinity, window.MaxWidth);
        Assert.Equal(double.PositiveInfinity, window.MaxHeight);
    }

    [AvaloniaFact]
    public void AResizableWindowWithExplicitSizes_UsesThem()
    {
        var options = new UpdateDialogOptions
        {
            ResizeMode = WindowResizeMode.Resizable,
            InitialSize = new Size(700, 400),
            MinSize = new Size(560, 200),
            MaxSize = new Size(900, 600),
        };

        var window = CreateWindow(options);

        Assert.Equal(700, window.Width);
        Assert.Equal(400, window.Height);
        Assert.Equal(560, window.MinWidth);
        Assert.Equal(200, window.MinHeight);
        Assert.Equal(900, window.MaxWidth);
        Assert.Equal(600, window.MaxHeight);
    }
}
