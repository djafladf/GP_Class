using UnityEngine;
using UnityEngine.EventSystems;

public class EventButton : Buttons
{
    [SerializeField] UnityEngine.Events.UnityEvent ClickEvent;
    [SerializeField] UnityEngine.Events.UnityEvent OnEvent;
    [SerializeField] UnityEngine.Events.UnityEvent OffEvent;

    protected override void Click(PointerEventData Data)
    {
        ClickEvent?.Invoke();
    }

    protected override void OnPointer(PointerEventData data)
    {
        OnEvent?.Invoke();
    }
    protected override void OutPointer(PointerEventData data)
    {
        OffEvent?.Invoke();
    }
}
