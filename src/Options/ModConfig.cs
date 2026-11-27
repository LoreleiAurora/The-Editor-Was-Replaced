using UnityEngine;

namespace TheEditorWasReplaced.Options;

internal static class ModConfig
{
  public static bool HideDefaultFileWindows =>
    OptionHolder.GetString(ModOptions.HideDefaultFileWindows, "enabled") == "enabled";

  public static int OutputScrollbackLimit =>
    Mathf.RoundToInt(Mathf.Clamp(OptionHolder.GetFloat(ModOptions.OutputScrollback, 100f),
      10f, 5000f));

  public static string ConsoleFontName =>
    OptionHolder.GetString(ModOptions.ConsoleFont, "FiraCode");

  public static string EditorFontName =>
    OptionHolder.GetString(ModOptions.EditorFont, "FiraCode");

  public static float SidebarIndentWidth =>
    OptionHolder.GetString(ModOptions.SidebarIndent, "2 spaces") switch
    {
      "4 spaces" => 24f,
      "tab" => 40f,
      _ => 12f,
    };

  public static bool ShowFilePaths =>
    OptionHolder.GetString(ModOptions.ShowFilePaths, "disabled") == "enabled";

  public static bool ShowDeleteButtons =>
    OptionHolder.GetString(ModOptions.ShowDeleteButtons, "disabled") == "enabled";

  public static string CodeIndentUnit =>
    OptionHolder.GetString(ModOptions.CodeIndent, "2 spaces") switch
    {
      "tab" => "\t",
      "4 spaces" => "    ",
      _ => "  ",
    };

  public static bool IsFocusSearchPressed() =>
    OptionHolder.GetKeyCombination(ModOptions.FocusSidebarSearch).IsKeyPressed(pressedRightThisFrame: true);

  public static bool IsToggleOutputBarPressed() =>
    OptionHolder.GetKeyCombination(ModOptions.ToggleOutputBar).IsKeyPressed(pressedRightThisFrame: true);
}
