using System;
using System.Collections.Generic;
using System.IO;
using TheEditorWasReplaced.Core;
using TheEditorWasReplaced.Options;
using TheEditorWasReplaced.Shared;
using TheEditorWasReplaced.Sidebar;
using TheEditorWasReplaced.Windows;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

using GlyphRenderMode = UnityEngine.TextCore.LowLevel.GlyphRenderMode;

namespace TheEditorWasReplaced.Output;

// Chrome-style console docked at the bottom edge of the screen, right of
// the sidebar: an always-present strip that expands into a scrollable
// read-only view of the game's output logger. Replaces the game's
// docs/output.md floating window - OutputPatches redirects the entry
// points that used to open it.
internal static class OutputBar
{
  private const string _barName = "TEWR_OutputBar";

  internal const float StripHeight = 56f;

  internal const float DefaultHeight = 260f;

  internal const float MinHeight = 140f;

  // wide enough for the label plus the right-side group: three buttons,
  // the preserve-output row, and the terminal icon
  private const float _minBarWidth = 500f;

  private const float _buttonSize = 44f;

  private const float _buttonGap = 4f;

  private const float _handleThickness = 10f;

  private const float _textInsetX = 14f;

  private const float _textInsetY = 6f;

  private const float _scrollbarWidth = 6f;

  private const float _textFontSize = 24f;

  private const float _checkSize = 18f;

  private const float _preserveFontSize = 16f;

  private const float _preserveRowWidth = 180f;

  // while output is streaming in, rebuild the text at most every 100ms:
  // GetOutputString joins the whole buffer, which is cheap at the default
  // scrollback but noticeable at 5000 entries x 1000 chars per rebuild
  private const float _refreshInterval = 0.1f;

  private const float _streamWindow = 0.25f;

  private static readonly Color _panelColor = new(0.09f, 0.10f, 0.12f, 0.95f);

  private static readonly Color _stripColor = new(0.15f, 0.17f, 0.20f);

  private static readonly Color _buttonBackground = new(0.22f, 0.25f, 0.29f);

  private static readonly Color _textColor = new(0.92f, 0.93f, 0.95f);

  private static readonly Color _iconColor = new(0.75f, 0.78f, 0.82f);

  private static readonly Color _unreadColor = new(0.95f, 0.32f, 0.32f);

  private static RectTransform _bar;

  private static RectTransform _strip;

  private static RectTransform _content;

  private static RectTransform _handle;

  private static Image _unreadDot;

  private static Image _expandIcon;

  private static ScrollRect _bodyScroll;

  private static TMP_InputField _field;

  private static TMP_Text _text;

  private static TewrTextTooltip _stripTooltip;

  private static TewrTextTooltip _expandTooltip;

  private static Image _preserveBox;

  private static RectTransform _preserveCheck;

  private static TMP_Text _preserveLabel;

  private static Canvas _rootCanvas;

  private static Logger _logger;

  private static object _workspace;

  private static bool _expanded = true;

  private static bool _dirty = true;

  private static bool _unread;

  private static bool _preserve;

  private static bool _ensureFailed;

  private static bool _optionSubscribed;

  private static bool _wasDirty;

  private static float _lastRefreshAt = -1f;

  private static float _lastOutputChange = -100f;

  private static float _height = DefaultHeight;

  private static float _maxHeight = DefaultHeight;

  private static float _layoutCanvasWidth = -1f;

  private static float _layoutCanvasHeight = -1f;

  private static float _layoutScale = -1f;

  private static float _layoutSidebarWidth = -1f;

  private static Vector2 _dragStartPointer;

  private static float _dragStartHeight;

  private static Sprite _dotSprite;

  private static readonly Dictionary<string, TMP_FontAsset> _consoleFonts = new();

  private static bool _consoleFontWarned;

  // the last font value that actually applied, for separator snap-back
  private static string _appliedFont = "FiraCode";

  private static bool _revertingFont;

  // the console reads like a terminal, so it renders in a monospaced face:
  // the game's shipped fonts load from resources, other names load as
  // dynamic OS fonts and get cached per name
  private static TMP_FontAsset consoleFont()
  {
    string name = ModConfig.ConsoleFontName;
    if (_consoleFonts.TryGetValue(name, out var cached) && cached != null)
      return cached;
    var font = loadConsoleFont(name);
    _consoleFonts[name] = font;
    return font;
  }

