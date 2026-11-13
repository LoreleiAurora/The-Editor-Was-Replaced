using System.IO;
using TheEditorWasReplaced.Core;
using TheEditorWasReplaced.Shared;
using UnityEngine;

namespace TheEditorWasReplaced.CodeFiles;

internal static class WorkspaceFiles
{
  internal static void OpenExternalFiles(Workspace workspace)
  {
    if (workspace == null)
      return;
    string savePath = SavePaths.SaveDirectory();
    if (savePath == null)
      return;

    string basePath = Path.GetFullPath(savePath);
    foreach (string file in Directory.GetFiles(savePath, "*.py", SearchOption.AllDirectories))
    {
      if (Path.GetExtension(file) != ".py" || Path.GetFileName(file) == "__builtins__.py")
        continue;
      string relative = SavePaths.RelativePath(basePath, file);
      string name = relative.Contains("/")
        ? SavePaths.DottedName(relative)
        : Path.GetFileNameWithoutExtension(file);
      workspace.OpenCodeWindow(name, File.ReadAllText(file).Replace("\r", ""), Vector2.zero);
      Plugin.Logger.LogInfo($"Loaded code file '{name}'.");
    }
  }
}
