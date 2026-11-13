using System;
using System.Collections;
using System.IO;
using TheEditorWasReplaced.Api;
using TheEditorWasReplaced.Core;
using TheEditorWasReplaced.Shared;

namespace TheEditorWasReplaced.CodeFiles;

internal static class WatcherPatches
{
  public static void StartFileWatcherPostfix()
  {
    if (GameApi.Watcher?.GetValue(null) is not FileSystemWatcher watcher)
      return;
    watcher.IncludeSubdirectories = true;
    watcher.Deleted -= ExternalFileChanges.OnWatcherDeleted;
    watcher.Deleted += ExternalFileChanges.OnWatcherDeleted;
    Plugin.Logger.LogDebug("File watcher made recursive and delete-aware.");
  }

  public static void OnFileChangedPostfix(object sender, FileSystemEventArgs e)
  {
    if (string.IsNullOrEmpty(e.Name) || Path.GetExtension(e.Name) != ".py")
      return;

    string dotted = SavePaths.DottedName(e.Name);
    if (dotted.Contains("."))
    {
      var changeType = GameApi.PendingCodeChange;
      if (GameApi.PendingCodeChanges?.GetValue(null) is IDictionary pending && changeType != null)
      {
        var entry = Activator.CreateInstance(changeType, dotted, e.FullPath, DateTime.UtcNow);
        lock (GameApi.PendingCodeChangesLock.GetValue(null))
        {
          pending[dotted] = entry;
        }
      }
    }

    if (e.ChangeType == WatcherChangeTypes.Created)
      ExternalFileChanges.CreatedFile(dotted, e.FullPath);
    else if (e is RenamedEventArgs renamed)
    {
      // vanilla routes renames through OnFileChanged; the old path is gone, so
      // queue it as a deletion
      ExternalFileChanges.DeletedFile(renamed.OldFullPath);
    }
  }

  public static void ApplyCodeChangesPostfix(Workspace workspace)
  {
    ExternalFileChanges.Tick(workspace);
  }
}
