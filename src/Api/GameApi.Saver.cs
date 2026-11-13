using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

namespace TheEditorWasReplaced.Api;

internal static partial class GameApi
{
  private static Type _saver;

  private static Type _pendingCodeChange;

  private static FieldInfo _watcher;

  private static FieldInfo _pendingCodeChanges;

  private static FieldInfo _pendingCodeChangesLock;

  private static MethodInfo _startFileWatcher;

  private static MethodInfo _onFileChanged;

  private static MethodInfo _applyCodeChanges;

  private static MethodInfo _writeSaveGame;

  private static MethodInfo _getCurrentSaveGameJson;

  private static MethodInfo _saverLoad;

  private static MethodInfo _writeCodeFiles;

  public static Type Saver => _saver ??= resolveType("Saver");

  public static Type PendingCodeChange => _pendingCodeChange ??=
    Saver?.GetNestedType("PendingCodeChange", BindingFlags.NonPublic);

  public static FieldInfo Watcher => _watcher ??= resolveField(Saver, "watcher");

  public static FieldInfo PendingCodeChanges => _pendingCodeChanges ??=
    resolveField(Saver, "pendingCodeChanges");

  public static FieldInfo PendingCodeChangesLock => _pendingCodeChangesLock ??=
    resolveField(Saver, "pendingCodeChangesLock");

  public static MethodInfo StartFileWatcher => _startFileWatcher ??= resolveMethod(Saver, "StartFileWatcher");

  public static MethodInfo OnFileChanged => _onFileChanged ??= resolveMethod(
    Saver, "OnFileChanged", typeof(object), typeof(FileSystemEventArgs));

  public static MethodInfo ApplyCodeChanges => _applyCodeChanges ??=
    resolveMethod(Saver, "ApplyCodeChanges", Workspace);

  public static MethodInfo WriteSaveGame => _writeSaveGame ??= resolveMethod(
    Saver, "WriteSaveGame", typeof(string), typeof(string));

  public static MethodInfo GetCurrentSaveGameJson => _getCurrentSaveGameJson ??=
    resolveMethod(Saver, "GetCurrentSaveGameJson");

  public static MethodInfo SaverLoad => _saverLoad ??= resolveMethod(Saver, "Load", typeof(MainSim));

  public static MethodInfo WriteCodeFiles => _writeCodeFiles ??= resolveMethod(
    Saver, "WriteCodeFiles", typeof(Dictionary<string, string>), typeof(string), typeof(string));
}
