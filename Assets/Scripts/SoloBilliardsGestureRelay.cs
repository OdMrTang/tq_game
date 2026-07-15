using System;
using UnityEngine;
using UnityEngine.EventSystems;

public sealed class SoloBilliardsGestureRelay : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler, IPointerClickHandler
{
    public Action<PointerEventData> pointerDown;
    public Action<PointerEventData> pointerUp;
    public Action<PointerEventData> pointerDrag;
    public Action<PointerEventData> pointerClick;

    public void OnPointerDown(PointerEventData eventData)
    {
        pointerDown?.Invoke(eventData);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        pointerUp?.Invoke(eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        pointerDrag?.Invoke(eventData);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        pointerClick?.Invoke(eventData);
    }
}
