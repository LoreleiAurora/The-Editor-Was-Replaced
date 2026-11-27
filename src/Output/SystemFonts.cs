using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using TheEditorWasReplaced.Core;
using TheEditorWasReplaced.Shared;
using UnityEngine;

namespace TheEditorWasReplaced.Output;

// Discovers installed monospaced fonts by parsing sfnt headers (the 'post'
// table's isFixedPitch flag, family names from the 'name' table), and hands
// out file paths for bundled + system fonts so TMP can build font assets
// directly. The OS-font-name API (Font.CreateDynamicFontFromOSFont) proved
// unreliable in this game build - it failed for every macOS system mono.
internal static class SystemFonts
{
  private static readonly BundledFont[] _bundled =
  {
    new BundledFont("JetBrains Mono", "JetBrainsMonoNL-Regular.ttf"),
    new BundledFont("Cascadia Mono", "CascadiaMono-Regular.ttf"),
    new BundledFont("IBM Plex Mono", "IBMPlexMono-Regular.ttf"),
  };

  private class BundledFont
  {
    public readonly string Name;

    public readonly string Resource;

    public BundledFont(string name, string resource)
    {
      Name = name;
      Resource = resource;
    }
  }

  private class FontFile
  {
    public readonly string Path;

    public readonly int Face;

    public FontFile(string path, int face)
    {
      Path = path;
      Face = face;
    }
  }

  private static Dictionary<string, FontFile> _system;

  private static bool _scanFailed;

  // installed system monospaced fonts, sorted, minus any excluded names
  public static List<string> MonospacedNames(ICollection<string> exclude)
  {
    Scan();
    var names = new List<string>();
    if (_system == null)
      return names;
    var excluded = new HashSet<string>(exclude ?? Array.Empty<string>(), StringComparer.OrdinalIgnoreCase);
    foreach (string name in _system.Keys)
      if (!excluded.Contains(name))
        names.Add(name);
    names.Sort(StringComparer.OrdinalIgnoreCase);
    return names;
  }

  // resolves a font option to a font file TMP can load; bundled fonts are
  // extracted to the persistent folder once, system fonts come from the scan
  public static bool TryGetFontFile(string name, out string path, out int faceIndex)
  {
    foreach (BundledFont bundled in _bundled)
    {
      if (bundled.Name == name)
      {
        path = BundledPath(bundled.Resource);
        faceIndex = 0;
        return path != null;
      }
    }
    Scan();
    if (_system != null && _system.TryGetValue(name, out FontFile entry))
    {
      path = entry.Path;
      faceIndex = entry.Face;
      return true;
    }
    path = null;
    faceIndex = 0;
    return false;
  }

  private static string BundledPath(string resource)
  {
    try
    {
      string dir = Path.Combine(Helper.persistentDataPath, "TheEditorWasReplaced", "fonts");
      Directory.CreateDirectory(dir);
      string path = Path.Combine(dir, resource);
      if (!File.Exists(path))
        File.WriteAllBytes(path, EmbeddedResources.ReadBytes("TheEditorWasReplaced.assets.fonts." + resource));
      return path;
    }
    catch (Exception e)
    {
      Plugin.Logger.LogWarning($"Could not extract bundled font '{resource}': {e.Message}");
      return null;
    }
  }

  private static void Scan()
  {
    if (_system != null || _scanFailed)
      return;
    _system = new Dictionary<string, FontFile>(StringComparer.OrdinalIgnoreCase);
    try
    {
      foreach (string dir in FontDirectories())
        EnumerateDirectory(dir, 0);
      string count = _system.Count.ToString();
      Plugin.Logger.LogInfo($"SystemFonts: found {count} installed monospaced fonts.");
    }
    catch (Exception e)
    {
      _scanFailed = true;
      Plugin.Logger.LogWarning($"System font scan failed: {e.Message}");
    }
  }

  private static IEnumerable<string> FontDirectories()
  {
    var platform = Application.platform;
    if (platform == RuntimePlatform.OSXPlayer || platform == RuntimePlatform.OSXEditor)
    {
      yield return "/System/Library/Fonts";
      yield return "/Library/Fonts";
      yield return Environment.GetFolderPath(Environment.SpecialFolder.UserProfile) + "/Library/Fonts";
    }
    else if (platform == RuntimePlatform.WindowsPlayer || platform == RuntimePlatform.WindowsEditor)
    {
      string windir = Environment.GetEnvironmentVariable("windir") ?? "C:\\Windows";
      yield return Path.Combine(windir, "Fonts");
    }
  }

  // a couple of levels deep is enough: macOS nests its extras in
  // Fonts/Supplemental, Windows keeps its Fonts folder flat
  private static void EnumerateDirectory(string directory, int depth)
  {
    try
    {
      foreach (string file in Directory.GetFiles(directory))
        if (IsFontFile(file))
          ParseFontFile(file);
      if (depth >= 2)
        return;
      foreach (string sub in Directory.GetDirectories(directory))
        EnumerateDirectory(sub, depth + 1);
    }
    catch (Exception)
    {
      // unreadable or missing directories are fine to skip
    }
  }

