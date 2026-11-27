using TheEditorWasReplaced.Core;
using TheEditorWasReplaced.Options;
using TheEditorWasReplaced.Shared;
using TMPro;
using UnityEngine;

namespace TheEditorWasReplaced.Editor;

// Swaps the builtin editor's font. The game's prefabs assign FiraCode to
// every editor text component, so those are exactly the ones this replaces;
// the mod's own UI is excluded via its TEWR_ name prefix. Runs on option
// change and after each editor window opens.
internal static class EditorFont
{
  private const string _gameFontPrefix = "FiraCode";

  // the last font value that actually applied, for separator snap-back
  private static string _appliedFont = "FiraCode";

  private static bool _revertingFont;

  private static bool _subscribed;

  public static void Init()
  {
    if (_subscribed)
      return;
    _subscribed = true;
    OptionHolder.OnOptionChanged += OnOptionChanged;
  }

  private static void OnOptionChanged(string option)
  {
    if (option != ModOptions.EditorFont)
      return;
    string value = ModConfig.EditorFontName;
    // the separator row is not a font: snap back to the previous choice,
    // like the game's own unselectable dropdown entries
    if (value == ModOptions.ConsoleFontSeparator)
    {
      if (!_revertingFont)
      {
        _revertingFont = true;
        OptionHolder.SetOption(ModOptions.EditorFont, _appliedFont);
        _revertingFont = false;
      }
      return;
    }
    _appliedFont = value;
    Apply();
  }

  public static void Apply()
  {
    var font = FontAssets.Get(ModConfig.EditorFontName);
    if (font == null)
      return;
    int swapped = 0;
    // all loaded instances, including inactive windows behind the pause
    // menu and the prefabs future windows spawn from
    foreach (var text in Resources.FindObjectsOfTypeAll<TextMeshProUGUI>())
    {
      if (text.font == null || !text.font.name.StartsWith(_gameFontPrefix))
        continue;
      if (IsModUi(text.transform))
        continue;
      text.font = font;
      swapped++;
    }
    Plugin.Logger.LogInfo($"EditorFont: swapped {swapped} text components to '{font.name}'.");
  }

  private static bool IsModUi(Transform transform)
  {
    while (transform != null)
    {
      if (transform.name.StartsWith("TEWR_"))
        return true;
      transform = transform.parent;
    }
    return false;
  }
}
