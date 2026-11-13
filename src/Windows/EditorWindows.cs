using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TheEditorWasReplaced.Api;
using TheEditorWasReplaced.Core;
using TheEditorWasReplaced.Options;
using UnityEngine;

namespace TheEditorWasReplaced.Windows;

internal static class EditorWindows
{
  private static readonly Dictionary<string, TrackedWindow> _windows = new(StringComparer.OrdinalIgnoreCase);

  private static object _workspace;

  private static bool _optionsSubscribed;

  private static readonly Dictionary<string, bool> _savedShown = new(StringComparer.OrdinalIgnoreCase);

  private static readonly HashSet<string> _executing = new(StringComparer.OrdinalIgnoreCase);

  private static readonly List<string> _sortedKeys = new();

  private static bool _keysDirty = true;

  internal static object CurrentWorkspace => _workspace;

  internal static void Init()
  {
    if (_optionsSubscribed)
      return;
    _optionsSubscribed = true;
    OptionHolder.OnOptionChanged += onOptionChanged;
  }

  public static void OnCodeWindowOpened(object workspace, string fileName)
  {
    if (workspace == null || fileName == null)
    {
      Plugin.Logger.LogWarning($"OnCodeWindowOpened skipped (workspace={workspace != null}, fileName={fileName}).");
      return;
    }

    if (findCodeWindow(workspace, fileName) == null)
    {
      Plugin.Logger.LogWarning($"OnCodeWindowOpened: no CodeWindow registered for '{fileName}'.");
      return;
    }

    if (!ReferenceEquals(_workspace, workspace))
      resetForNewWorkspace(workspace);
    registerUntracked(workspace);
  }

  public static void OnWindowRemoved(object window)
  {
    if (window is not Component component)
      return;
    pruneDestroyed();
    var entry = findByGameObject(component.gameObject);
    if (entry != null)
    {
      _windows.Remove(entry.Key);
      _keysDirty = true;
      Plugin.Logger.LogInfo($"Untracked code window '{entry.Key}'.");
    }
  }

  public static void OnWindowRenamed(object window, string newWindowName)
  {
    if (window is not Component component || newWindowName == null)
      return;
    pruneDestroyed();
    var entry = findByGameObject(component.gameObject);
    if (entry != null)
    {
      _windows.Remove(entry.Key);
      entry.Key = newWindowName;
      _windows[newWindowName] = entry;
      _keysDirty = true;
      Plugin.Logger.LogInfo($"Renamed tracked window to '{newWindowName}'.");
    }
  }

  public static bool TryHide(string key)
  {
    return setActive(key, false);
  }

  public static bool TryToggle(string key)
  {
    pruneDestroyed();
    return _windows.TryGetValue(key, out var entry) && setActive(key, !entry.Shown);
  }

  public static bool IsShown(string key)
  {
    return _windows.TryGetValue(key, out var entry) && entry.Shown;
  }

  internal static List<string> SortedKeys()
  {
    if (_keysDirty)
    {
      _sortedKeys.Clear();
      _sortedKeys.AddRange(_windows.Keys);
      _sortedKeys.Sort(StringComparer.Ordinal);
      _keysDirty = false;
    }
    return _sortedKeys;
  }

  public static bool IsExecuting(string key)
  {
    return _executing.Contains(key);
  }

  public static void ApplyShown(string key, bool shown)
  {
    if (_windows.TryGetValue(key, out var entry) && entry.Shown != shown)
      setShown(entry, shown);
  }

  public static void CloseAll()
  {
    pruneDestroyed();
    foreach (var entry in _windows.Values.ToList())
      setShown(entry, false);
  }

  public static IEnumerable<KeyValuePair<string, bool>> ShownSnapshot()
  {
    pruneDestroyed();
    return _windows.Values.Select(e => new KeyValuePair<string, bool>(e.Key, e.Shown));
  }

  internal static IEnumerable<TrackedWindow> TrackedSnapshot()
  {
    return _windows.Values;
  }

  internal static TrackedWindow FindTracked(string key)
  {
    return _windows.TryGetValue(key, out var entry) ? entry : null;
  }

