using System.Collections.Generic;
using TheEditorWasReplaced.Api;
using TheEditorWasReplaced.Core;
using TheEditorWasReplaced.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TheEditorWasReplaced.Windows;

internal static class WindowTitleUi
{
  private sealed class TitleUi
  {
    public TMP_Text Label;

    public TMP_InputField EditField;

    public bool Editing;
  }

  private static readonly Dictionary<int, TitleUi> _titles = new();

  internal static void Reset()
  {
    _titles.Clear();
  }

  internal static void Tick(IEnumerable<TrackedWindow> windows)
  {
    foreach (var entry in windows)
    {
      if (entry.CodeWindow == null)
        continue;
      var field = entry.FileNameRect;
      if (field == null)
      {
        if (entry.CodeWindow.transform.Find("FileNameText") is not RectTransform found)
          continue;
        entry.FileNameRect = field = found;
      }
      if (!_titles.TryGetValue(field.GetInstanceID(), out var title))
      {
        if (!entry.CodeWindow.gameObject.activeInHierarchy)
          continue;
        var minimize = entry.MinimizeRect;
        if (minimize == null)
        {
          if (entry.CodeWindow.transform.Find("MinimizeButton") is not RectTransform foundMinimize)
            continue;
          entry.MinimizeRect = minimize = foundMinimize;
        }
        _titles[field.GetInstanceID()] = createTitle(entry, field, minimize);
        continue;
      }
      if (title.Label == null || title.EditField == null)
      {
        _titles.Remove(field.GetInstanceID());
        continue;
      }
      if (!title.Editing && title.Label.text != entry.Key)
        title.Label.text = entry.Key;
    }
  }

  private static TitleUi createTitle(TrackedWindow entry, RectTransform field, RectTransform minimize)
  {
    var vanilla = field.GetComponent<TMP_InputField>();
    if (vanilla != null)
      vanilla.gameObject.SetActive(false);

    var title = new TitleUi();

    var labelGo = new GameObject("TEWR_TitleLabel", typeof(RectTransform), typeof(TextMeshProUGUI));
    title.Label = labelGo.GetComponent<TextMeshProUGUI>();
    labelGo.transform.SetParent(field.parent, false);
    var rect = title.Label.rectTransform;
    rect.anchorMin = new Vector2(0f, 1f);
    rect.anchorMax = new Vector2(1f, 1f);
    rect.offsetMin = new Vector2(field.offsetMin.x, field.offsetMin.y - 6f);
    rect.offsetMax = new Vector2(minimize.offsetMin.x - 8f, field.offsetMax.y + 6f);
    title.Label.fontSize = vanilla != null && vanilla.textComponent != null ? vanilla.textComponent.fontSize : 24f;
    title.Label.color = Color.white;
    title.Label.alignment = TextAlignmentOptions.MidlineLeft;
    title.Label.overflowMode = TextOverflowModes.Ellipsis;
    title.Label.richText = false;
    title.Label.raycastTarget = true;
    title.Label.text = entry.Key;
    TewrNameTooltip.Attach(title.Label);
    var labelButton = labelGo.AddComponent<Button>();
    labelButton.targetGraphic = title.Label;
    labelButton.onClick.AddListener(() => beginTitleEdit(entry, title));

    var editGo = new GameObject("TEWR_TitleEdit", typeof(RectTransform), typeof(Image));
    var editRect = editGo.GetComponent<RectTransform>();
    editGo.transform.SetParent(field.parent, false);
    editRect.anchorMin = rect.anchorMin;
    editRect.anchorMax = rect.anchorMax;
    editRect.offsetMin = rect.offsetMin;
    editRect.offsetMax = rect.offsetMax;
    var editBg = editGo.GetComponent<Image>();
    editBg.color = new Color(0.15f, 0.17f, 0.20f);
    title.EditField = editGo.AddComponent<TMP_InputField>();
    var viewportGo = new GameObject("Text Area", typeof(RectTransform), typeof(RectMask2D));
    var viewport = viewportGo.GetComponent<RectTransform>();
    viewportGo.transform.SetParent(editRect, false);
    viewport.anchorMin = Vector2.zero;
    viewport.anchorMax = Vector2.one;
    viewport.offsetMin = new Vector2(10f, 3f);
    viewport.offsetMax = new Vector2(-10f, -3f);
    var editText = UiFactory.CreateTmpText(viewport, "Value", title.Label.fontSize, Color.white, TextAlignmentOptions.MidlineLeft);
    var placeholder = UiFactory.CreateTmpText(viewport, "Placeholder", title.Label.fontSize, new Color(0.45f, 0.48f, 0.53f), TextAlignmentOptions.MidlineLeft);
    placeholder.text = "name...";
    title.EditField.textViewport = viewport;
    title.EditField.textComponent = editText;
    title.EditField.placeholder = placeholder;
    title.EditField.targetGraphic = editBg;
    title.EditField.characterLimit = 60;
    title.EditField.onEndEdit.AddListener(value => endTitleEdit(entry, title, value));
    editGo.SetActive(false);

    Plugin.Logger.LogInfo($"Own title created for '{entry.Key}'.");
    return title;
  }

  private static void beginTitleEdit(TrackedWindow entry, TitleUi title)
  {
    if (title.Editing || title.EditField == null)
      return;
    title.Editing = true;
    title.Label.gameObject.SetActive(false);
    title.EditField.gameObject.SetActive(true);
    title.EditField.text = currentKeyFor(entry);
    title.EditField.Select();
    title.EditField.ActivateInputField();
  }

  private static void endTitleEdit(TrackedWindow entry, TitleUi title, string value)
  {
    title.Editing = false;
    if (title.Label != null)
      title.Label.gameObject.SetActive(true);
    if (title.EditField != null)
      title.EditField.gameObject.SetActive(false);
    if (!string.IsNullOrEmpty(value) && !string.Equals(value, currentKeyFor(entry)))
      GameApi.RenameCodeWindow?.Invoke(entry.CodeWindow, new[] { value });
  }

  private static string currentKeyFor(TrackedWindow entry)
  {
    return EditorWindows.GetFileName(entry.CodeWindow) ?? entry.Key;
  }
}
