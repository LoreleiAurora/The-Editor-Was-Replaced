using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using TheEditorWasReplaced.Core;
using TheEditorWasReplaced.Shared;
using TheEditorWasReplaced.Windows;

namespace TheEditorWasReplaced.CodeFiles;

internal static class ExternalFileChanges
{
  // watcher threads enqueue, main thread drains; Unity API calls only on main
  private static readonly Dictionary<string, string> _pendingCreated =
    new(StringComparer.OrdinalIgnoreCase);

  private static readonly ConcurrentQueue<string> _deleted = new();

  private static object _currentWorkspace;

  internal static void CreatedFile(string dottedName, string fullPath)
  {
    _pendingCreated[dottedName] = fullPath;
  }

  internal static void OnWatcherDeleted(object sender, FileSystemEventArgs e)
  {
    if (string.IsNullOrEmpty(e.Name) || Path.GetExtension(e.Name) != ".py")
      return;
    _deleted.Enqueue(e.FullPath);
  }

  internal static void DeletedFile(string fullPath)
  {
    _deleted.Enqueue(fullPath);
  }

  internal static void Tick(Workspace workspace)
  {
    if (!ReferenceEquals(_currentWorkspace, workspace))
    {
      _currentWorkspace = workspace;
      reset();
    }
    if (_pendingCreated.Count == 0 || workspace == null)
      return;
    foreach (var entry in _pendingCreated)
    {
      string name = entry.Key;
      if (workspace.IsWindowOpen(name, ignoreCase: true))
        continue;
      if (!File.Exists(entry.Value))
        continue;
      workspace.OpenCodeWindow(name, File.ReadAllText(entry.Value).Replace("\r", ""), UnityEngine.Vector2.zero);
      Plugin.Logger.LogInfo($"Watcher: opened new code file '{name}'.");
    }
    _pendingCreated.Clear();
  }

  internal static void ProcessDeleted()
  {
    if (_deleted.IsEmpty || Saver.IsSaving)
      return;
    var workspace = EditorWindows.CurrentWorkspace as Workspace;
    string savePath = SavePaths.SaveDirectory();
    while (_deleted.TryDequeue(out var path))
    {
      if (File.Exists(path))
        continue;
      string name = SavePaths.DottedName(Path.GetFileName(path));
      if (savePath != null)
      {
        string relative = SavePaths.RelativePathOrNull(savePath, path);
        if (relative != null)
          name = SavePaths.DottedName(relative);
      }
      // the mod's own save moves dotted files flat->subdir, which the
      // watcher reports as renames: the event's old path is gone but the
      // file still exists under its canonical name. Only close the window
      // when the canonical file is gone too.
      if (savePath != null && File.Exists(Path.Combine(savePath, name.Replace('.', '/') + ".py")))
        continue;
      if (workspace == null)
        continue;
      if (!workspace.codeWindows.TryGetValue(name, out var codeWindow))
        continue;
      codeWindow.GetComponent<Window>().Close();
      Plugin.Logger.LogInfo($"Watcher: closed window '{name}' (file deleted).");
    }
  }

  private static void reset()
  {
    _pendingCreated.Clear();
    while (_deleted.TryDequeue(out _))
    {
    }
  }
}
