using LaTeXInserter.Models;
using LaTeXInserter.Services;
using Xunit;

namespace LaTeXInserter.Tests;

public class MappingMigrationServiceTests : IDisposable
{
    private readonly string _tempBase;
    private readonly string _appDataPath;
    private readonly string _customMappingsPath;

    public MappingMigrationServiceTests()
    {
        _tempBase = Path.Combine(
            Path.GetTempPath(),
            "latexinserter-migration-test-" + Guid.NewGuid().ToString("N")[..8]);
        _appDataPath = Path.Combine(_tempBase, "LaTeX Inserter");
        _customMappingsPath = Path.Combine(_appDataPath, "custom_mappings.txt");
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempBase))
            Directory.Delete(_tempBase, recursive: true);
    }

    private SettingsService CreateSettingsService() =>
        new(new DefaultAppDataPathProvider(PlatformKind.Windows, _tempBase));

    [Fact]
    public void MigrateIfNeeded_RemovesOverhauledOverrides_PreservesOtherCustomMappings()
    {
        Directory.CreateDirectory(_appDataPath);
        File.WriteAllLines(_customMappingsPath,
        [
            "# user comment",
            "\\deg °",
            "",
            "\\mu μ",
            "\\beta \U0001D6FD",
            "\\alpha custom_alpha",
            "\\lambda λ",
            "\\to ⟶"
        ]);

        var settingsService = CreateSettingsService();
        var migrator = new MappingMigrationService(settingsService);

        migrator.MigrateIfNeeded();

        var remainingLines = File.ReadAllLines(_customMappingsPath);
        Assert.Equal(["# user comment", "\\deg °", "", "\\to ⟶"], remainingLines);
        Assert.Equal(MappingMigrationService.CurrentMigrationVersion, settingsService.Load().MappingMigrationVersion);

        var converter = new LatexConverterService(settingsService);
        Assert.Equal("°", converter.Convert(@"\deg"));
        Assert.Equal("⟶", converter.Convert(@"\to"));
        Assert.Equal("μ", converter.Convert(@"\mu"));
        Assert.Equal("β", converter.Convert(@"\beta"));
        Assert.Equal("α", converter.Convert(@"\alpha"));
        Assert.Equal("λ", converter.Convert(@"\lambda"));
    }

    [Fact]
    public void MigrateIfNeeded_RunsOnlyOnce_AllowsPostUpdateCustomGreekMappings()
    {
        Directory.CreateDirectory(_appDataPath);
        File.WriteAllLines(_customMappingsPath, ["\\mu μ", "\\deg °"]);

        var settingsService = CreateSettingsService();
        var migrator = new MappingMigrationService(settingsService);

        migrator.MigrateIfNeeded();
        Assert.Equal(["\\deg °"], File.ReadAllLines(_customMappingsPath));

        // User intentionally adds a custom \mu mapping after updating.
        File.WriteAllLines(_customMappingsPath, ["\\deg °", "\\mu µ"]);

        migrator.MigrateIfNeeded();

        Assert.Equal(["\\deg °", "\\mu µ"], File.ReadAllLines(_customMappingsPath));
        var converter = new LatexConverterService(settingsService);
        Assert.Equal("µ", converter.Convert(@"\mu"));
    }

    [Fact]
    public void MigrateIfNeeded_NoCustomMappingsFile_StillMarksMigrated()
    {
        var settingsService = CreateSettingsService();
        var migrator = new MappingMigrationService(settingsService);

        migrator.MigrateIfNeeded();

        Assert.False(File.Exists(_customMappingsPath));
        Assert.Equal(MappingMigrationService.CurrentMigrationVersion, settingsService.Load().MappingMigrationVersion);
    }

    [Fact]
    public void MigrateIfNeeded_OnlyUnrelatedMappings_LeavesFileUntouched()
    {
        Directory.CreateDirectory(_appDataPath);
        const string originalContent = "# keep formatting\n\\deg °\n";
        File.WriteAllText(_customMappingsPath, originalContent);

        var settingsService = CreateSettingsService();
        var migrator = new MappingMigrationService(settingsService);

        migrator.MigrateIfNeeded();

        Assert.Equal(originalContent, File.ReadAllText(_customMappingsPath));
        Assert.Equal(MappingMigrationService.CurrentMigrationVersion, settingsService.Load().MappingMigrationVersion);
    }

    [Fact]
    public void MigrateIfNeeded_RemovesEveryOverhauledCommand_KeepsCustomEntries()
    {
        Directory.CreateDirectory(_appDataPath);
        var lines = MappingMigrationService.OverhauledItalicCommands
            .Select(cmd => $"{cmd} placeholder")
            .Append("\\deg °")
            .ToArray();
        File.WriteAllLines(_customMappingsPath, lines);

        var settingsService = CreateSettingsService();
        var migrator = new MappingMigrationService(settingsService);

        migrator.MigrateIfNeeded();

        Assert.Equal(["\\deg °"], File.ReadAllLines(_customMappingsPath));
    }
}
