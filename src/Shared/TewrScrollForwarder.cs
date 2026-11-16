using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TheEditorWasReplaced.Shared;

// wheel forwarder: TMP_InputField implements IScrollHandler and, on
// multi-line fields, consumes the wheel for its own internal text
// scrolling instead of letting it bubble to the parent ScrollRect. The
// output text carries one of these (deeper in the hierarchy than the
// input field) so the console's ScrollRect actually receives it.
internal sealed class TewrScrollForwarder : MonoBehaviour, IScrollHandler
{
  private ScrollRect _target;

  public void OnScroll(PointerEventData eventData)
  {
    if (_target != null && _target.enabled && _target.gameObject.activeInHierarchy)
      _target.OnScroll(eventData);
  }

  internal static void Attach(GameObject target, ScrollRect scroll)
  {
    if (target == null)
      return;
    var forwarder = target.GetComponent<TewrScrollForwarder>();
    if (forwarder == null)
      forwarder = target.AddComponent<TewrScrollForwarder>();
    forwarder._target = scroll;
  }
}
