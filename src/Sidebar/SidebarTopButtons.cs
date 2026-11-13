using TheEditorWasReplaced.Shared;
using UnityEngine;
using UnityEngine.Events;

namespace TheEditorWasReplaced.Sidebar;

internal static class SidebarTopButtons
{
  private const int _topButtonCount = 6;

  private static readonly Color _backgroundColor = new(0.15f, 0.17f, 0.20f);

  internal static void Create(string name, Sprite iconSprite, int index, UnityAction onClick)
  {
    float buttonSize = SidebarPanel.SearchHeight;
    float spacing = (SidebarPanel.Width - 2 * SidebarPanel.Margin - _topButtonCount * buttonSize) / (_topButtonCount - 1);
    var rect = UiFactory.CreateIconButton(name, SidebarPanel._panel, _backgroundColor, iconSprite, new Vector2(9f, 9f), out var button);
    rect.anchorMin = new Vector2(1f, 1f);
    rect.anchorMax = new Vector2(1f, 1f);
    rect.pivot = new Vector2(1f, 0.5f);
    rect.offsetMin = new Vector2(
      -(SidebarPanel.Margin + (index + 1) * buttonSize + index * spacing),
      -(SidebarPanel.HudInset + SidebarPanel.Margin + SidebarPanel.SearchHeight));
    rect.offsetMax = new Vector2(
      -(SidebarPanel.Margin + index * (buttonSize + spacing)),
      -(SidebarPanel.HudInset + SidebarPanel.Margin));
    button.onClick.AddListener(onClick);
  }
}
