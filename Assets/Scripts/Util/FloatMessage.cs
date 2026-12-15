using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class FloatMessage : MonoBehaviour
{
    Image Im;
    TMP_Text MainText;
    RectTransform ImRect;
    RectTransform ParentRect;
    RectTransform InfRect;
    private void Awake()
    {
        if (GameManager.instance.FloatM == null)
        {
            GameManager.instance.FloatM = this;
            ParentRect = transform.parent.GetComponent<RectTransform>();
            InfRect = GetComponent<RectTransform>();
            MainText = transform.GetChild(1).GetComponent<TMP_Text>();
            Im = transform.GetChild(0).GetComponent<Image>();
            ImRect = Im.rectTransform;
            gameObject.SetActive(false);
        }
        else Destroy(gameObject);
    }

    Vector2 MousePos;
    Vector2 MySize;

    float gap = 12f;
    private void Update()
    {
        UpdatePos();
    }

    void UpdatePos()
    {
        MousePos = Input.mousePosition;
        Vector2 size = ParentRect.rect.size;
        MousePos.x += (MousePos.x + MySize.x * 2 + gap > size.x ? -1 : 1)* (MySize.x + gap);
        MousePos.y += (MousePos.y + MySize.y * 2 + gap > size.y ? -1 : 1) * (MySize.y + gap);
        MousePos.x = Mathf.Clamp(MousePos.x, MySize.x, size.x - MySize.x);
        MousePos.y = Mathf.Clamp(MousePos.y, MySize.y, size.y - MySize.y);

        InfRect.position = MousePos;
    }

    ReserveSystem<int> res = new();

    public int Register()
    {
        return res.Register(0);
    }

    int CurUseInd = -1;

    IEnumerator AutoClosing(float t)
    {
        yield return new WaitForSecondsRealtime(t);
        Close(-1,true);
        ClosingCor = null;
    }

    Coroutine ClosingCor = null;
    public void Init(string Message,int ind = 0, float closingTime = -1,Sprite spr = null)
    {
        MainText.text = Message;
        if (spr != null) 
        { 
            Im.gameObject.SetActive(true); ImRect.sizeDelta = spr.rect.size;
            Im.sprite = spr; 
        } 
        else Im.gameObject.SetActive(false);
        gameObject.SetActive(true); CurUseInd = ind;
        MainText.ForceMeshUpdate();
        LayoutRebuilder.ForceRebuildLayoutImmediate(MainText.rectTransform);
        LayoutRebuilder.ForceRebuildLayoutImmediate(InfRect);
        MySize = InfRect.rect.size * 0.5f;
        UpdatePos();
        if (ClosingCor != null) StopCoroutine(ClosingCor);
        if (closingTime != -1) ClosingCor = StartCoroutine(AutoClosing(closingTime));
        else ClosingCor = null;
    }

    public void Close(int ind, bool MasterKey = false)
    {
        if (!res.Content.ContainsKey(ind) && !MasterKey) return;
        if (CurUseInd == ind || MasterKey)
        {
            CurUseInd = -1;
            if (ClosingCor != null) StopCoroutine(ClosingCor);
            ClosingCor = null;
            gameObject.SetActive(false);
        }
    }
}
