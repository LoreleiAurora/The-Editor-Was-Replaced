using System;
using System.IO;

namespace TheEditorWasReplaced.Shared;

internal static class SavePaths
{
  public static string SaveDirectory()
  {
    string savePath = Saver.GetPathOfSaveDirectory(OptionHolder.GetString("activeSave", "Save0"));
    return Directory.Exists(savePath) ? savePath : null;
  }

  public static string RelativePath(string basePath, string fullPath)
  {
    return Path.GetFullPath(fullPath).Substring(Path.GetFullPath(basePath).Length)
      .Replace('\\', '/').TrimStart('/');
  }

  public static string RelativePathOrNull(string basePath, string fullPath)
  {
    string basePathFull = Path.GetFullPath(basePath);
    string full = Path.GetFullPath(fullPath);
    return full.StartsWith(basePathFull) ? RelativePath(basePathFull, full) : null;
  }

  public static string DottedName(string relativePath)
  {
    string name = relativePath.EndsWith(".py", StringComparison.OrdinalIgnoreCase)
      ? relativePath.Substring(0, relativePath.Length - ".py".Length)
      : relativePath;
    return name.Replace('\\', '.').Replace('/', '.');
  }
}
