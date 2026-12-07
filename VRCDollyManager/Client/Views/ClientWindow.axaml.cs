using Avalonia.Controls;
using Avalonia.Controls.WebView;
using Avalonia.Controls.WebView.Blazor;
using Avalonia.Platform;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.FileProviders;
using Serilog;
using VRCDollyManager.Client.ViewModels;
using DispatcherTimer = Avalonia.Threading.DispatcherTimer;

namespace VRCDollyManager.Client.Views;

public partial class ClientWindow : Window
{
    private AvaloniaBlazorWebViewManager? _manager;
    private PhysicalFileProvider? _files;

    public ClientWindow()
    {
        Title = "Dolly Manager";
        InitializeComponent();
        Opened += OnOpenedStartBlazorHost;
        Closing += OnClosingDisposeBlazorHost;
    }

    private async void OnOpenedStartBlazorHost(object? sender, EventArgs e)
    {
        Opened -= OnOpenedStartBlazorHost;

        // Dev/testing hook: auto-close the window after N seconds to exercise shutdown.
        if (int.TryParse(Environment.GetEnvironmentVariable("VDM_AUTOCLOSE_SECONDS"), out var autoCloseSeconds))
            DispatcherTimer.RunOnce(Close, TimeSpan.FromSeconds(autoCloseSeconds));

        try
        {
            // Let the native window handle materialize before creating the webview backend.
            await Task.Yield();

            var view = new NativeWebView();
            view.AdapterCreated += (_, __) => Log.Information("WebView adapter created: {Adapter}", view.AdapterInfo);
            view.EnvironmentRequested += (_, args) =>
            {
                if (args is GtkWebViewEnvironmentRequestedEventArgs gtk)
                {
                    // WebKitGTK embeds via X11/XEmbed, which a Wayland window cannot host;
                    // render offscreen and let Avalonia composite the surface instead.
                    gtk.ExperimentalOffscreen = OperatingSystem.IsLinux()
                        && (Environment.GetEnvironmentVariable("XDG_SESSION_TYPE") == "wayland"
                            || !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("WAYLAND_DISPLAY")));
                }
            };
            _files = new PhysicalFileProvider(Path.Combine(AppContext.BaseDirectory, "wwwroot"));
            _manager = new AvaloniaBlazorWebViewManager(view, App.AppHost!.Services, _files);
            _manager.UnhandledException += (_, ex) => Log.Error(ex, "Unhandled exception in Blazor host");

            await _manager.AddRootComponentAsync(typeof(Main), "#app", ParameterView.Empty);
            _manager.Navigate("/");
            PanelView.Children.Add(view);
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "Failed to start Blazor webview host");
        }
    }

    private async void OnClosingDisposeBlazorHost(object? sender, WindowClosingEventArgs e)
    {
        if (_manager is null)
            return;

        var manager = _manager;
        var files = _files;
        _manager = null;
        _files = null;

        // Dispose the Blazor host while the view is still attached (component teardown makes
        // final JS interop calls), then remove the control and close for real.
        e.Cancel = true;
        await manager.DisposeAsync();
        Content = null;
        files?.Dispose();
        Close();
    }
}
