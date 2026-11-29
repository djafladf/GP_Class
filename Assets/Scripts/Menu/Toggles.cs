using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class Toggles : MonoBehaviour
{
    [SerializeField] UnityEvent<int> toggleEvent;
    [SerializeField] List<Image> TIm;
    int CurSelected = -1;

    public void Init(int ind)
    {
        Toggle(ind);
    }

    public void Toggle(int ind)
    {
        if (ind == CurSelected) return;
        if(CurSelected != -1) TIm[CurSelected].sprite = GameManager.instance.Setting.TogImageSet[0];
        TIm[ind].sprite = GameManager.instance.Setting.TogImageSet[1];
        CurSelected = ind;
    }
}
