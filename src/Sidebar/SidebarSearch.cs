using TheEditorWasReplaced.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TheEditorWasReplaced.Sidebar;

internal static class SidebarSearch
{
  private static TMP_InputField _search;

  private static RectTransform _searchRect;

  private static bool _searchVisible = true;

  private static string _lastQuery;

  private static bool _searchRevealedByHotkey;

  internal static bool SearchVisible => _searchVisible;

  internal static bool HasSearchText => !string.IsNullOrEmpty(_lastQuery);

  internal static string Query()
  {
    return _search != null && _search ? _search.text : string.Empty;
  }

  internal static void CreateSearchField()
  {
    var background = new GameObject("TEWR_Search", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
    _searchRect = background;
    background.SetParent(SidebarPanel._panel, false);
    background.anchorMin = new Vector2(0f, 1f);
    background.anchorMax = new Vector2(1f, 1f);
    background.pivot = new Vector2(0.5f, 1f);
    background.offsetMin = new Vector2(SidebarPanel.Margin, -SidebarPanel.HudInset - SidebarPanel.SearchHeight - SidebarPanel.Margin);
    background.offsetMax = new Vector2(-SidebarPanel.Margin, -SidebarPanel.HudInset - SidebarPanel.Margin);
    background.GetComponent<Image>().color = new Color(0.15f, 0.17f, 0.20f);

    _search = background.gameObject.AddComponent<TMP_InputField>();
    _search.textComponent = UiFactory.CreateTmpText(background, "Value", 24, new Color(0.92f, 0.93f, 0.95f), TextAlignmentOptions.MidlineLeft);
    _search.textComponent.rectTransform.offsetMin = new Vector2(14f, 6f);
    _search.textComponent.rectTransform.offsetMax = new Vector2(-14f, -6f);
    var placeholder = UiFactory.CreateTmpText(background, "Placeholder", 24, new Color(0.45f, 0.48f, 0.53f), TextAlignmentOptions.MidlineLeft);
    placeholder.rectTransform.offsetMin = new Vector2(14f, 6f);
    placeholder.rectTransform.offsetMax = new Vector2(-14f, -6f);
    placeholder.text = "Search files...";
    _search.placeholder = placeholder;
    _search.targetGraphic = background.GetComponent<Image>();
    _search.onValueChanged.AddListener(value =>
    {
      if (string.IsNullOrEmpty(value) && Input.GetKeyDown(KeyCode.Escape))
        return;
      _lastQuery = value;
    });
    _search.text = "";
  }

  internal static void FocusSearch()
  {
    if (_search == null || !_search)
      return;
    if (!_searchVisible)
    {
      SetSearchVisible(true);
      _searchRevealedByHotkey = true;
    }
    _search.Select();
    _search.ActivateInputField();
  }

  internal static bool ConsumeSearchReveal()
  {
    if (!_searchRevealedByHotkey)
      return false;
    _searchRevealedByHotkey = false;
    return true;
  }

  internal static void ToggleSearch()
  {
    _searchRevealedByHotkey = false;
    SetSearchVisible(!_searchVisible);
  }

  internal static void SetSearchVisible(bool visible)
  {
    _searchVisible = visible;
    if (!visible)
      _searchRevealedByHotkey = false;
    if (SidebarPanel._panel == null || !SidebarPanel._panel || _searchRect == null)
      return;
    _searchRect.gameObject.SetActive(visible);
    applySearchLayout();
  }

  internal static void ClearSearch()
  {
    _lastQuery = "";
    if (_search == null || !_search)
      return;
    _search.text = "";
    _search.DeactivateInputField();
  }

  internal static void Reset()
  {
    _search = null;
    _searchRect = null;
    _lastQuery = "";
  }

  private static void applySearchLayout()
  {
    if (SidebarPanel._viewportRect == null || _searchRect == null)
      return;
    _searchRect.gameObject.SetActive(_searchVisible);
    float searchSpan = _searchVisible ? SidebarPanel.SearchHeight + SidebarPanel.ButtonRowGap : 0f;
    float searchTop = SidebarPanel.HudInset + SidebarPanel.Margin + SidebarPanel.SearchHeight + SidebarPanel.ButtonRowGap;
    _searchRect.offsetMin = new Vector2(SidebarPanel.Margin, -(searchTop + SidebarPanel.SearchHeight));
    _searchRect.offsetMax = new Vector2(-SidebarPanel.Margin, -searchTop);
    float listTop = searchTop + searchSpan;
    SidebarPanel._viewportRect.offsetMax = new Vector2(SidebarPanel._viewportRect.offsetMax.x, -listTop);
    if (SidebarPanel._trackRect != null)
      SidebarPanel._trackRect.offsetMax = new Vector2(SidebarPanel._trackRect.offsetMax.x, -listTop);
  }
}
