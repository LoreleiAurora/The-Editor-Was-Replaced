using System.Linq;
using TheEditorWasReplaced.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TheEditorWasReplaced.Windows;

internal static class WindowChrome
{
  internal static void Apply(TrackedWindow entry)
  {
    var codeWindow = entry.CodeWindow;
    var button = codeWindow.GetComponentsInChildren<Button>(true)
      .FirstOrDefault(b => b.name == "DeleteButton");
    if (button == null)
      return;
    var deleteRect = (RectTransform)button.transform;
    if (deleteRect.parent.Find("TEWR_HideButton") != null)
      return;
    var imageSlot = deleteRect.Find("Image")?.GetComponent<Image>();
    if (imageSlot != null && (imageSlot.sprite == null || imageSlot.sprite.name != "TEWR_Trash"))
    {
      button.transform.Find("TextTitle")?.gameObject.SetActive(false);
      imageSlot.sprite = ModIcons.TrashSprite(((RectTransform)imageSlot.transform).rect.height);
      imageSlot.type = Image.Type.Simple;
      imageSlot.preserveAspect = true;
      imageSlot.color = Color.white;
      imageSlot.raycastTarget = false;
    }

    var originalPosition = deleteRect.anchoredPosition;
    float shift = deleteRect.sizeDelta.x + 12f;
    var minimize = codeWindow.GetComponentsInChildren<Button>(true)
      .FirstOrDefault(b => b.name == "MinimizeButton");
    if (minimize != null)
      ((RectTransform)minimize.transform).anchoredPosition -= new Vector2(shift, 0f);
    deleteRect.anchoredPosition -= new Vector2(shift, 0f);

    var key = entry.Key;
    var titleField = codeWindow.GetComponentInChildren<TMP_InputField>(true);
    if (titleField != null && titleField.name == "FileNameText")
      titleField.characterLimit = 60;
    var hideGo = Object.Instantiate(button.gameObject, deleteRect.parent);
    hideGo.name = "TEWR_HideButton";
    var hideRect = (RectTransform)hideGo.transform;
    hideRect.anchoredPosition = originalPosition;
    var hideImageSlot = hideGo.transform.Find("Image")?.GetComponent<Image>();
    if (hideImageSlot != null)
      hideImageSlot.sprite = ModIcons.XMarkSprite(((RectTransform)hideImageSlot.transform).rect.height);
    var hideButton = hideGo.GetComponent<Button>();
    hideButton.onClick = new Button.ButtonClickedEvent();
    hideButton.onClick.AddListener(() => EditorWindows.TryHide(key));
    var hideColored = hideGo.GetComponent<ColoredButton>();
    if (hideColored != null)
      hideColored.SetTooltipDescription("button_tooltip_close_docs");
  }
}