  private static TMP_FontAsset loadConsoleFont(string name)
  {
    switch (name)
    {
      case "FiraCode":
        return Resources.Load<TMP_FontAsset>("FiraCode-Regular SDF");
      case "Noto Mono":
        return Resources.Load<TMP_FontAsset>("NotoMono-Regular SDF");
      default:
        return loadFontFile(name);
    }
  }

  // bundled and system fonts load straight from their font file; the OS
  // font-name API silently failed for every macOS system mono in testing
  private static TMP_FontAsset loadFontFile(string name)
  {
    if (!SystemFonts.TryGetFontFile(name, out string path, out int faceIndex))
      return missingFont(name);
    try
    {
      var asset = TMP_FontAsset.CreateFontAsset(
        path, faceIndex, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024);
      if (asset == null)
        return missingFont(name);
      asset.name = name;
      return asset;
    }
    catch (Exception e)
    {
      Plugin.Logger.LogWarning($"Console font '{name}' failed to load ({e.Message}); falling back.");
      return fallbackFont();
    }
  }

  private static TMP_FontAsset missingFont(string name)
  {
    Plugin.Logger.LogWarning($"Console font '{name}' not found on this system; falling back to FiraCode.");
    return fallbackFont();
  }

  private static TMP_FontAsset fallbackFont()
  {
    if (_consoleFontWarned)
      return Resources.Load<TMP_FontAsset>("FiraCode-Regular SDF");
    _consoleFontWarned = true;
    return loadConsoleFont("FiraCode");
  }

  internal static bool Expanded => _expanded;

  // Chrome-devtools "preserve log": skips the automatic clear when a new
  // script starts; persisted per save in the sidebar's _tewr state section
  internal static bool Preserve => _preserve;

  internal static void SetPreserve(bool preserve)
  {
    _preserve = preserve;
    updatePreserveVisual();
  }

  internal static float Height => _height;

  // the patches use this to decide between the bar and the game's page
  internal static bool CanHandle => _bar != null && _bar;

  internal static bool IsPointerOver =>
    _bar != null && _bar && _bar.gameObject.activeInHierarchy &&
    RectTransformUtility.RectangleContainsScreenPoint(_bar, Input.mousePosition);

  internal static void Tick()
  {
    syncWorkspace();
    if (_bar == null || !_bar)
      return;
    updatePauseVisibility();
    updateLogger();
    syncLayout();
    float now = Time.realtimeSinceStartup;
    // "dirty" becoming true marks an output change; frame-granularity so it
    // stays on the main thread (the logger event can fire on sim threads)
    if (_dirty && !_wasDirty)
      _lastOutputChange = now;
    _wasDirty = _dirty;
    if (_dirty && (!_isStreaming(now) || now - _lastRefreshAt >= _refreshInterval))
      refreshText();
    refreshUnread();
  }

  private static bool _isStreaming(float now)
  {
    return now - _lastOutputChange < _streamWindow;
  }

  internal static void Show()
  {
    SetExpanded(true);
  }

  internal static void Toggle()
  {
    SetExpanded(!_expanded);
  }

  internal static void SetExpanded(bool expanded)
  {
    _expanded = expanded;
    if (expanded)
    {
      _unread = false;
      // opening the bar shows the freshest buffer immediately, even mid-stream
      _lastRefreshAt = -1f;
    }
    if (_bar != null && _bar)
      applyBarSize();
  }

  internal static void SetHeight(float height)
  {
    if (_bar != null && _bar)
    {
      _height = Mathf.Clamp(height, MinHeight, _maxHeight);
      if (_expanded)
        applyBarSize();
      return;
    }
    // no panel yet (save load): remember what the save asked for; the
    // clamp happens in applyLayout once the real maximum is known
    _height = float.IsNaN(height) || float.IsInfinity(height) ? DefaultHeight : height;
  }

  internal static void BeginResize(PointerEventData eventData)
  {
    if (_bar == null || !_bar)
      return;
    RectTransformUtility.ScreenPointToLocalPointInRectangle(
      _bar, eventData.position, eventData.pressEventCamera, out _dragStartPointer);
    _dragStartHeight = _height;
  }

