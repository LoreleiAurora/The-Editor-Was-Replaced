using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TheEditorWasReplaced.Shared;

// drag-to-resize edge shared by the sidebar and the output bar: shows a
// subtle highlight while hovered or dragged and delegates the resize math
// to the owner through callbacks
internal sealed class TewrResizeHandle : MonoBehaviour,
  IPointerEnterHandler, IPointerExitHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
{
  private static readonly Color _idleColor = new(1f, 1f, 1f, 0f);

  private static readonly Color _hoverColor = new(1f, 1f, 1f, 0.18f);

  private static readonly Color _dragColor = new(1f, 1f, 1f, 0.30f);

  private Image _image;

  private bool _hot;

  private Action<PointerEventData> _onBegin;

  private Action<PointerEventData> _onUpdate;

  private Action _onEnd;

  private void Awake()
  {
    _image = GetComponent<Image>();
    _image.color = _idleColor;
  }

  public void OnPointerEnter(PointerEventData eventData)
  {
    _hot = true;
    _image.color = _hoverColor;
  }

  public void OnPointerExit(PointerEventData eventData)
  {
    _hot = false;
    _image.color = _idleColor;
  }

  public void OnBeginDrag(PointerEventData eventData)
  {
    _image.color = _dragColor;
    _onBegin?.Invoke(eventData);
  }

  public void OnDrag(PointerEventData eventData)
  {
    _onUpdate?.Invoke(eventData);
  }

  public void OnEndDrag(PointerEventData eventData)
  {
    _image.color = _hot ? _hoverColor : _idleColor;
    _onEnd?.Invoke();
  }

  internal static TewrResizeHandle Attach(
    GameObject target, Action<PointerEventData> onBegin, Action<PointerEventData> onUpdate, Action onEnd)
  {
    if (target == null)
      return null;
    var handle = target.GetComponent<TewrResizeHandle>();
    if (handle == null)
      handle = target.AddComponent<TewrResizeHandle>();
    handle._onBegin = onBegin;
    handle._onUpdate = onUpdate;
    handle._onEnd = onEnd;
    return handle;
  }
}
