using System;
using TMPro;
using UnityEngine;

namespace TheEditorWasReplaced.Shared;

// hover tooltip showing the full text of an ellipsized label; the game's
// Tooltip polls TooltipAccessor on whatever the pointer raycasts
internal sealed class TewrNameTooltip : MonoBehaviour, ITooltipHandler
{
  private const float _delay = 0.4f;

  private TMP_Text _label;

  public TooltipInfo GetTooltipInfo(Action updateCallback)
  {
    var info = _label == null ? null : _label.textInfo;
    // TMP generates only the characters that fit, so fewer mesh characters
    // than text characters means the label is ellipsized
    if (info == null || info.characterCount >= _label.text.Length)
      return null;
    return new TooltipInfo(_label.text, _delay);
  }

  public void TooltipGone()
  {
  }

  internal static void Attach(TMP_Text label)
  {
    if (label == null || label.gameObject.GetComponent<TewrNameTooltip>() != null)
      return;
    var go = label.gameObject;
    go.AddComponent<TewrNameTooltip>()._label = label;
    go.AddComponent<TooltipAccessor>().tooltipHandler = go;
  }
}
