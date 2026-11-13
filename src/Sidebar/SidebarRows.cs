using System;
using System.Collections.Generic;
using TheEditorWasReplaced.Api;
using TheEditorWasReplaced.Options;
using TheEditorWasReplaced.Shared;
using TheEditorWasReplaced.Windows;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TheEditorWasReplaced.Sidebar;

internal static class SidebarRows
{
  private const float _runButtonSize = 36f;

  private static readonly Color _buttonBackground = new(0.17f, 0.20f, 0.24f);

  private static readonly Color _fileShown = new(0.22f, 0.26f, 0.30f);

  private static readonly Color _fileHidden = new(0.15f, 0.17f, 0.20f);

  private static readonly Color _labelShown = new(0.92f, 0.93f, 0.95f);

  private static readonly Color _labelHidden = new(0.55f, 0.58f, 0.62f);

  private static readonly Color _dirBackground = new(0.15f, 0.17f, 0.20f);

  private static readonly Color _dirLabel = new(0.75f, 0.78f, 0.82f);

  private static WindowSprites _windowSprites;

  private static readonly Stack<FileRow> _filePool = new();

  private static readonly Stack<DirRow> _dirPool = new();

  private static readonly List<FileRow> _boundFiles = new();

  private static readonly List<DirRow> _boundDirs = new();

  internal static void Reset()
  {
    _windowSprites = null;
    _filePool.Clear();
    _dirPool.Clear();
    _boundFiles.Clear();
    _boundDirs.Clear();
  }

  internal static void ReleaseRows()
  {
    for (int i = 0; i < _boundFiles.Count; i++)
    {
      _boundFiles[i].Rect.gameObject.SetActive(false);
      _filePool.Push(_boundFiles[i]);
    }
    _boundFiles.Clear();
    for (int i = 0; i < _boundDirs.Count; i++)
    {
      _boundDirs[i].Rect.gameObject.SetActive(false);
      _dirPool.Push(_boundDirs[i]);
    }
    _boundDirs.Clear();
  }

  internal static void CreateFileRow(string key, int depth, float y)
  {
    var row = acquireFileRow();
    row.Key = key;
    bool shown = EditorWindows.IsShown(key);
    row.Rect.offsetMin = new Vector2(SidebarPanel.Margin + depth * ModConfig.SidebarIndentWidth, y - SidebarPanel.RowHeight);
    row.Rect.offsetMax = new Vector2(-SidebarPanel.ScrollbarGap, y);
    row.Background.color = shown ? _fileShown : _fileHidden;
    row.Label.color = shown ? _labelShown : _labelHidden;
    row.Label.text = depth > 0 && !ModConfig.ShowFilePaths
      ? key.Substring(key.LastIndexOf('.') + 1)
      : key;
    row.RunIcon.sprite = EditorWindows.IsExecuting(key) ? executeStopSprite() : executeRunSprite();
    row.DeleteRect.gameObject.SetActive(ModConfig.ShowDeleteButtons);
    row.Button.onClick.RemoveAllListeners();
    row.Button.onClick.AddListener(() => EditorWindows.TryToggle(row.Key));
    row.RunButton.onClick.RemoveAllListeners();
    row.RunButton.onClick.AddListener(() => runClicked(row.Key));
    row.DeleteButton.onClick.RemoveAllListeners();
    row.DeleteButton.onClick.AddListener(() => EditorWindows.FindTracked(row.Key)?.CodeWindow.GetComponent<CodeWindow>()?.PromptDelete());
    _boundFiles.Add(row);
  }

  internal static void CreateDirRow(string fullPath, string name, int depth, bool expanded, float y)
  {
    var row = acquireDirRow();
    row.Path = fullPath;
    row.Rect.offsetMin = new Vector2(SidebarPanel.Margin + depth * ModConfig.SidebarIndentWidth, y - SidebarPanel.RowHeight);
    row.Rect.offsetMax = new Vector2(-SidebarPanel.ScrollbarGap, y);
    row.Background.color = _dirBackground;
    row.Label.color = _dirLabel;
    row.Label.text = name;
    row.Chevron.rectTransform.localEulerAngles = expanded ? new Vector3(0f, 0f, -90f) : Vector3.zero;
    row.Button.onClick.RemoveAllListeners();
    row.Button.onClick.AddListener(() => SidebarPanel.ToggleExpanded(row.Path));
    _boundDirs.Add(row);
  }

  private static void runClicked(string key)
  {
    var tracked = EditorWindows.FindTracked(key);
    var codeWindow = tracked?.CodeWindow.GetComponent<CodeWindow>();
    if (codeWindow == null)
      return;
    var sim = MainSim.Inst;
    if (EditorWindows.IsExecuting(key) && sim != null && sim.IsExecuting())
    {
      GameApi.StopMainExecution?.Invoke(GameApi.MainSimInstance(), Array.Empty<object>());
    }
    else
    {
      codeWindow.PressExecuteOrStop();
    }
  }

  private static FileRow acquireFileRow()
  {
    while (_filePool.Count > 0)
    {
      var row = _filePool.Pop();
      if (row.Rect != null && row.Rect)
      {
        row.Rect.gameObject.SetActive(true);
        return row;
      }
    }
    return buildFileRow();
  }

  private static DirRow acquireDirRow()
  {
    while (_dirPool.Count > 0)
    {
      var row = _dirPool.Pop();
      if (row.Rect != null && row.Rect)
      {
        row.Rect.gameObject.SetActive(true);
        return row;
      }
    }
    return buildDirRow();
  }

