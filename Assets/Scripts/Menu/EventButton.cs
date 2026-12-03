using UnityEngine;
using UnityEngine.EventSystems;

public class EventButton : Buttons
{
    [SerializeField] UnityEngine.Events.UnityEvent ClickEvent;
    [SerializeField] UnityEngine.Events.UnityEvent OnEvent;
    [SerializeField] UnityEngine.Events.UnityEvent OffEvent;

    public bool AutoOn = true;
    public int SpriteType = -1;
    public void OffButton() => ET.enabled = false;
    public void OnButton() => ET.enabled = true;

    UnityEngine.UI.Image image;

    protected override void Awake()
    {
        base.Awake();
        image = GetComponent<UnityEngine.UI.Image>();
    }
    private void OnEnable()
    {
        ET.enabled = AutoOn;
    }

    protected override void Click(PointerEventData Data)
    {
        ClickEvent?.Invoke();
    }

    protected override void OnPointer(PointerEventData data)
    {
        OnEvent?.Invoke();
        if(SpriteType >= 0) image.sprite = GameManager.instance.Data.ButtonSet[SpriteType].List[1];
    }
    protected override void OutPointer(PointerEventData data)
    {
        OffEvent?.Invoke();
        if (SpriteType >= 0) image.sprite = GameManager.instance.Data.ButtonSet[SpriteType].List[0];
    }
}