  private static bool IsFontFile(string path)
  {
    string extension = Path.GetExtension(path);
    return extension is ".ttf" or ".otf" or ".ttc";
  }

  private static void ParseFontFile(string path)
  {
    try
    {
      using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
      byte[] header = Read(stream, 0, 12);
      if (TagIs(header, 0, "ttcf"))
      {
        int faces = (int)BigEndianUInt32(header, 8);
        if (faces <= 0 || faces > 64)
          return;
        byte[] offsets = Read(stream, 12, 4 * faces);
        for (int face = 0; face < faces; face++)
          ParseSfntFace(stream, path, (long)BigEndianUInt32(offsets, 4 * face), face);
      }
      else
      {
        ParseSfntFace(stream, path, 0, 0);
      }
    }
    catch (Exception)
    {
      // broken or exotic font files are fine to skip
    }
  }

  // one face of an sfnt file: version 1.0 ('true') or CFF ('OTTO'); table
  // offsets are file-absolute, which also holds for faces inside a .ttc
  private static void ParseSfntFace(FileStream stream, string path, long baseOffset, int faceIndex)
  {
    byte[] header = Read(stream, baseOffset, 12);
    uint version = BigEndianUInt32(header, 0);
    if (version != 0x00010000 && version != 0x4F54544F && !TagIs(header, 0, "true"))
      return;
    int numTables = BigEndianUInt16(header, 4);
    if (numTables <= 0 || numTables > 512)
      return;
    byte[] records = Read(stream, baseOffset + 12, 16 * numTables);
    long postOffset = -1;
    long nameOffset = -1;
    int nameLength = 0;
    for (int i = 0; i < numTables; i++)
    {
      int record = i * 16;
      long offset = (long)BigEndianUInt32(records, record + 8);
      long length = (long)BigEndianUInt32(records, record + 12);
      if (TagIs(records, record, "post") && length >= 16)
        postOffset = offset;
      else if (TagIs(records, record, "name") && length > 0)
      {
        nameOffset = offset;
        nameLength = (int)Math.Min(length, 1 << 16);
      }
    }
    if (postOffset < 0 || nameOffset < 0)
      return;
    // post header: version, italicAngle, underlinePosition, thickness,
    // isFixedPitch - anything non-zero marks a monospaced face
    byte[] post = Read(stream, postOffset, 16);
    if (BigEndianUInt32(post, 12) == 0)
      return;
    byte[] name = Read(stream, nameOffset, nameLength);
    string family = ReadFamilyName(name) ?? Path.GetFileNameWithoutExtension(path);
    family = family.Trim();
    if (family.Length == 0)
      return;
    // first face wins: regular faces usually come before their styles
    if (!_system.ContainsKey(family))
      _system[family] = new FontFile(path, faceIndex);
  }

  // family names come from the 'name' table (nameID 1); Windows Unicode
  // entries are UTF-16BE, legacy Macintosh entries are mostly ASCII
  private static string ReadFamilyName(byte[] table)
  {
    int count = BigEndianUInt16(table, 2);
    int stringOffset = BigEndianUInt16(table, 4);
    string best = null;
    int bestScore = 0;
    for (int i = 0; i < count; i++)
    {
      int record = 6 + i * 12;
      if (record + 12 > table.Length)
        break;
      int nameId = BigEndianUInt16(table, record + 6);
      if (nameId != 1)
        continue;
      int length = BigEndianUInt16(table, record + 8);
      int offset = BigEndianUInt16(table, record + 10);
      int platformId = BigEndianUInt16(table, record);
      int encodingId = BigEndianUInt16(table, record + 2);
      int score = platformId == 3 && encodingId == 1 ? 3 : platformId == 1 ? 1 : 0;
      if (score <= bestScore || stringOffset + offset + length > table.Length)
        continue;
      string decoded = platformId == 3
        ? Encoding.BigEndianUnicode.GetString(table, stringOffset + offset, length)
        : Encoding.ASCII.GetString(table, stringOffset + offset, length);
      decoded = decoded.Trim();
      if (decoded.Length == 0)
        continue;
      best = decoded;
      bestScore = score;
    }
    return best;
  }

  private static byte[] Read(FileStream stream, long offset, int count)
  {
    var buffer = new byte[count];
    stream.Position = offset;
    int read = 0;
    while (read < count)
    {
      int chunk = stream.Read(buffer, read, count - read);
      if (chunk <= 0)
        throw new EndOfStreamException();
      read += chunk;
    }
    return buffer;
  }

  private static uint BigEndianUInt32(byte[] data, int offset)
  {
    return ((uint)data[offset] << 24) | ((uint)data[offset + 1] << 16) |
           ((uint)data[offset + 2] << 8) | data[offset + 3];
  }

  private static int BigEndianUInt16(byte[] data, int offset)
  {
    return (data[offset] << 8) | data[offset + 1];
  }

  private static bool TagIs(byte[] data, int offset, string tag)
  {
    for (int i = 0; i < 4; i++)
      if (data[offset + i] != tag[i])
        return false;
    return true;
  }
}
