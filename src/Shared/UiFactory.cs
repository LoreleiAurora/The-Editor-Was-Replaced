using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TheEditorWasReplaced.Shared;

internal static class UiFactory
{
  public static TextMeshProUGUI CreateTmpText(RectTransform parent, string name, float fontSize, Color color, TextAlignmentOptions alignment)
  {
    var text = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
    text.transform.SetParent(parent, false);
    text.rectTransform.anchorMin = Vector2.zero;
    text.rectTransform.anchorMax = Vector2.one;
    text.rectTransform.offsetMin = Vector2.zero;
    text.rectTransform.offsetMax = Vector2.zero;
    text.fontSize = fontSize;
    text.alignment = alignment;
    text.color = color;
    text.richText = false;
    return text;
  }

  public static Image CreateIcon(RectTransform parent, string name, Sprite sprite, Color color, float size, Vector2 position)
  {
    var icon = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
    icon.transform.SetParent(parent, false);
    icon.sprite = sprite;
    icon.color = color;
    icon.raycastTarget = false;
    icon.preserveAspect = true;
    icon.rectTransform.anchorMin = new Vector2(0f, 0.5f);
    icon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
    icon.rectTransform.pivot = new Vector2(0.5f, 0.5f);
    icon.rectTransform.sizeDelta = new Vector2(size, size);
    icon.rectTransform.anchoredPosition = position;
    return icon;
  }

  public static RectTransform CreateIconButton(string name, Transform parent, Color backgroundColor, Sprite iconSprite, Vector2 iconInset, out Button button)
  {
    var rect = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button)).GetComponent<RectTransform>();
    rect.transform.SetParent(parent, false);
    var background = rect.GetComponent<Image>();
    background.color = backgroundColor;
    var icon = new GameObject("Icon", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
    icon.transform.SetParent(rect, false);
    icon.sprite = iconSprite;
    icon.color = Color.white;
    icon.raycastTarget = false;
    icon.preserveAspect = true;
    icon.rectTransform.anchorMin = Vector2.zero;
    icon.rectTransform.anchorMax = Vector2.one;
    icon.rectTransform.offsetMin = iconInset;
    icon.rectTransform.offsetMax = -iconInset;
    button = rect.GetComponent<Button>();
    button.targetGraphic = background;
    return rect;
  }
}