  private static FileRow buildFileRow()
  {
    var rect = new GameObject("TEWR_FileRow", typeof(RectTransform), typeof(Image), typeof(Button)).GetComponent<RectTransform>();
    rect.SetParent(SidebarPanel._content, false);
    rect.anchorMin = new Vector2(0f, 1f);
    rect.anchorMax = new Vector2(1f, 1f);
    rect.pivot = new Vector2(0.5f, 1f);
    var row = new FileRow
    {
      Rect = rect,
      Background = rect.GetComponent<Image>(),
      Button = rect.GetComponent<Button>(),
    };
    row.Button.targetGraphic = row.Background;
    row.Label = UiFactory.CreateTmpText(rect, "Label", 24, Color.white, TextAlignmentOptions.MidlineLeft);
    row.Label.overflowMode = TextOverflowModes.Ellipsis;
    row.Label.rectTransform.offsetMin = new Vector2(16f, 6f);
    row.Label.rectTransform.offsetMax = new Vector2(-2 * _runButtonSize - 18f, -6f);
    TewrNameTooltip.Attach(row.Label);
    rect.gameObject.AddComponent<TooltipAccessor>().tooltipHandler = row.Label.gameObject;
    row.RunRect = UiFactory.CreateIconButton("Run", rect, _buttonBackground, null, new Vector2(6f, 6f), out var runButton);
    placeActionButton(row.RunRect, 0);
    row.RunButton = runButton;
    row.RunIcon = row.RunRect.Find("Icon").GetComponent<Image>();
    row.DeleteRect = UiFactory.CreateIconButton("Delete", rect, _buttonBackground, ModIcons.TrashSprite(_runButtonSize * 0.4f), new Vector2(6f, 6f), out var deleteButton);
    placeActionButton(row.DeleteRect, 1);
    row.DeleteButton = deleteButton;
    return row;
  }

  private static DirRow buildDirRow()
  {
    var rect = new GameObject("TEWR_DirRow", typeof(RectTransform), typeof(Image), typeof(Button)).GetComponent<RectTransform>();
    rect.SetParent(SidebarPanel._content, false);
    rect.anchorMin = new Vector2(0f, 1f);
    rect.anchorMax = new Vector2(1f, 1f);
    rect.pivot = new Vector2(0.5f, 1f);
    var row = new DirRow
    {
      Rect = rect,
      Background = rect.GetComponent<Image>(),
      Button = rect.GetComponent<Button>(),
    };
    row.Button.targetGraphic = row.Background;
    row.Chevron = UiFactory.CreateIcon(rect, "Chevron", ModIcons.ChevronSprite(20f), new Color(0.55f, 0.58f, 0.62f), 20f, new Vector2(26f, 0f));
    UiFactory.CreateIcon(rect, "FolderIcon", ModIcons.FolderSprite(24f), new Color(0.75f, 0.78f, 0.82f), 24f, new Vector2(56f, 0f));
    row.Label = UiFactory.CreateTmpText(rect, "Label", 24, _dirLabel, TextAlignmentOptions.MidlineLeft);
    row.Label.overflowMode = TextOverflowModes.Ellipsis;
    row.Label.rectTransform.offsetMin = new Vector2(74f, 6f);
    row.Label.rectTransform.offsetMax = new Vector2(-16f, -6f);
    TewrNameTooltip.Attach(row.Label);
    rect.gameObject.AddComponent<TooltipAccessor>().tooltipHandler = row.Label.gameObject;
    return row;
  }

  private static void placeActionButton(RectTransform rect, int index)
  {
    rect.anchorMin = new Vector2(1f, 0.5f);
    rect.anchorMax = new Vector2(1f, 0.5f);
    rect.pivot = new Vector2(0.5f, 0.5f);
    rect.sizeDelta = new Vector2(_runButtonSize, _runButtonSize);
    rect.anchoredPosition = new Vector2(-(_runButtonSize / 2 + 4f + index * (_runButtonSize + 4f)), 0f);
  }

  private static readonly Color _runIdleColor = new(0.30f, 0.62f, 0.94f);

  private static readonly Color _runExecColor = new(0.95f, 0.32f, 0.32f);

  private static Sprite executeRunSprite()
  {
    return ModIcons.Tinted(fetchWindowSprites().Execute, _runIdleColor);
  }

  private static Sprite executeStopSprite()
  {
    return ModIcons.Tinted(fetchWindowSprites().Stop, _runExecColor);
  }

  private static WindowSprites fetchWindowSprites()
  {
    if (_windowSprites != null)
      return _windowSprites;
    foreach (var entry in EditorWindows.TrackedSnapshot())
    {
      if (entry.CodeWindow == null || GameApi.ExecuteSprite == null)
        continue;
      var execute = GameApi.ExecuteSprite.GetValue(entry.CodeWindow) as Sprite;
      if (execute == null)
        continue;
      _windowSprites = new WindowSprites
      {
        Execute = execute,
        Stop = GameApi.StopSprite?.GetValue(entry.CodeWindow) as Sprite,
      };
      break;
    }
    return _windowSprites;
  }

  private sealed class FileRow
  {
    public string Key;

    public RectTransform Rect;

    public Image Background;

    public Button Button;

    public TMP_Text Label;

    public RectTransform RunRect;

    public Image RunIcon;

    public Button RunButton;

    public RectTransform DeleteRect;

    public Button DeleteButton;
  }

  private sealed class DirRow
  {
    public string Path;

    public RectTransform Rect;

    public Image Background;

    public Button Button;

    public Image Chevron;

    public TMP_Text Label;
  }

  private sealed class WindowSprites
  {
    public Sprite Execute;

    public Sprite Stop;
  }
}
