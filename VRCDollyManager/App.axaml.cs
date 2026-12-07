using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Microsoft.AspNetCore.Components.WebView;
using Microsoft.Extensions.DependencyInjection;
using Serilog;
using VRCDollyManager.Client.ViewModels;
using VRCDollyManager.Client.Views;
using VRCDollyManager.Extensions;
using Application = Avalonia.Application;

namespace VRCDollyManager;

public class App : Application, IDisposable
{
    private IClassicDesktopStyleApplicationLifetime? _desktop;
    public static IHost? AppHost { get; private set; }


    public void Dispose()
    {
        if (_desktop != null)
        {
            _desktop.Exit -= Exit;
            _desktop = null;
        }

        AppHost?.Dispose();
        AppHost = null;
    }

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            _desktop = desktop;
            _desktop.Exit += Exit;
            _desktop.MainWindow = new ClientWindow
            {
                DataContext = new ClientWindowViewModel()
            };
        }

        base.OnFrameworkInitializationCompleted();
    }


    private void Exit(object? sender, EventArgs e)
    {
        // WebKitGTK's default web context outlives the window; finalize it before the
        // runtime calls exit(), otherwise glibc's exit handlers abort inside WebKit.
        if (OperatingSystem.IsLinux())
            WebKitShutdown.StopWebKitProcesses();

        try
        {
            AppHost?.Dispose();
            AppHost = null;
        }
        catch (Exception ex)
        {
            Log.Debug(ex, "Host shutdown during exit failed");
        }

        if (OperatingSystem.IsLinux())
            WebKitShutdown.HardExit(0);
        else
            Environment.Exit(0);
    }


    internal static void RunAvaloniaAppWithHosting(string[] args, Func<AppBuilder> buildAvaloniaApp)
    {
        var appBuilder = Host.CreateApplicationBuilder(args);
        appBuilder.Services.AddBlazorWebView();


        try
        {
            appBuilder.Logging
                .ClearProviders()
                .AddSerilog( new LoggerConfiguration()
                .MinimumLevel.Debug()
                .MinimumLevel.Override("Microsoft", Serilog.Events.LogEventLevel.Information)
                .Enrich.FromLogContext()
                .WriteTo.Console()
                .CreateLogger());   
            appBuilder.Services.RegisterServices();
            AppHost = appBuilder.BuildApp();
            AppHost.Start();
            buildAvaloniaApp().StartWithClassicDesktopLifetime(args);
            
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "VDM Fatal Error");
            Console.Error.WriteLine(ex);
            Environment.Exit(1);
        }
    }
}
