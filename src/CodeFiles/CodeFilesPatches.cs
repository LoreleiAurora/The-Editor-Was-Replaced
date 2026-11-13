using System.Collections.Generic;
using System.IO;
using TheEditorWasReplaced.Core;
using TheEditorWasReplaced.Shared;
using TheEditorWasReplaced.Sidebar;

namespace TheEditorWasReplaced.CodeFiles;

internal static class CodeFilesPatches
{
  public static void LoadPostfix(MainSim mainSim)
  {
    WorkspaceFiles.OpenExternalFiles(mainSim.workspace);
    StatePersistence.ApplyLoadedState();
  }

  public static void WriteCodeFilesPostfix(Dictionary<string, string> code, string savePath)
  {
    string basePath = Path.GetFullPath(savePath);

    foreach (string key in code.Keys)
    {
      if (!key.Contains("."))
        continue;
      string flat = Path.Combine(savePath, key + ".py");
      if (!File.Exists(flat))
        continue;
      string target = Path.Combine(savePath, key.Replace('.', '/') + ".py");
      Directory.CreateDirectory(Path.GetDirectoryName(target));
      if (File.Exists(target))
        File.Delete(target);
      File.Move(flat, target);
      Plugin.Logger.LogDebug($"Moved '{key}.py' into subdirectory.");
    }

    foreach (string file in Directory.GetFiles(savePath, "*.py", SearchOption.AllDirectories))
    {
      string relative = SavePaths.RelativePath(basePath, file);
      if (Path.GetExtension(file) != ".py" || !relative.Contains("/") ||
          Path.GetFileName(file) == "__builtins__.py")
        continue;
      if (code.ContainsKey(SavePaths.DottedName(relative)))
        continue;
      File.Delete(file);
      Plugin.Logger.LogInfo($"Deleted stale subdirectory code file '{relative}'.");
    }
  }
}