  internal static void SetLoadedShown(Dictionary<string, bool> states)
  {
    _savedShown.Clear();
    if (states == null)
      return;
    foreach (var pair in states)
      _savedShown[pair.Key] = pair.Value;
  }

  internal static bool? SavedShownFor(string key)
  {
    return _savedShown.TryGetValue(key, out var shown) ? shown : null;
  }

  public static void Tick()
  {
    if (_windows.Count == 0)
      return;
    pruneDestroyed();
    refreshExecuting();
    WindowTitleUi.Tick(_windows.Values);
  }

  private static void refreshExecuting()
  {
    _executing.Clear();
    // one cheap game-side check: no window can be executing while the sim is idle
    var sim = MainSim.Inst;
    if (sim == null || !sim.IsExecuting() || GameApi.IsExecuting == null)
      return;
    foreach (var entry in _windows.Values)
      if (GameApi.IsExecuting.GetValue(entry.CodeWindow) is true)
        _executing.Add(entry.Key);
  }

  public static void ApplyHideDefault()
  {
    pruneDestroyed();
    bool show = !ModConfig.HideDefaultFileWindows;
    foreach (var entry in _windows.Values)
      if (entry.Go.activeSelf != show)
        setShown(entry, show);
  }

  private static void onOptionChanged(string option)
  {
    if (option == ModOptions.HideDefaultFileWindows)
      ApplyHideDefault();
  }

  private static bool setActive(string key, bool shown)
  {
    pruneDestroyed();
    if (!_windows.TryGetValue(key, out var entry))
      return false;
    setShown(entry, shown);
    return true;
  }

  private static void setShown(TrackedWindow entry, bool shown)
  {
    entry.Go.SetActive(shown);
    entry.Shown = shown;
    if (!shown)
      Plugin.Logger.LogDebug($"Hid code window '{entry.Key}'.");
  }

  private static Component findCodeWindow(object workspace, string fileName)
  {
    if (GameApi.CodeWindows?.GetValue(workspace) is not IDictionary dict || !dict.Contains(fileName))
      return null;
    return dict[fileName] as Component;
  }

  internal static string GetFileName(Component codeWindow)
  {
    return GameApi.FileName?.GetValue(codeWindow) as string;
  }

  private static TrackedWindow findByGameObject(GameObject go)
  {
    foreach (var entry in _windows.Values)
      if (entry.Go == go)
        return entry;

    return null;
  }

  private static void pruneDestroyed()
  {
    List<string> dead = null;
    foreach (var entry in _windows.Values)
      if (entry.Go == null)
        (dead ??= new List<string>()).Add(entry.Key);

    if (dead != null)
    {
      foreach (string key in dead)
        _windows.Remove(key);
      _keysDirty = true;
    }
  }

  private static void resetForNewWorkspace(object workspace)
  {
    _workspace = workspace;
    _windows.Clear();
    _keysDirty = true;
    WindowTitleUi.Reset();
    Plugin.Logger.LogInfo("New workspace detected; window registry reset.");
  }

  private static void registerUntracked(object workspace)
  {
    if (GameApi.CodeWindows?.GetValue(workspace) is not IDictionary dict)
      return;
    foreach (DictionaryEntry entry in dict)
    {
      if (entry.Value is not Component codeWindow || codeWindow.gameObject == null)
        continue;
      string key = GetFileName(codeWindow) ?? entry.Key as string;
      if (key == null || _windows.ContainsKey(key))
        continue;
      _windows[key] = new TrackedWindow
      {
        Key = key,
        Go = codeWindow.gameObject,
        CodeWindow = codeWindow,
        Shown = codeWindow.gameObject.activeSelf
      };
      WindowChrome.Apply(_windows[key]);
      bool target = SavedShownFor(key) ?? !ModConfig.HideDefaultFileWindows;
      if (codeWindow.gameObject.activeSelf != target)
        setShown(_windows[key], target);
      _keysDirty = true;
      Plugin.Logger.LogInfo($"Tracking code window '{key}'.");
    }
  }
}
