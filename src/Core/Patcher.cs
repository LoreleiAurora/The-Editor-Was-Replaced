using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using TheEditorWasReplaced.Api;
using TheEditorWasReplaced.CodeFiles;
using TheEditorWasReplaced.Docs;
using TheEditorWasReplaced.Editor;
using TheEditorWasReplaced.Options;
using TheEditorWasReplaced.Output;
using TheEditorWasReplaced.Sidebar;
using TheEditorWasReplaced.Windows;

namespace TheEditorWasReplaced.Core;

internal static class Patcher
{
  private static bool _applied;

  public static bool TryApply(Harmony harmony)
  {
    if (_applied)
      return true;
    if (!GameApi.Ready)
      return false;

    Plugin.Logger.LogInfo(
      $"Resolved game types: Workspace={GameApi.Workspace.AssemblyQualifiedName} | " +
      $"CodeWindow={GameApi.CodeWindow.AssemblyQualifiedName} | " +
      $"Window={GameApi.Window.AssemblyQualifiedName}");

    GameOptions.Init();
    EditorWindows.Init();
    CodeIndentPatches.Init();
    Editor.EditorFont.Init();

    patch(harmony, GameApi.OpenCodeWindow, nameof(WindowCapturePatches.OpenCodeWindowPostfix));
    patch(harmony, GameApi.RemoveWindow, nameof(WindowCapturePatches.RemoveWindowPostfix));
    patch(harmony, GameApi.RenameWindow, nameof(WindowCapturePatches.RenameWindowPostfix));
    patch(harmony, GameApi.GetOpenWindowByScreenPos, nameof(WindowCapturePatches.GetOpenWindowPostfix));
    patch(harmony, GameApi.GetWorldWordRect, nameof(WindowCapturePatches.GetWorldWordRectPrefix), typeof(WindowCapturePatches), prefix: true);
    patch(harmony, GameApi.GetWorldLineRect, nameof(WindowCapturePatches.GetWorldLineRectPrefix), typeof(WindowCapturePatches), prefix: true);
    patch(harmony, GameApi.LoadDoc, nameof(DocsPatches.LoadDocPostfix), typeof(DocsPatches));
    patch(harmony, GameApi.OpenAndGoTo, nameof(OutputPatches.OpenAndGoToPrefix), typeof(OutputPatches), prefix: true);
    patch(harmony, GameApi.DocsWindowLoadDoc, nameof(OutputPatches.LoadDocPrefix), typeof(OutputPatches), prefix: true);
    patch(harmony, GameApi.OnCodeInserted, nameof(CodeIndentPatches.OnCodeInsertedPrefix), typeof(CodeIndentPatches), prefix: true);
    patch(harmony, GameApi.UpdateTokens, nameof(CodeIndentPatches.UpdateTokensPrefix), typeof(CodeIndentPatches), prefix: true);
    patch(harmony, GameApi.Tokenize, nameof(ImportPatches.TokenizePostfix), typeof(ImportPatches));
    patch(harmony, GameApi.GetWordList, nameof(ImportPatches.GetWordListPrefix),
      typeof(ImportPatches), prefix: true);
    patch(harmony, GameApi.IsImportStatement, nameof(ImportPatches.IsImportStatementPrefix),
      typeof(ImportPatches), prefix: true);
    patch(harmony, GameApi.ImportVar, nameof(ImportPatches.ImportVarPostfix), typeof(ImportPatches));
    patch(harmony, GameApi.Scroll, nameof(ScrollPatches.ScrollPrefix), typeof(ScrollPatches), prefix: true);
    patch(harmony, GameApi.MenuOpen, nameof(GameInputPatches.OpenPrefix), typeof(GameInputPatches), prefix: true);
    patch(harmony, GameApi.StartFileWatcher, nameof(WatcherPatches.StartFileWatcherPostfix), typeof(WatcherPatches));
    patch(harmony, GameApi.OnFileChanged, nameof(WatcherPatches.OnFileChangedPostfix), typeof(WatcherPatches));
    patch(harmony, GameApi.ApplyCodeChanges, nameof(WatcherPatches.ApplyCodeChangesPostfix), typeof(WatcherPatches));
    patch(harmony, GameApi.GetAllOptions, nameof(OptionsPatches.GetAllOptionsPostfix), typeof(OptionsPatches));
    patch(harmony, GameApi.LoadOptions, nameof(OptionsPatches.LoadOptionsPostfix), typeof(OptionsPatches));
    patch(harmony, GameApi.LoggerWriteLog, nameof(LoggerPatches.WriteLogPostfix), typeof(LoggerPatches));
    patch(harmony, GameApi.LoggerClear, nameof(LoggerPatches.ClearPrefix), typeof(LoggerPatches), prefix: true);
    patch(harmony, GameApi.MainSimStartExecution, nameof(LoggerPatches.StartExecutionPrefix),
      typeof(LoggerPatches), prefix: true);
    patch(harmony, GameApi.MainSimStartExecution, nameof(LoggerPatches.StartExecutionPostfix), typeof(LoggerPatches));
    patch(harmony, GameApi.UiSimStartExecution, nameof(LoggerPatches.StartExecutionPrefix),
      typeof(LoggerPatches), prefix: true);
    patch(harmony, GameApi.UiSimStartExecution, nameof(LoggerPatches.StartExecutionPostfix), typeof(LoggerPatches));
    patch(harmony, GameApi.WriteSaveGame, nameof(StatePersistence.WriteSaveGamePrefix), typeof(StatePersistence), prefix: true);
    patch(harmony, GameApi.SaverLoad, nameof(CodeFilesPatches.LoadPostfix), typeof(CodeFilesPatches));
    patch(harmony, GameApi.WriteCodeFiles, nameof(CodeFilesPatches.WriteCodeFilesPostfix), typeof(CodeFilesPatches));

    _applied = true;
    string patched = string.Join(", ", harmony.GetPatchedMethods().Select(m => $"{m.DeclaringType?.Name}.{m.Name}"));
    Plugin.Logger.LogInfo($"All window capture patches applied. Patched methods: [{patched}]");
    return true;
  }

  private static void patch(Harmony harmony, MethodInfo target, string patchMethodName,
    Type patchOwner = null, bool prefix = false)
  {
    if (target == null)
      return;
    try
    {
      var owner = patchOwner ?? typeof(WindowCapturePatches);
      var patch = new HarmonyMethod(owner.GetMethod(
        patchMethodName,
        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static));
      harmony.Patch(target, prefix ? patch : null, prefix ? null : patch);
      Plugin.Logger.LogDebug($"Patched {target.DeclaringType?.Name}.{target.Name} <- {patchMethodName}.");
    }
    catch (Exception exception)
    {
      Plugin.Logger.LogWarning($"Failed to patch {target.DeclaringType?.Name}.{target.Name}: {exception.Message}");
    }
  }
}