  internal static void UpdateResize(PointerEventData eventData)
  {
    if (_bar == null || !_bar || !_expanded)
      return;
    if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
          _bar, eventData.position, eventData.pressEventCamera, out var pointer))
      return;
    SetHeight(_dragStartHeight + (pointer.y - _dragStartPointer.y));
  }

  // the workspace change flow mirrors SidebarPanel: the panel dies with the
  // old canvas, the logger subscription survives because MainSim does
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
        Plugin.Logger.LogWarning("No canvas found above the workspace; output bar unavailable.");
      }
      return;
    }
    ensure(rootCanvas);
  }

  private static void ensure(Canvas rootCanvas)
  {
    if (_bar != null && _bar)
      return;
    _rootCanvas = rootCanvas;
    _bar = new GameObject(_barName, typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
    _bar.SetParent(rootCanvas.transform, false);
    var image = _bar.GetComponent<Image>();
    image.color = _panelColor;
    image.raycastTarget = true;

    createStrip();
    createBody();
    createHandle();
    SetExpanded(_expanded);
    applyLayout((RectTransform)rootCanvas.transform, uiScale());
    _dirty = true;
    Plugin.Logger.LogInfo($"Created {_barName} ({StripHeight:0} strip, default body {DefaultHeight:0}).");
    if (!_optionSubscribed)
    {
      _optionSubscribed = true;
      OptionHolder.OnOptionChanged += onOptionChanged;
    }
  }

  private static void createStrip()
  {
    _strip = new GameObject("TEWR_OutputStrip", typeof(RectTransform), typeof(Image), typeof(Button))
      .GetComponent<RectTransform>();
    _strip.SetParent(_bar, false);
    _strip.anchorMin = new Vector2(0f, 1f);
    _strip.anchorMax = new Vector2(1f, 1f);
    _strip.pivot = new Vector2(0.5f, 1f);
    _strip.offsetMin = new Vector2(0f, -StripHeight);
    _strip.offsetMax = new Vector2(0f, 0f);
    var stripImage = _strip.GetComponent<Image>();
    stripImage.color = _stripColor;
    var stripButton = _strip.GetComponent<Button>();
    stripButton.targetGraphic = stripImage;
    stripButton.onClick.AddListener(Show);
    _stripTooltip = TewrTextTooltip.Attach(_strip.gameObject, "Expand the output console");

    UiFactory.CreateIcon(_strip, "TerminalIcon", ModIcons.TerminalSprite(26f), _iconColor, 26f, new Vector2(28f, 0f));
    _unreadDot = createUnreadDot(_strip);
    var label = UiFactory.CreateTmpText(_strip, "Label", _textFontSize, _textColor, TextAlignmentOptions.MidlineLeft);
    label.rectTransform.offsetMin = new Vector2(48f, 0f);
    label.rectTransform.offsetMax = new Vector2(
      -(3f * _buttonSize + 3f * _buttonGap + _preserveRowWidth + 16f), 0f);
    label.text = "Output";
    label.raycastTarget = false;

    createPreserveRow();

    var clearRect = UiFactory.CreateIconButton("TEWR_OutputClear", _strip, _buttonBackground,
      ModIcons.TrashSprite(28f), new Vector2(7f, 7f), out var clearButton);
    placeStripButton(clearRect, 0);
    clearButton.onClick.AddListener(clearOutput);
    TewrTextTooltip.Attach(clearRect.gameObject, "Clear the output");

    var openRect = UiFactory.CreateIconButton("TEWR_OutputOpenFile", _strip, _buttonBackground,
      ModIcons.ExternalLinkSprite(28f), new Vector2(7f, 7f), out var openButton);
    placeStripButton(openRect, 2);
    openButton.onClick.AddListener(openOutputFile);
    TewrTextTooltip.Attach(openRect.gameObject, "Open output.txt in your text editor");

    var expandRect = UiFactory.CreateIconButton("TEWR_OutputExpand", _strip, _buttonBackground,
      null, new Vector2(7f, 7f), out var expandButton);
    placeStripButton(expandRect, 1);
    expandButton.onClick.AddListener(Toggle);
    _expandIcon = expandRect.Find("Icon").GetComponent<Image>();
    _expandIcon.sprite = ModIcons.CaretUpSprite(28f);
    _expandTooltip = TewrTextTooltip.Attach(expandRect.gameObject, "Expand the output console");
  }

  // Chrome-devtools-style "Preserve output" row: a checkbox and label, all
  // clickable, sitting left of the clear/expand buttons
  private static void createPreserveRow()
  {
    var row = new GameObject("TEWR_OutputPreserve", typeof(RectTransform), typeof(Image), typeof(Button))
      .GetComponent<RectTransform>();
    row.transform.SetParent(_strip, false);
    row.anchorMin = new Vector2(1f, 0.5f);
    row.anchorMax = new Vector2(1f, 0.5f);
    row.pivot = new Vector2(1f, 0.5f);
    row.sizeDelta = new Vector2(_preserveRowWidth, StripHeight);
    row.anchoredPosition = new Vector2(-(3f * _buttonSize + 3f * _buttonGap), 0f);
    var rowImage = row.GetComponent<Image>();
    rowImage.color = Color.clear; // hit area only
    var rowButton = row.GetComponent<Button>();
    rowButton.targetGraphic = rowImage;
    rowButton.onClick.AddListener(togglePreserve);
    TewrTextTooltip.Attach(row.gameObject, "Keep the output when a new script runs");

    _preserveBox = new GameObject("Box", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
    _preserveBox.transform.SetParent(row, false);
    _preserveBox.rectTransform.anchorMin = new Vector2(0f, 0.5f);
    _preserveBox.rectTransform.anchorMax = new Vector2(0f, 0.5f);
    _preserveBox.rectTransform.pivot = new Vector2(0f, 0.5f);
    _preserveBox.rectTransform.sizeDelta = new Vector2(_checkSize, _checkSize);
    _preserveBox.rectTransform.anchoredPosition = new Vector2(10f, 0f);
    _preserveBox.color = _buttonBackground;
    _preserveBox.raycastTarget = false;

    _preserveCheck = createCheck(_preserveBox.rectTransform);

    var label = UiFactory.CreateTmpText(row, "Label", _preserveFontSize, _iconColor, TextAlignmentOptions.MidlineLeft);
    label.text = "Preserve output";
    label.rectTransform.anchorMin = Vector2.zero;
    label.rectTransform.anchorMax = Vector2.one;
    label.rectTransform.offsetMin = new Vector2(10f + _checkSize + 6f, 0f);
    label.rectTransform.offsetMax = new Vector2(-2f, 0f);
    _preserveLabel = label;

    updatePreserveVisual();
  }

  // a check mark drawn from two rotated bars: no texture needed and it
  // stays crisp at the strip's UI scale
  private static RectTransform createCheck(RectTransform box)
  {
    var check = new GameObject("Check", typeof(RectTransform)).GetComponent<RectTransform>();
    check.transform.SetParent(box, false);
    check.anchorMin = Vector2.zero;
    check.anchorMax = Vector2.one;
    check.offsetMin = Vector2.zero;
    check.offsetMax = Vector2.zero;
    createBar(check, new Vector2(6.5f, 3f), new Vector2(-4f, -2.5f), -51.3f);
    createBar(check, new Vector2(14.5f, 3f), new Vector2(2.5f, 0.5f), 50.7f);
    return check;
  }

  private static void createBar(RectTransform check, Vector2 size, Vector2 position, float angle)
  {
    var bar = new GameObject("Bar", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
    bar.transform.SetParent(check, false);
    bar.sizeDelta = size;
    bar.anchoredPosition = position;
    bar.localRotation = Quaternion.Euler(0f, 0f, angle);
    bar.GetComponent<Image>().color = _textColor;
    bar.GetComponent<Image>().raycastTarget = false;
  }

  private static void togglePreserve()
  {
    SetPreserve(!_preserve);
    Plugin.Logger.LogInfo($"Preserve output {(_preserve ? "enabled" : "disabled")}.");
  }

  private static void updatePreserveVisual()
  {
    if (_preserveBox == null || !_preserveBox)
      return;
    bool preserve = _preserve;
    if (_preserveCheck != null && _preserveCheck)
      _preserveCheck.gameObject.SetActive(preserve);
    if (_preserveLabel != null && _preserveLabel)
      _preserveLabel.color = preserve ? _textColor : _iconColor;
  }

  private static void createBody()
  {
    var viewport = new GameObject("TEWR_OutputViewport", typeof(RectTransform), typeof(Image), typeof(Mask), typeof(ScrollRect))
      .GetComponent<RectTransform>();
    viewport.SetParent(_bar, false);
    viewport.anchorMin = Vector2.zero;
    viewport.anchorMax = Vector2.one;
    viewport.offsetMin = Vector2.zero;
    viewport.offsetMax = new Vector2(0f, -StripHeight);
    viewport.GetComponent<Mask>().showMaskGraphic = false;
    _bodyScroll = viewport.GetComponent<ScrollRect>();
    _bodyScroll.horizontal = false;
    _bodyScroll.vertical = true;
    _bodyScroll.movementType = ScrollRect.MovementType.Clamped;
    _bodyScroll.scrollSensitivity = 24f;
    _bodyScroll.verticalScrollbar = createScrollbar();
    _bodyScroll.verticalScrollbarSpacing = 4f;

    _content = new GameObject("TEWR_OutputContent", typeof(RectTransform)).GetComponent<RectTransform>();
    _content.SetParent(viewport, false);
    _content.anchorMin = new Vector2(0f, 1f);
    _content.anchorMax = new Vector2(1f, 1f);
    _content.pivot = new Vector2(0.5f, 1f);
    _content.anchoredPosition = Vector2.zero;
    _content.sizeDelta = Vector2.zero;
    _bodyScroll.content = _content;
    _bodyScroll.viewport = viewport;

    _field = _content.gameObject.AddComponent<TMP_InputField>();
    _field.readOnly = true;
    _field.lineType = TMP_InputField.LineType.MultiLineNewline;
    _text = UiFactory.CreateTmpText(_content, "Text", _textFontSize, _textColor, TextAlignmentOptions.TopLeft);
    _text.richText = true;
    _text.font = consoleFont();
    _text.rectTransform.offsetMin = new Vector2(_textInsetX, _textInsetY);
    _text.rectTransform.offsetMax = new Vector2(-SidebarPanel.Margin - _scrollbarWidth - _textInsetX, -_textInsetY);
    _field.textComponent = _text;
    // TMP_InputField forces TextWrappingModes.Normal on its text component,
    // which collapses consecutive spaces and scatters ASCII tables;
    // PreserveWhitespace keeps them while still wrapping long lines
    _text.textWrappingMode = TextWrappingModes.PreserveWhitespace;
    _field.text = string.Empty;
    TewrScrollForwarder.Attach(_text.gameObject, _bodyScroll);
    TewrScrollForwarder.Attach(_content.gameObject, _bodyScroll);
  }

  private static Scrollbar createScrollbar()
  {
    var track = new GameObject("TEWR_OutputScrollbar", typeof(RectTransform), typeof(Image))
      .GetComponent<RectTransform>();
    track.SetParent(_bar, false);
    track.anchorMin = new Vector2(1f, 0f);
    track.anchorMax = new Vector2(1f, 1f);
    track.pivot = new Vector2(1f, 0.5f);
    track.offsetMin = new Vector2(-SidebarPanel.Margin - _scrollbarWidth, 4f);
    track.offsetMax = new Vector2(-SidebarPanel.Margin, -StripHeight - 4f);
    track.GetComponent<Image>().color = new Color(0.13f, 0.15f, 0.18f);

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
    TewrScrollForwarder.Attach(track.gameObject, _bodyScroll);
    return scrollbar;
  }

  private static void createHandle()
  {
    _handle = new GameObject("TEWR_OutputResizeHandle", typeof(RectTransform), typeof(Image))
      .GetComponent<RectTransform>();
    _handle.SetParent(_bar, false);
    _handle.anchorMin = new Vector2(0f, 1f);
    _handle.anchorMax = new Vector2(1f, 1f);
    _handle.pivot = new Vector2(0.5f, 1f);
    _handle.offsetMin = new Vector2(0f, -_handleThickness);
    _handle.offsetMax = new Vector2(0f, 0f);
    TewrResizeHandle.Attach(_handle.gameObject, BeginResize, UpdateResize, null);
    TewrTextTooltip.Attach(_handle.gameObject, "Drag to resize");
  }

  private static Image createUnreadDot(RectTransform parent)
  {
    var dot = new GameObject("UnreadDot", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
    dot.transform.SetParent(parent, false);
    dot.rectTransform.anchorMin = new Vector2(0f, 0.5f);
    dot.rectTransform.anchorMax = new Vector2(0f, 0.5f);
    dot.rectTransform.pivot = new Vector2(0.5f, 0.5f);
    dot.rectTransform.sizeDelta = new Vector2(10f, 10f);
    dot.rectTransform.anchoredPosition = new Vector2(44f, 10f);
    dot.sprite = dotSprite();
    dot.color = _unreadColor;
    dot.raycastTarget = false;
    dot.gameObject.SetActive(false);
    return dot;
  }

  // the bar spans from the sidebar's right edge to the screen's right edge
  // at any UI scale: with the pivot on the right edge, the scaled left edge
  // lands at the sidebar's current width * scale and the right edge stays
  // anchored
  private static void applyLayout(RectTransform canvasRect, float scale)
  {
    _layoutCanvasWidth = canvasRect.rect.width;
    _layoutCanvasHeight = canvasRect.rect.height;
    _layoutScale = scale;
    _layoutSidebarWidth = SidebarPanel.Width;
    float left = _layoutCanvasWidth + SidebarPanel.Width - _layoutCanvasWidth / scale;
    float maxLeft = _layoutCanvasWidth - _minBarWidth;
    if (left > maxLeft)
      left = Mathf.Max(0f, maxLeft);
    _maxHeight = Mathf.Max(MinHeight,
      _layoutCanvasHeight / scale - SidebarPanel.HudInset - SidebarPanel.Margin);
    _bar.anchorMin = new Vector2(0f, 0f);
    _bar.anchorMax = new Vector2(1f, 0f);
    _bar.pivot = new Vector2(1f, 0f);
    _bar.offsetMin = new Vector2(left, 0f);
    _bar.localScale = new Vector3(scale, scale, 1f);
    SetHeight(_height);
  }

  private static void applyBarSize()
  {
    float height = _expanded ? Mathf.Clamp(_height, MinHeight, _maxHeight) : StripHeight;
    _bar.offsetMax = new Vector2(0f, height);
    _bodyScroll.gameObject.SetActive(_expanded);
    _handle.gameObject.SetActive(_expanded);
    _expandIcon.sprite = _expanded ? ModIcons.CaretDownSprite(28f) : ModIcons.CaretUpSprite(28f);
    if (_expandTooltip != null)
      _expandTooltip.Text = _expanded ? "Collapse the output console" : "Expand the output console";
    if (_stripTooltip != null)
      _stripTooltip.Text = _expanded
        ? "The game's output: prints, warnings and errors"
        : "Expand the output console";
    if (_expanded)
      refreshText();
  }

  private static void syncLayout()
  {
    if (_rootCanvas == null)
      return;
    var canvasRect = (RectTransform)_rootCanvas.transform;
    float scale = uiScale();
    if (Mathf.Approximately(canvasRect.rect.width, _layoutCanvasWidth) &&
        Mathf.Approximately(canvasRect.rect.height, _layoutCanvasHeight) &&
        Mathf.Approximately(scale, _layoutScale) &&
        Mathf.Approximately(SidebarPanel.Width, _layoutSidebarWidth))
      return;
    applyLayout(canvasRect, scale);
  }

  private static void updatePauseVisibility()
  {
    var menu = MainSim.Inst != null ? MainSim.Inst.menu : null;
    if (menu == null)
      return;
    bool pauseOpen = menu.gameObject.activeInHierarchy;
    if (_bar.gameObject.activeSelf == pauseOpen)
      _bar.gameObject.SetActive(!pauseOpen);
  }

  // MainSim is recreated across save loads and brings a new Logger with it,
  // so the subscription tracks the instance instead of the panel lifetime
  private static void updateLogger()
  {
    var sim = MainSim.Inst;
    var logger = sim != null ? sim.Logger : null;
    if (ReferenceEquals(_logger, logger))
      return;
    if (_logger != null)
      _logger.OnOutputChanged -= onOutputChanged;
    _logger = logger;
    if (_logger != null)
      _logger.OnOutputChanged += onOutputChanged;
    _dirty = true;
  }

  private static void onOutputChanged()
  {
    _dirty = true;
    if (!_expanded)
      _unread = true;
  }

  private static void refreshText()
  {
    _dirty = false;
    if (_field == null || !_field)
      return;
    string value = _logger != null ? _logger.GetOutputString() : string.Empty;
    if (string.IsNullOrEmpty(value))
      _unread = false;
    if (_field.text == value)
      return;
    if (!_bodyScroll.gameObject.activeSelf)
    {
      // collapsed: apply on the next expand instead of layouting a hidden body
      _dirty = true;
      return;
    }
    bool atBottom = _bodyScroll.verticalNormalizedPosition <= 0.02f;
    _lastRefreshAt = Time.realtimeSinceStartup;
    _field.text = value;
    Canvas.ForceUpdateCanvases();
    _content.sizeDelta = new Vector2(0f, _text.preferredHeight + 2f * _textInsetY);
    if (atBottom)
      _bodyScroll.verticalNormalizedPosition = 0f;
  }

  private static void refreshUnread()
  {
    if (_unreadDot != null && _unreadDot)
      _unreadDot.gameObject.SetActive(_unread && !_expanded);
  }

  private static void openOutputFile()
  {
    string path = Path.Combine(Helper.persistentDataPath, "output.txt");
    if (!File.Exists(path))
    {
      // the logger only creates the file on the first log or script run;
      // an empty file is what the console is showing right now anyway
      File.WriteAllText(path, string.Empty);
    }
    // Process.Start, not Application.OpenURL: on macOS OpenURL treats its
    // argument as a URL and silently drops bare filesystem paths, while
    // the game's own persistent_data_path links open through Process.Start
    System.Diagnostics.Process.Start(path);
  }

  private static void clearOutput()
  {
    var logger = MainSim.Inst != null ? MainSim.Inst.Logger : null;
    logger?.Clear();
    // an emptied buffer is cheap to render: skip the stream throttle
    _lastRefreshAt = -1f;
    _lastOutputChange = -100f;
  }

  private static void placeStripButton(RectTransform rect, int index)
  {
    rect.anchorMin = new Vector2(1f, 0.5f);
    rect.anchorMax = new Vector2(1f, 0.5f);
    rect.pivot = new Vector2(1f, 0.5f);
    rect.sizeDelta = new Vector2(_buttonSize, _buttonSize);
    rect.anchoredPosition = new Vector2(
      -(_buttonSize / 2f + _buttonGap + index * (_buttonSize + _buttonGap)), 0f);
  }

  private static float uiScale()
  {
    return Mathf.Max(0.5f, OptionHolder.GetFloat("UI size", 1f));
  }

  private static void onOptionChanged(string option)
  {
    if (option == "UI size")
      syncLayout();
    if (option == ModOptions.ConsoleFont)
    {
      string value = ModConfig.ConsoleFontName;
      // the separator row is not a font: snap back to the previous choice,
      // like the game's own unselectable dropdown entries
      if (value == ModOptions.ConsoleFontSeparator)
      {
        if (!_revertingFont)
        {
          _revertingFont = true;
          OptionHolder.SetOption(ModOptions.ConsoleFont, _appliedFont);
          _revertingFont = false;
        }
        return;
      }
      _appliedFont = value;
      if (_text != null && _text)
      {
        // recompute content height: the new face's metrics differ
        _text.font = consoleFont();
        _dirty = true;
      }
    }
  }

  private static Sprite dotSprite()
  {
    if (_dotSprite != null)
      return _dotSprite;
    const int size = 16;
    var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
    var pixels = new Color32[size * size];
    float radius = size * 0.5f - 1f;
    for (int y = 0; y < size; y++)
    {
      for (int x = 0; x < size; x++)
      {
        float dx = x - size * 0.5f + 0.5f;
        float dy = y - size * 0.5f + 0.5f;
        pixels[y * size + x] = dx * dx + dy * dy <= radius * radius
          ? new Color32(255, 255, 255, 255)
          : default(Color32);
      }
    }
    texture.SetPixels32(pixels);
    texture.Apply(false, true);
    return _dotSprite = Sprite.Create(
      texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
  }

  // expanded dirs are not cleared: the load restores them before the next tick
  private static void reset()
  {
    _bar = null;
    _strip = null;
    _content = null;
    _handle = null;
    _unreadDot = null;
    _expandIcon = null;
    _bodyScroll = null;
    _field = null;
    _text = null;
    _stripTooltip = null;
    _expandTooltip = null;
    _preserveBox = null;
    _preserveCheck = null;
    _preserveLabel = null;
    _rootCanvas = null;
    _layoutCanvasWidth = -1f;
    _layoutCanvasHeight = -1f;
    _layoutScale = -1f;
    _layoutSidebarWidth = -1f;
    _dragStartPointer = Vector2.zero;
  }
}
