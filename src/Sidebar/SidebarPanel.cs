using System;
using System.Collections.Generic;
using System.Text;
using TheEditorWasReplaced.Api;
using TheEditorWasReplaced.CodeFiles;
using TheEditorWasReplaced.Core;
using TheEditorWasReplaced.Options;
using TheEditorWasReplaced.Shared;
using TheEditorWasReplaced.Windows;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TheEditorWasReplaced.Sidebar;

internal static class SidebarPanel
{
  private const string _panelName = "TEWR_Sidebar";

  internal const float DefaultWidth = 400f;

  // the six top buttons already pack the row at the default width
  internal const float MinWidth = 400f;

  internal const float MaxWidth = 1200f;

  private const float _handleThickness = 12f;

  internal const float HudInset = 105f;

  internal const float Margin = 18.6f;

  internal const float SearchHeight = 60f;

  internal const float ButtonRowGap = 9f;

  private const float _scrollbarWidth = 6f;

  internal const float ScrollbarGap = 6f;

  internal const float RowHeight = 48f;

  internal const float RowGap = 4f;

  internal static RectTransform _panel;

  internal static RectTransform _content;

  internal static RectTransform _viewportRect;

  internal static RectTransform _trackRect;

  private static Canvas _rootCanvas;

  private static bool _uiScaleSubscribed;

  private static object _workspace;

  private static bool _ensureFailed;

  private static readonly HashSet<string> _expandedDirs = new(StringComparer.Ordinal);

  private static readonly StringBuilder _signatureBuilder = new(2048);

  private static readonly List<SidebarTree.RowInfo> _visibleRows = new();

  private static long _signatureHash;

  private static int _signatureLength = -1;

  private static Vector2 _resizeStartPointer;

  private static float _resizeStartWidth;

  internal static RectTransform Panel => _panel;

  // current panel width in canvas design units; the default is also the minimum
  internal static float Width { get; private set; } = DefaultWidth;

  // Unity objects fake-null when destroyed, hence the double check
  internal static bool IsPointerOver =>
    _panel != null && _panel && RectTransformUtility.RectangleContainsScreenPoint(_panel, Input.mousePosition);

  internal static bool IsExpanded(string dir) => _expandedDirs.Contains(dir);

  internal static void ToggleExpanded(string dir)
  {
    if (!_expandedDirs.Remove(dir))
      _expandedDirs.Add(dir);
  }

  internal static IEnumerable<string> ExpandedDirsSnapshot() => _expandedDirs;

  internal static void SetExpandedDirs(IEnumerable<string> dirs)
  {
    _expandedDirs.Clear();
    foreach (string dir in dirs)
      _expandedDirs.Add(dir);
  }

  internal static void IndentChanged()
  {
    _signatureLength = -1;
  }

  internal static void SetWidth(float width)
  {
    if (_panel != null && _panel)
    {
      Width = Mathf.Clamp(width, MinWidth, effectiveMaxWidth());
      applyUiScale();
      SidebarTopButtons.Reflow();
      return;
    }
    // no panel yet (save load): remember what the save asked for; the
    // clamp happens once the canvas is known
    Width = float.IsNaN(width) || float.IsInfinity(width) ? DefaultWidth : width;
  }

  internal static void BeginResize(PointerEventData eventData)
  {
    if (_panel == null || !_panel)
      return;
    RectTransformUtility.ScreenPointToLocalPointInRectangle(
      _panel, eventData.position, eventData.pressEventCamera, out _resizeStartPointer);
    _resizeStartWidth = Width;
  }

