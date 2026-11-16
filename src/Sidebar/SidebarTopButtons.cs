using System.Collections.Generic;
using TheEditorWasReplaced.Shared;
using UnityEngine;
using UnityEngine.Events;

namespace TheEditorWasReplaced.Sidebar;

internal static class SidebarTopButtons
{
  private const int _topButtonCount = 6;

  private static readonly Color _backgroundColor = new(0.15f, 0.17f, 0.20f);

  private static readonly List<ButtonLayout> _buttons = new();

  internal static void Create(string name, Sprite iconSprite, int index, UnityAction onClick)
  {
    var rect = UiFactory.CreateIconButton(name, SidebarPanel._panel, _backgroundColor, iconSprite, new Vector2(9f, 9f), out var button);
    place(rect, index);
    button.onClick.AddListener(onClick);
    _buttons.Add(new ButtonLayout { Rect = rect, Index = index });
  }

  // the row spreads its buttons across whatever width the panel has now
  internal static void Reflow()
  {
    for (int i = _buttons.Count - 1; i >= 0; i--)
    {
      if (_buttons[i].Rect == null || !_buttons[i].Rect)
        _buttons.RemoveAt(i);
    }
    for (int i = 0; i < _buttons.Count; i++)
      place(_buttons[i].Rect, _buttons[i].Index);
  }

  internal static void Reset()
  {
    _buttons.Clear();
  }

  private static void place(RectTransform rect, int index)
  {
    float buttonSize = SidebarPanel.SearchHeight;
    float spacing = (SidebarPanel.Width - 2 * SidebarPanel.Margin - _topButtonCount * buttonSize) / (_topButtonCount - 1);
    rect.anchorMin = new Vector2(1f, 1f);
    rect.anchorMax = new Vector2(1f, 1f);
    rect.pivot = new Vector2(1f, 0.5f);
    rect.offsetMin = new Vector2(
      -(SidebarPanel.Margin + (index + 1) * buttonSize + index * spacing),
      -(SidebarPanel.HudInset + SidebarPanel.Margin + SidebarPanel.SearchHeight));
    rect.offsetMax = new Vector2(
      -(SidebarPanel.Margin + index * (buttonSize + spacing)),
      -(SidebarPanel.HudInset + SidebarPanel.Margin));
  }

  private struct ButtonLayout
  {
    public RectTransform Rect;

    public int Index;
  }
}
