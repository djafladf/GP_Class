using System.Collections.Generic;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class Tabs : MonoBehaviour
{
    [SerializeField] List<Image> TabImages;     // By Two
    [SerializeField] List<TMP_Text> TabText;
    [SerializeField] List<GameObject> TargetObjects;
    [SerializeField] Transform Selector;
    [SerializeField] List<UnityEvent<GameObject>> ToggleOnEvent = new();
    [SerializeField] List<UnityEvent<GameObject>> ToggleOffEvent = new();
    [SerializeField] int MaxTab;
    [SerializeField] bool ToggleType = true;
    [SerializeField] bool NeedQuit = false;

    int CurOpen = -1;

    Color One;
    Color Two;

    private void Awake()
    {
        if(TabImages.Count == 0)
        {
            if (ToggleOnEvent.Count == 0) ToggleOnEvent.Add(null);
            if (ToggleOffEvent.Count == 0) ToggleOffEvent.Add(null);
            for(int i = 0; i <MaxTab; i++)
            {
                var t = transform.GetChild(i);
                TabImages.Add(t.GetComponent<Image>());TabImages.Add(t.GetChild(0).GetComponent<Image>());
                TabText.Add(t.GetChild(1).GetComponent<TMP_Text>());
                if(!t.TryGetComponent<EventTrigger>(out var et)) { et = t.AddComponent<EventTrigger>(); }
                EventUtil<int>.ButtonInit(et, PointOn, PointOff, Toggle,i);
                if (ToggleOnEvent.Count <= i) ToggleOnEvent.Add(ToggleOnEvent[i - 1]);
                if (ToggleOffEvent.Count <= i) ToggleOffEvent.Add(ToggleOffEvent[i - 1]);
            }
        }
        One = GameManager.instance.Data.ColorSet[0].List[0]; Two = GameManager.instance.Data.ColorSet[0].List[1];
        CurOpen = -1;
        for (int i = 0; i < MaxTab; i++) PointOff(null, i);
        if(NeedQuit)gameObject.SetActive(false);
    }

    public void Toggle(PointerEventData dt,int ind)
    {
        if (CurOpen != -1)
        {
            if (TargetObjects[CurOpen] != null) ToggleOffEvent[CurOpen]?.Invoke(TargetObjects[CurOpen]);
            TabImages[2 * CurOpen].raycastTarget = true; TabImages[2 * CurOpen].color = Color.gray; TabImages[2 * CurOpen + 1].color = Two; 
            TabText[CurOpen].color = Two;
        }
        
        CurOpen = ind;
        if (ToggleType) TabImages[2 * CurOpen].raycastTarget = false;
        if (TargetObjects[ind] != null)
        {
            //TargetObjects[ind].SetActive(true);
            ToggleOnEvent[CurOpen]?.Invoke(TargetObjects[ind]);
        }
    }
    int Ons = -1;
    public void PointOn(PointerEventData dt,int ind)
    {
        if (ToggleType && ind == CurOpen) return;
        Ons = ind;
        if (Selector != null) { Selector.position = TabImages[2 * ind].transform.position; Selector.gameObject.SetActive(true); }
        TabImages[2 * ind].color = Color.white; TabImages[2 * ind + 1].color = One; 
        if(TabText[ind] != null) TabText[ind].color = One;
    }

    public void PointOff(PointerEventData dt,int ind)
    {
       if (ToggleType && ind == CurOpen) return;
       TabImages[2 * ind].color = Color.gray; TabImages[2 * ind + 1].color = Two;
       if (TabText[ind] != null) TabText[ind].color = Two;
    }
    private void OnDisable()
    {
        Selector.gameObject.SetActive(false);
        int t = CurOpen; CurOpen = -1; Ons = -1;
        if (t != -1) { PointOff(null, t); TabImages[t * 2].raycastTarget = true; }
        if (Ons != -1) PointOff(null, Ons);
        
        //GameManager.instance.FloatM.Close(-1, true);
    }
}
