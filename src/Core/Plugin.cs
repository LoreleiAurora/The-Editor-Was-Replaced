using System;
using System.Reflection;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using TheEditorWasReplaced.Api;
using TheEditorWasReplaced.CodeFiles;
using TheEditorWasReplaced.Options;
using TheEditorWasReplaced.Output;
using TheEditorWasReplaced.Sidebar;
using TheEditorWasReplaced.Windows;
using UnityEngine;

namespace TheEditorWasReplaced.Core;

[BepInPlugin(PluginInfo.Guid, PluginInfo.Name, PluginInfo.Version)]
public class Plugin : BaseUnityPlugin
{
  internal static new ManualLogSource Logger;

  internal static Harmony HarmonyInstance;

  private bool _patchesApplied;

  private bool _patchTimeoutWarned;

  private void Awake()
  {
    Logger = base.Logger;
    Logger.LogInfo($"Plugin {PluginInfo.Guid} is loaded!");

    HarmonyInstance = new Harmony(PluginInfo.Guid);

    try
    {
      if (!GameApi.Ready)
      {
        Assembly.Load("Core");
      }
    }
    catch (Exception exception)
    {
      Logger.LogDebug($"Early Core.dll load failed: {exception.Message}");
    }
    if (Patcher.TryApply(HarmonyInstance))
    {
      _patchesApplied = true;
    }
  }

  private static int _updateErrors;

  private void Update()
  {
    // an exception here starved the file pipeline once and a following
    // save deleted files whose windows were never created: per-frame
    // work must survive any mod bug
    try
    {
      SidebarPanel.Tick();
      OutputBar.Tick();
      EditorWindows.Tick();
      ExternalFileChanges.ProcessDeleted();
      if (ModConfig.IsFocusSearchPressed())
        SidebarSearch.FocusSearch();
      if (ModConfig.IsToggleOutputBarPressed())
        OutputBar.Toggle();
    }
    catch (Exception e)
    {
      if (_updateErrors++ < 5)
        Logger.LogError($"Per-frame update failed: {e}");
    }

    if (_patchesApplied)
      return;
    if (Patcher.TryApply(HarmonyInstance))
    {
      _patchesApplied = true;
      return;
    }
    if (!_patchTimeoutWarned && Time.realtimeSinceStartup > 30f)
    {
      _patchTimeoutWarned = true;
      Logger.LogWarning("Game types were not found within 30s; window capture is inactive this session.");
    }
  }
}