  internal static void UpdateResize(PointerEventData eventData)
  {
    if (_panel == null || !_panel)
      return;
    if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
          _panel, eventData.position, eventData.pressEventCamera, out var pointer))
      return;
    SetWidth(_resizeStartWidth + (pointer.x - _resizeStartPointer.x));
  }

  internal static void Tick()
  {
    syncWorkspace();
    if (_panel == null || !_panel)
      return;
    updatePauseVisibility();
    syncWidthClamp();
    if (_content == null || !_content)
      return;
    if (signatureChanged())
      rebuildRows();
  }

  internal static void CollapseAllDirectories()
  {
    _expandedDirs.Clear();
  }

  internal static void ExpandAllDirectories()
  {
    _expandedDirs.Clear();
    var dirs = new List<string>();
    SidebarTree.CollectDirectories(SidebarTree.BuildTree(EditorWindows.SortedKeys()), dirs);
    foreach (string dir in dirs)
      _expandedDirs.Add(dir);
  }

  // expanded dirs are not cleared: the load restores them before the next tick
  private static void reset()
  {
    _panel = null;
    _content = null;
    _viewportRect = null;
    _trackRect = null;
    _rootCanvas = null;
    _signatureLength = -1;
    _resizeStartPointer = Vector2.zero;
    SidebarSearch.Reset();
    SidebarRows.Reset();
    SidebarTopButtons.Reset();
  }

  private static void syncWorkspace()
  {
    var workspace = EditorWindows.CurrentWorkspace;
    if (ReferenceEquals(_workspace, workspace))
      return;
    _workspace = workspace;
    _ensureFailed = false;
    reset();
    ensureForWorkspace();
  }

  private static void ensureForWorkspace()
  {
    if (_workspace is not Component workspaceComponent)
      return;
    var rootCanvas = workspaceComponent.GetComponentInParent<Canvas>();
    if (rootCanvas == null)
    {
      if (!_ensureFailed)
      {
        _ensureFailed = true;
        Plugin.Logger.LogWarning("No canvas found above the workspace; sidebar unavailable.");
      }
      return;
    }
    ensure(rootCanvas);
  }

  private static void ensure(Canvas rootCanvas)
  {
    if (_panel != null && _panel)
      return;
    _panel = new GameObject(_panelName, typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
    _panel.SetParent(rootCanvas.transform, false);
    _panel.anchorMin = Vector2.zero;
    _panel.anchorMax = Vector2.up;
    _panel.pivot = new Vector2(0f, 0.5f);
    _panel.offsetMin = Vector2.zero;
    _panel.offsetMax = new Vector2(Width, 0f);
    var image = _panel.GetComponent<Image>();
    image.color = new Color(0.09f, 0.10f, 0.12f, 0.95f);
    image.raycastTarget = true;

    var viewport = new GameObject("TEWR_Viewport", typeof(RectTransform), typeof(Image), typeof(Mask), typeof(ScrollRect)).GetComponent<RectTransform>();
    viewport.SetParent(_panel, false);
    viewport.anchorMin = Vector2.zero;
    viewport.anchorMax = Vector2.one;
    _viewportRect = viewport;
    viewport.offsetMin = new Vector2(0f, Margin);
    viewport.offsetMax = new Vector2(-Margin - _scrollbarWidth,
      -(HudInset + Margin + 2 * SearchHeight + 2 * ButtonRowGap));
    var mask = viewport.GetComponent<Mask>();
    mask.showMaskGraphic = false;
    var scroll = viewport.GetComponent<ScrollRect>();
    scroll.horizontal = false;
    scroll.vertical = true;
    scroll.movementType = ScrollRect.MovementType.Clamped;
    scroll.scrollSensitivity = 24f;
    scroll.verticalScrollbar = createScrollbar();
    scroll.verticalScrollbarSpacing = 4f;

    _content = new GameObject("TEWR_Content", typeof(RectTransform)).GetComponent<RectTransform>();
    _content.SetParent(viewport, false);
    _content.anchorMin = new Vector2(0f, 1f);
    _content.anchorMax = new Vector2(1f, 1f);
    _content.pivot = new Vector2(0.5f, 1f);
    _content.anchoredPosition = Vector2.zero;
    _content.sizeDelta = new Vector2(0f, 0f);
    scroll.content = _content;
    scroll.viewport = viewport;

    SidebarSearch.CreateSearchField();
    SidebarTopButtons.Create("TEWR_CreateFile", ModIcons.PlusSprite(28f), 4, createFile);
    SidebarTopButtons.Create("TEWR_ExpandAll", ModIcons.CaretDownSprite(28f), 3, ExpandAllDirectories);
    SidebarTopButtons.Create("TEWR_CollapseAll", ModIcons.CaretUpSprite(28f), 2, CollapseAllDirectories);
    SidebarTopButtons.Create("TEWR_CloseAll", ModIcons.XMarkSprite(28f), 1, EditorWindows.CloseAll);
    SidebarTopButtons.Create("TEWR_Refresh", ModIcons.RotateSprite(28f), 0, refresh);
    SidebarTopButtons.Create("TEWR_SearchToggle", ModIcons.SearchSprite(28f), 5, SidebarSearch.ToggleSearch);
    SidebarSearch.SetSearchVisible(SidebarSearch.SearchVisible);
    createHandle();
    _signatureLength = -1;
    Plugin.Logger.LogInfo($"Created {_panelName} ({Width:0} canvas units wide).");
    _rootCanvas = rootCanvas;
    applyUiScale();
    if (!_uiScaleSubscribed)
    {
      _uiScaleSubscribed = true;
      OptionHolder.OnOptionChanged += onOptionChanged;
    }
  }

  private static void onOptionChanged(string option)
  {
    if (option == "UI size")
      applyUiScale();
    else if (option is ModOptions.SidebarIndent or ModOptions.ShowFilePaths or ModOptions.ShowDeleteButtons)
      IndentChanged();
  }

  private static void applyUiScale()
  {
    if (_panel == null || !_panel || _rootCanvas == null)
      return;
    Width = Mathf.Clamp(Width, MinWidth, effectiveMaxWidth());
    float scale = Mathf.Max(0.5f, OptionHolder.GetFloat("UI size", 1f));
    _panel.anchorMin = new Vector2(0f, 0f);
    _panel.anchorMax = new Vector2(0f, 1f / scale);
    _panel.pivot = new Vector2(0f, 0f);
    _panel.offsetMin = Vector2.zero;
    _panel.offsetMax = new Vector2(Width, 0f);
    _panel.localScale = new Vector3(scale, scale, 1f);
  }

  // never wider than half the canvas so the workspace keeps usable room
  private static float effectiveMaxWidth()
  {
    if (_rootCanvas == null)
      return MaxWidth;
    float canvasWidth = ((RectTransform)_rootCanvas.transform).rect.width;
    float scale = Mathf.Max(0.5f, OptionHolder.GetFloat("UI size", 1f));
    return Mathf.Max(MinWidth, Mathf.Min(MaxWidth, canvasWidth / scale * 0.5f));
  }

  // window resizes and UI-size changes can shrink the allowed maximum
  private static void syncWidthClamp()
  {
    if (Width <= effectiveMaxWidth())
      return;
    SetWidth(Width);
  }

  private static void createHandle()
  {
    var handle = new GameObject("TEWR_SidebarResizeHandle", typeof(RectTransform), typeof(Image))
      .GetComponent<RectTransform>();
    handle.SetParent(_panel, false);
    handle.anchorMin = new Vector2(1f, 0f);
    handle.anchorMax = new Vector2(1f, 1f);
    handle.pivot = new Vector2(1f, 0.5f);
    handle.offsetMin = new Vector2(-_handleThickness, 0f);
    handle.offsetMax = new Vector2(0f, 0f);
    TewrResizeHandle.Attach(handle.gameObject, BeginResize, UpdateResize, null);
    TewrTextTooltip.Attach(handle.gameObject, "Drag to resize");
  }

  private static void updatePauseVisibility()
  {
    var menu = MainSim.Inst != null ? MainSim.Inst.menu : null;
    if (menu == null)
      return;
    bool pauseOpen = menu.gameObject.activeInHierarchy;
    if (_panel.gameObject.activeSelf == pauseOpen)
      _panel.gameObject.SetActive(!pauseOpen);
  }

  private static bool signatureChanged()
  {
    var builder = _signatureBuilder;
    builder.Clear();
    builder.Append(SidebarSearch.Query()).Append('|');
    var keys = EditorWindows.SortedKeys();
    for (int i = 0; i < keys.Count; i++)
    {
      builder.Append(keys[i]).Append(':').Append(EditorWindows.IsShown(keys[i]) ? '1' : '0').Append(';');
    }
    builder.Append('#').Append(_expandedDirs.Count);
    foreach (string dir in _expandedDirs)
    {
      builder.Append(dir).Append(';');
    }
    builder.Append('#');
    for (int i = 0; i < keys.Count; i++)
    {
      if (EditorWindows.IsExecuting(keys[i]))
        builder.Append(keys[i]).Append(';');
    }
    long hash = unchecked((long)14695981039346656037);
    for (int i = 0; i < builder.Length; i++)
    {
      hash ^= builder[i];
      hash *= 1099511628211;
    }
    if (hash == _signatureHash && builder.Length == _signatureLength)
      return false;
    _signatureHash = hash;
    _signatureLength = builder.Length;
    return true;
  }

  private static void rebuildRows()
  {
    SidebarRows.ReleaseRows();
    string query = SidebarSearch.Query();
    float y = 0f;
    int count = 0;
    if (query.Length > 0)
    {
      var keys = EditorWindows.SortedKeys();
      for (int i = 0; i < keys.Count; i++)
      {
        if (keys[i].IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0)
          continue;
        SidebarRows.CreateFileRow(keys[i], 0, y);
        y -= RowHeight + RowGap;
        count++;
      }
    }
    else
    {
      _visibleRows.Clear();
      SidebarTree.FlattenVisible(SidebarTree.BuildTree(EditorWindows.SortedKeys()), 0, _visibleRows);
      foreach (var info in _visibleRows)
      {
        if (info.IsDir)
          SidebarRows.CreateDirRow(info.Key, info.Name, info.Depth, info.IsExpanded, y);
        else
          SidebarRows.CreateFileRow(info.Key, info.Depth, y);
        y -= RowHeight + RowGap;
        count++;
      }
    }
    _content.sizeDelta = new Vector2(0f, count > 0 ? count * RowHeight + (count - 1) * RowGap : 0f);
  }

  private static Scrollbar createScrollbar()
  {
    var track = new GameObject("TEWR_Scrollbar", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
    track.SetParent(_panel, false);
    track.anchorMin = new Vector2(1f, 0f);
    track.anchorMax = new Vector2(1f, 1f);
    track.pivot = new Vector2(1f, 0.5f);
    track.offsetMin = new Vector2(-Margin - _scrollbarWidth, Margin);
    track.offsetMax = new Vector2(-Margin, -(HudInset + Margin + 2 * SearchHeight + 2 * ButtonRowGap));
    track.GetComponent<Image>().color = new Color(0.13f, 0.15f, 0.18f);
    _trackRect = track;

    var scrollbar = track.gameObject.AddComponent<Scrollbar>();
    scrollbar.direction = Scrollbar.Direction.BottomToTop;
    var handle = new GameObject("Handle", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
    handle.transform.SetParent(track, false);
    handle.rectTransform.anchorMin = new Vector2(0f, 0f);
    handle.rectTransform.anchorMax = new Vector2(1f, 0f);
    handle.rectTransform.sizeDelta = Vector2.zero;
    handle.color = new Color(0.36f, 0.41f, 0.47f);
    scrollbar.handleRect = handle.rectTransform;
    scrollbar.targetGraphic = handle;
    return scrollbar;
  }

  private static void refresh()
  {
    var workspace = EditorWindows.CurrentWorkspace as Workspace;
    if (workspace == null)
      return;
    WorkspaceFiles.OpenExternalFiles(workspace);
    StatePersistence.ApplyLoadedState();
    Plugin.Logger.LogInfo("Sidebar refresh: rescanned the save directory.");
  }

  private static void createFile()
  {
    var workspace = EditorWindows.CurrentWorkspace as Workspace;
    if (workspace == null)
      return;
    GameApi.AddNewWindow?.Invoke(workspace, Array.Empty<object>());
  }
}
