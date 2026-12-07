using System.Collections.Frozen;
using System.Diagnostics;
using System.IO;
using LaTeXInserter.Abstractions;

namespace LaTeXInserter.Services;

/// <summary>
/// Performs one-time migrations on the user's <c>custom_mappings.txt</c> when
/// built-in command defaults are overhauled across app updates.
/// </summary>
public sealed class MappingMigrationService : IMappingMigrationService
{
    internal const int CurrentMigrationVersion = 1;

    /// <summary>
    /// Commands whose defaults were overhauled from Mathematical Alphanumeric
    /// italic glyphs to standard Unicode counterparts in v0.1.2. Any existing
    /// custom mapping entries for these commands are cleared once on update so
    /// the new non-italic defaults take effect for all users without affecting
    /// unrelated custom mappings.
    /// </summary>
    internal static readonly FrozenSet<string> OverhauledItalicCommands = FrozenSet.ToFrozenSet(
    [
        "\\Gamma", "\\Delta", "\\Theta", "\\Lambda", "\\Xi", "\\Pi",
        "\\Sigma", "\\Upsilon", "\\Phi", "\\Psi", "\\Omega",
        "\\alpha", "\\beta", "\\gamma", "\\delta", "\\varepsilon",
        "\\zeta", "\\eta", "\\theta", "\\iota", "\\kappa", "\\lambda",
        "\\mu", "\\nu", "\\xi", "\\pi", "\\rho", "\\varsigma",
        "\\sigma", "\\tau", "\\upsilon", "\\varphi", "\\chi",
        "\\psi", "\\omega", "\\vartheta", "\\phi", "\\varpi",
        "\\varkappa", "\\varrho", "\\epsilon",
        "\\imath", "\\jmath"
    ]);

    private readonly ISettingsService _settingsService;

    public MappingMigrationService(ISettingsService settingsService)
    {
        _settingsService = settingsService;
    }

    public void MigrateIfNeeded()
    {
        var settings = _settingsService.Load();
        if (settings.MappingMigrationVersion >= CurrentMigrationVersion)
            return;

        try
        {
            var customMappingsPath = _settingsService.GetCustomMappingsFilePath();
            if (File.Exists(customMappingsPath))
            {
                var lines = File.ReadAllLines(customMappingsPath);
                var kept = new List<string>(lines.Length);
                var removedAny = false;

                foreach (var line in lines)
                {
                    if (TryExtractCommand(line, out var cmd) && OverhauledItalicCommands.Contains(cmd))
                    {
                        removedAny = true;
                        continue;
                    }

                    kept.Add(line);
                }

                if (removedAny)
                    File.WriteAllLines(customMappingsPath, kept);
            }

            _settingsService.Save(settings with { MappingMigrationVersion = CurrentMigrationVersion });
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"MappingMigrationService.MigrateIfNeeded failed: {ex}");
        }
    }

    private static bool TryExtractCommand(string line, out string command)
    {
        command = string.Empty;
        if (string.IsNullOrWhiteSpace(line))
            return false;

        var trimmed = line.Trim();
        if (trimmed.StartsWith('#'))
            return false;

        var spaceIdx = trimmed.IndexOf(' ');
        if (spaceIdx < 0)
            return false;

        command = trimmed[..spaceIdx];
        return true;
    }
}
