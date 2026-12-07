using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using LaTeXInserter.Abstractions;
using LaTeXInserter.Models;
using LaTeXInserter.Platform;
using LaTeXInserter.Services;
using LaTeXInserter.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using SharpHook;
using Velopack;

namespace LaTeXInserter;

internal static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        VelopackApp.Build().Run();

        var services = new ServiceCollection();
        ConfigureServices(services);
        var serviceProvider = services.BuildServiceProvider();

        // Migrate legacy italic custom mappings before any service loads Commands/custom_mappings.txt.
        serviceProvider.GetRequiredService<IMappingMigrationService>().MigrateIfNeeded();

        App.SetServiceProvider(serviceProvider);

        BuildAvaloniaApp()
            .StartWithClassicDesktopLifetime(args);
    }

    private static void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton<IAppDataPathProvider, DefaultAppDataPathProvider>();
        services.AddSingleton<ISettingsService, SettingsService>();
        services.AddSingleton<IMappingMigrationService, MappingMigrationService>();
        services.AddSingleton<ILatexConverterService, LatexConverterService>();
        services.AddSingleton<IAccentColorModule, AccentColorModule>();

        // SharpHook. IEventSimulator is registered per-platform by
        // AddPlatformServices — macOS needs a different event-posting route.
        services.AddSingleton<SimpleGlobalHook>();

        // Phase 2 services
        services.AddSingleton<IHotkeyService, HotkeyService>();
        services.AddSingleton<IClipboardProvider, AvaloniaClipboardProvider>();
        services.AddSingleton<IInputSimulatorService, InputSimulatorService>();
        services.AddPlatformServices(PlatformKinds.Current);
        services.AddSingleton<ISubmitPasteService, SubmitPasteService>();

        // Phase 3 — tray & lifecycle
        services.AddSingleton<TrayIconViewModel>();

        // Phase 4 — overlay & dialogs
        services.AddSingleton<OverlayViewModel>();
        services.AddSingleton<UpToDateViewModel>();
        services.AddSingleton<UpdateViewModel>();

        // Phase 5 — hotkey dialog
        services.AddSingleton<HotkeyDialogViewModel>();

        // Settings
        services.AddSingleton<SettingsViewModel>();

        // Custom Mappings
        services.AddSingleton<CustomMappingsViewModel>();

        // Phase 6 — updates
        services.AddSingleton<IUpdateService, UpdateService>();
        services.AddSingleton<IUpdateCoordinator, UpdateCoordinator>();

        services.AddSingleton<AppManager>();
    }

    private static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
            // Avalonia's macOS backend sets NSApplicationActivationPolicyRegular
            // itself, which overrides Info.plist's LSUIElement and puts a Dock
            // icon on a menu-bar-only app. Ignored on Windows.
            .With(new MacOSPlatformOptions { ShowInDock = false })
            .WithInterFont()
            .LogToTrace();
}
