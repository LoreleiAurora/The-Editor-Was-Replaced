using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using TheEditorWasReplaced.Core;
using TheEditorWasReplaced.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore;

namespace TheEditorWasReplaced.Docs;

internal static class DocsIcons
{
  private const string _resourceName = "TheEditorWasReplaced.assets.icons-atlas.png";

  private const int _cellSize = 256;

  private const int _columns = 3;

  private static readonly string[] _names =
  {
    "plus", "caret-down", "caret-up", "xmark", "rotate", "search",
    "trash", "chevron-right", "folder", "terminal", "run", "stop",
  };

  private static TMP_SpriteAsset _spriteAsset;

  private static Texture2D _atlas;

  private static bool _failed;

  internal static void EnsureSpriteAsset()
  {
    if (_spriteAsset != null || _failed)
      return;
    try
    {
      var defaultAsset = TMP_Settings.defaultSpriteAsset
        ?? throw new InvalidOperationException("No default TMP sprite asset to attach to.");
      _spriteAsset = ScriptableObject.CreateInstance<TMP_SpriteAsset>();
      _spriteAsset.name = "TEWR Docs Icons";
      // current sprite-asset format; otherwise UpdateLookupTables rebuilds the
      // tables from the null legacy list and crashes
      typeof(TMP_Asset).GetField("m_Version", BindingFlags.NonPublic | BindingFlags.Instance)
        ?.SetValue(_spriteAsset, "1.1.0");
      _spriteAsset.spriteSheet = atlas();
      _spriteAsset.material = new Material(defaultAsset.material) { mainTexture = atlas() };
      for (int i = 0; i < _names.Length; i++)
      {
        var glyph = new TMP_SpriteGlyph(
          (uint)i,
          new GlyphMetrics(32f, 32f, 0f, 26f, 34f),
          new GlyphRect(cellX(i), cellY(i), _cellSize, _cellSize),
          1f,
          0);
        _spriteAsset.spriteGlyphTable.Add(glyph);
        _spriteAsset.spriteCharacterTable.Add(new TMP_SpriteCharacter
        {
          unicode = (uint)(0xF8000 + i),
          glyph = glyph,
          // the game's TMP does not derive glyphIndex from glyph
          glyphIndex = (uint)i,
          name = "tewr-" + _names[i],
          scale = 1f,
        });
      }
      setFaceInfo(_spriteAsset);
      _spriteAsset.UpdateLookupTables();
      var fallbacks = defaultAsset.fallbackSpriteAssets;
      if (fallbacks == null)
      {
        fallbacks = new List<TMP_SpriteAsset>();
        defaultAsset.fallbackSpriteAssets = fallbacks;
      }
      fallbacks.Add(_spriteAsset);
      var found = TMP_SpriteAsset.SearchForSpriteByHashCode(
        TMP_Settings.defaultSpriteAsset, TMP_TextUtilities.GetHashCode("tewr-plus"), true, out var spriteIndex);
      Plugin.Logger.LogInfo(
        $"Docs icons registered ({_names.Length} glyphs); lookup tewr-plus -> {(found != null ? found.name : "NOT FOUND")} (index {spriteIndex}).");
    }
    catch (Exception exception)
    {
      _failed = true;
      Plugin.Logger.LogWarning($"Docs icon registration failed; the docs page will show no inline icons: {exception.Message}");
    }
  }

  private static void setFaceInfo(TMP_SpriteAsset asset)
  {
    var field = typeof(TMP_Asset).GetField("m_FaceInfo", BindingFlags.NonPublic | BindingFlags.Instance);
    if (field == null)
      return;
    object faceInfo = field.GetValue(asset);
    setFieldOn(field.FieldType, faceInfo, "pointSize", 24f);
    setFieldOn(field.FieldType, faceInfo, "scale", 1f);
    setFieldOn(field.FieldType, faceInfo, "lineHeight", 30f);
    setFieldOn(field.FieldType, faceInfo, "ascentLine", 26f);
    setFieldOn(field.FieldType, faceInfo, "baseline", 0f);
    setFieldOn(field.FieldType, faceInfo, "descentLine", -6f);
    field.SetValue(asset, faceInfo);
  }

  private static void setFieldOn(Type type, object target, string name, float value)
  {
    type.GetField(name)?.SetValue(target, value);
  }

  private static Texture2D atlas()
  {
    if (_atlas != null)
      return _atlas;
    var pixels = decodeRgba(EmbeddedResources.ReadBytes(_resourceName), out var width, out var height);
    _atlas = new Texture2D(width, height, TextureFormat.RGBA32, false);
    _atlas.SetPixels32(pixels);
    _atlas.Apply(false, true);
    return _atlas;
  }

  private static Color32[] decodeRgba(byte[] png, out int width, out int height)
  {
    width = height = 0;
    var idat = new List<byte>();
    for (int pos = 8; pos + 8 <= png.Length;)
    {
      int length = readInt(png, pos);
      string type = System.Text.Encoding.ASCII.GetString(png, pos + 4, 4);
      if (type == "IHDR")
      {
        width = readInt(png, pos + 8);
        height = readInt(png, pos + 12);
        int bitDepth = png[pos + 16];
        int colorType = png[pos + 17];
        if (bitDepth != 8 || colorType != 6)
          throw new InvalidDataException($"Unsupported PNG: depth {bitDepth}, color {colorType}");
      }
      else if (type == "IDAT")
      {
        for (int i = 0; i < length; i++)
          idat.Add(png[pos + 8 + i]);
      }
      else if (type == "IEND")
        break;
      pos += 12 + length;
    }

    using var compressed = new MemoryStream(idat.ToArray(), 2, idat.Count - 2);
    using var deflate = new DeflateStream(compressed, CompressionMode.Decompress);
    var raw = new byte[(width * 4 + 1) * height];
    int read = 0;
    while (read < raw.Length)
    {
      int n = deflate.Read(raw, read, raw.Length - read);
      if (n == 0)
        throw new InvalidDataException("Truncated PNG data.");
      read += n;
    }

    var pixels = new Color32[width * height];
    for (int y = 0; y < height; y++)
    {
      int rowStart = y * (width * 4 + 1);
      int filter = raw[rowStart];
      if (filter != 0)
        throw new InvalidDataException($"Unsupported PNG filter {filter}.");
      int textureRow = height - 1 - y;
      for (int x = 0; x < width; x++)
      {
        int src = rowStart + 1 + x * 4;
        pixels[textureRow * width + x] = new Color32(raw[src], raw[src + 1], raw[src + 2], raw[src + 3]);
      }
    }
    return pixels;
  }

  private static int readInt(byte[] data, int offset)
  {
    return (data[offset] << 24) | (data[offset + 1] << 16) | (data[offset + 2] << 8) | data[offset + 3];
  }

  private static int cellX(int index) => index % _columns * _cellSize;

  private static int cellY(int index) => atlasHeight() - (index / _columns + 1) * _cellSize;

  private static int atlasHeight() => (_names.Length + _columns - 1) / _columns * _cellSize;
}
