using System;
using UnityEngine;

namespace TheEditorWasReplaced.Shared;

// hover tooltip with fixed text; the game's Tooltip polls TooltipAccessor
// on whatever the pointer raycasts, same as the sidebar's name tooltips
internal sealed class TewrTextTooltip : MonoBehaviour, ITooltipHandler
{
  private const float _delay = 0.4f;

  private string _text;

  internal string Text
  {
    get => _text;
    set => _text = value;
  }

  public TooltipInfo GetTooltipInfo(Action updateCallback)
  {
    return string.IsNullOrEmpty(_text) ? null : new TooltipInfo(_text, _delay);
  }

  public void TooltipGone()
  {
  }

  internal static TewrTextTooltip Attach(GameObject target, string text)
  {
    if (target == null)
      return null;
    var tooltip = target.GetComponent<TewrTextTooltip>();
    if (tooltip == null)
      tooltip = target.AddComponent<TewrTextTooltip>();
    tooltip._text = text;
    if (target.GetComponent<TooltipAccessor>() == null)
      target.AddComponent<TooltipAccessor>().tooltipHandler = target;
    return tooltip;
  }
}
