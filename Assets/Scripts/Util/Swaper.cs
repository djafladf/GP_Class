using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Swaper : MonoBehaviour
{
    [SerializeField] List<RectTransform> Backs;
    List<Image> Ims = new();
    [SerializeField] int SlideCount = 0;
    

    Vector2[] SlotPos;
    Vector2[] SlotSize;

    int sc, sI;

    private void Awake()
    {
        SlotPos = new Vector2[5]; for (int i = 0; i < 5; i++) SlotPos[i] = Backs[i].localPosition;
        SlotSize = new Vector2[2] { Backs[0].sizeDelta, Backs[2].sizeDelta };
        foreach (var j in Backs) Ims.Add(j.GetComponent<Image>());
        gameObject.SetActive(false);
    }

    //IReadOnlyList<Sprite> getter;

    //public void Init(Transform at, List<Sprite> refSet, int StIndex, Action<int> ef = null, Action<int> ed = null, bool On = false)
    //{
    //    sc = refSet.Count; transform.position = at.position; sI = StIndex;
    //    getter = refSet;
    //    ChangeEffectFunc = ef; ChangeEndFunc = ed;
    //    Ims[At(1)].sprite = getter[(sI + sc - 1) % sc]; Ims[At(2)].sprite = getter[sI]; Ims[At(3)].sprite = getter[(sI + 1) % sc];
    //    if (On) GOn();
    //}
    Func<int, Sprite> getter;
    public void Init(Func<int,Sprite> fc, int ct, int StIndex, Action<int> ef = null, Action<int,Sprite> ed = null)
    {
        sc = ct; sI = StIndex;
        if (ct == 0) return;
        getter = fc;
        ChangeEffectFunc = ef; ChangeEndFunc = ed;
        Ims[At(1)].sprite = getter((sI + sc - 1) % sc); Ims[At(2)].sprite = getter(sI); Ims[At(3)].sprite = getter((sI + 1) % sc);
    }

    public void Slide(bool IsUp)
    {
        if(!gameObject.activeSelf) return;
        SlideCount += IsUp ? 1 : -1;
        if (SliderCor == null && SlideCount != 0) SliderCor = StartCoroutine(Slider());
    }

    public void AutoClose()
    {
        ChangeEndFunc?.Invoke(sI,getter(sI));
        gameObject.SetActive(false);
    }
    public bool GOn()
    {
        if (sc == 0) return false;
        gameObject.SetActive(true);
        Invoke("AutoClose", 2);
        return true;
    }

    int Head = 0;
    int At(int index) => (Head + index) % 5;
    float t = 0;

    Action<int> ChangeEffectFunc;
    Action<int,Sprite> ChangeEndFunc;

    Coroutine SliderCor;
    IEnumerator Slider()
    {
        CancelInvoke();
        int m, mn;
        int s, e, dir;
        bool IsRightNow = false;
        while (SlideCount != 0)
        {
            IsRightNow = SlideCount > 0;
            t = 0;
            (s, e, dir,m,mn) = IsRightNow ? (0, 4, 1, At(1), At(2)) : (1, 5, -1, At(3), At(2));
            Ims[At(s * 4)].sprite = getter((sI + sc - 2 * dir)% sc);
            while(t < 1)
            {
                t += 0.05f;
                if (t == 0.5f) Backs[m].SetAsLastSibling();
                Backs[m].sizeDelta = Vector2.Lerp(SlotSize[0], SlotSize[1], t);
                Backs[mn].sizeDelta = Vector2.Lerp(SlotSize[1], SlotSize[0], t);
                for (int l = s; l < e; l++) Backs[At(l)].localPosition = Vector2.Lerp(SlotPos[l], SlotPos[l + dir], t);
                yield return null;
            }
            Head = (Head + (IsRightNow ? 4 : 1)) % 5;
            SlideCount -=dir; sI = (sI + sc - dir) % sc;
            ChangeEffectFunc?.Invoke(sI);
        }
        SliderCor = null;
        Invoke("AutoClose",1);
    }
}
