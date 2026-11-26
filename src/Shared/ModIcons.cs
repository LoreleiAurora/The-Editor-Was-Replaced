using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using TheEditorWasReplaced.Core;
using UnityEngine;

namespace TheEditorWasReplaced.Shared;

internal static class ModIcons
{
  private const string _resourcePrefix = "TheEditorWasReplaced.assets.";

  private static Sprite _rotate;

  private static Sprite _trash;

  private static Sprite _chevron;

  private static Sprite _caretUp;

  private static Sprite _caretDown;

  private static Sprite _xmark;

  private static Sprite _plus;

  private static Sprite _folder;

  private static Sprite _search;

  private static Sprite _terminal;

  private static Sprite _externalLink;

  private static readonly Dictionary<string, Sprite> _tinted = new();

  // color baked into a texture copy: Image.color tints proved unreliable
  // on the game's atlas sprites, so run/stop icons get colored pixels.
  // The atlas textures are not CPU-readable, so a RenderTexture blit
  // makes the pixels available first. textureRect can be fractional and
  // stick out past the page edge, so it is clamped. Any failure falls
  // back to the untinted sprite: an icon must never take down Update.
  public static Sprite Tinted(Sprite source, Color color)
  {
    if (source == null)
      return null;
    string key = source.GetInstanceID() + ":" + color;
    if (_tinted.TryGetValue(key, out var cached))
      return cached;
    try
    {
      var atlas = source.texture;
      var rect = source.textureRect;
      int x = Mathf.Clamp((int)rect.x, 0, atlas.width - 1);
      int y = Mathf.Clamp((int)rect.y, 0, atlas.height - 1);
      int width = Mathf.Clamp(Mathf.CeilToInt(rect.width), 1, atlas.width - x);
      int height = Mathf.Clamp(Mathf.CeilToInt(rect.height), 1, atlas.height - y);
      Color[] pixels;
      try
      {
        pixels = atlas.GetPixels(x, y, width, height);
      }
      catch (Exception)
      {
        // game atlas textures are not CPU-readable: blit through a
        // RenderTexture to get the pixels back out
        Plugin.Logger.LogInfo("ModIcons: atlas texture not readable, blitting for tint.");
        var readable = blitToReadable(atlas);
        pixels = readable.GetPixels(x, y, width, height);
        UnityEngine.Object.Destroy(readable);
      }
      for (int i = 0; i < pixels.Length; i++)
        pixels[i] *= color;
      var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
      texture.SetPixels(pixels);
      texture.Apply(false, true);
      var sprite = Sprite.Create(
        texture,
        new Rect(0, 0, width, height),
        new Vector2(0.5f, 0.5f),
        source.pixelsPerUnit);
      _tinted[key] = sprite;
      return sprite;
    }
    catch (Exception e)
    {
      Plugin.Logger.LogWarning($"ModIcons: tint failed, using untinted sprite ({e.Message}).");
      _tinted[key] = source;
      return source;
    }
  }

  private static Texture2D blitToReadable(Texture2D atlas)
  {
    var rt = RenderTexture.GetTemporary(atlas.width, atlas.height, 0, RenderTextureFormat.ARGB32);
    var previous = RenderTexture.active;
    RenderTexture.active = rt;
    Graphics.Blit(atlas, rt);
    var readable = new Texture2D(atlas.width, atlas.height, TextureFormat.RGBA32, false);
    readable.ReadPixels(new Rect(0, 0, atlas.width, atlas.height), 0, 0);
    readable.Apply(false, false);
    RenderTexture.active = previous;
    RenderTexture.ReleaseTemporary(rt);
    return readable;
  }

  public static Sprite RotateSprite(float designSize)
  {
    return _rotate ??= createSprite(EmbeddedResources.ReadBytes(_resourcePrefix + "rotate.png"), designSize);
  }

  public static Sprite TrashSprite(float designSize)
  {
    return _trash ??= createSprite(EmbeddedResources.ReadBytes(_resourcePrefix + "trash.png"), designSize);
  }

  public static Sprite ChevronSprite(float designSize)
  {
    return _chevron ??= createSprite(EmbeddedResources.ReadBytes(_resourcePrefix + "chevron-right.png"), designSize);
  }

  public static Sprite FolderSprite(float designSize)
  {
    return _folder ??= createSprite(EmbeddedResources.ReadBytes(_resourcePrefix + "folder.png"), designSize);
  }

  public static Sprite CaretUpSprite(float designSize)
  {
    return _caretUp ??= createSprite(EmbeddedResources.ReadBytes(_resourcePrefix + "caret-up.png"), designSize);
  }

  public static Sprite CaretDownSprite(float designSize)
  {
    return _caretDown ??= createSprite(EmbeddedResources.ReadBytes(_resourcePrefix + "caret-down.png"), designSize);
  }

  public static Sprite XMarkSprite(float designSize)
  {
    return _xmark ??= createSprite(EmbeddedResources.ReadBytes(_resourcePrefix + "xmark.png"), designSize);
  }

  public static Sprite PlusSprite(float designSize)
  {
    return _plus ??= createSprite(EmbeddedResources.ReadBytes(_resourcePrefix + "plus.png"), designSize);
  }

  public static Sprite SearchSprite(float designSize)
  {
    return _search ??= createSprite(EmbeddedResources.ReadBytes(_resourcePrefix + "search.png"), designSize);
  }

  public static Sprite TerminalSprite(float designSize)
  {
    return _terminal ??= createSprite(EmbeddedResources.ReadBytes(_resourcePrefix + "terminal.png"), designSize);
  }

  public static Sprite ExternalLinkSprite(float designSize)
  {
    return _externalLink ??= createSprite(
      EmbeddedResources.ReadBytes(_resourcePrefix + "external-link.png"), designSize);
  }

  private static Sprite createSprite(byte[] png, float designSize)
  {
    var pixels = decodeRgba(png, out var width, out var height);
    var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
    texture.SetPixels32(pixels);
    texture.Apply(false, true);
    texture.name = "TEWR_Icon";
    return Sprite.Create(
      texture,
      new Rect(0, 0, width, height),
      new Vector2(0.5f, 0.5f),
      height / designSize);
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
}
