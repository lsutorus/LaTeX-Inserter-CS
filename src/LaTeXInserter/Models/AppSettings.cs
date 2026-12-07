using SharpHook.Data;

namespace LaTeXInserter.Models;

public sealed record AppSettings(
    HotkeyChord Hotkey = default,
    bool StartOnStartup = false,
    int InputFontSize = 16,
    int PreviewFontSize = 20,
    string AccentColor = "#404040",
    bool AutocompleteEnabled = true,
    int MappingMigrationVersion = 0
)
{
    public static AppSettings Default => new()
    {
        Hotkey = new HotkeyChord(ModifierMask.Control | ModifierMask.Alt, KeyCode.VcM)
    };
}
