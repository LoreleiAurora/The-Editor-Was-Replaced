using System;
using System.Collections.Generic;
using TheEditorWasReplaced.Core;
using TheEditorWasReplaced.Output;
using TMPro;
using UnityEngine;
using GlyphRenderMode = UnityEngine.TextCore.LowLevel.GlyphRenderMode;

namespace TheEditorWasReplaced.Shared;

// Resolves a font option name to a TMP font asset. The game's shipped
// faces load from resources; bundled and system fonts load straight from
// their font files (discovered by SystemFonts - the OS font-name API
// silently failed for every macOS system mono in testing). Anything
// unknown falls back to FiraCode.
internal static class FontAssets
{
  private static readonly Dictionary<string, TMP_FontAsset> _cache = new();

  private static bool _fallbackWarned;

  public static TMP_FontAsset Get(string name)
  {
    if (_cache.TryGetValue(name, out TMP_FontAsset cached) && cached != null)
      return cached;
    TMP_FontAsset font = Load(name);
    _cache[name] = font;
    return font;
  }

  private static TMP_FontAsset Load(string name)
  {
    switch (name)
    {
      case "FiraCode":
        return Resources.Load<TMP_FontAsset>("FiraCode-Regular SDF");
      case "Noto Mono":
        return Resources.Load<TMP_FontAsset>("NotoMono-Regular SDF");
      default:
        return LoadFromFile(name);
    }
  }

  private static TMP_FontAsset LoadFromFile(string name)
  {
    if (!SystemFonts.TryGetFontFile(name, out string path, out int faceIndex))
      return MissingFont(name);
    try
    {
      var asset = TMP_FontAsset.CreateFontAsset(
        path, faceIndex, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024);
      if (asset == null)
        return MissingFont(name);
      asset.name = name;
      return asset;
    }
    catch (Exception e)
    {
      Plugin.Logger.LogWarning($"Console font '{name}' failed to load ({e.Message}); falling back.");
      return FallbackFont();
    }
  }

  private static TMP_FontAsset MissingFont(string name)
  {
    Plugin.Logger.LogWarning($"Console font '{name}' not found; falling back to FiraCode.");
    return FallbackFont();
  }

  private static TMP_FontAsset FallbackFont()
  {
    if (_fallbackWarned)
      return Resources.Load<TMP_FontAsset>("FiraCode-Regular SDF");
    _fallbackWarned = true;
    return Load("FiraCode");
  }
}
