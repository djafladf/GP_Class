using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using pe = UnityEngine.EventSystems.PointerEventData;

public class Inventory : MonoBehaviour
{
    [SerializeField] Transform Slt;
    GameObject[] Slots = new GameObject[28];
    Image[] Ri, Li, Ami, Ari, Iti;
    int[] dp = new int[] { 0, 5, 10, 14, 18, 28 };
    private void Awake()
    {
        
        int c = 0,dc = 1;
        for(int i = 1; i <=5; i++)
        {
            var t = transform.GetChild(i);
            int l = t.childCount;
            for (int j = 0; j < l; j++)   Slots[dp[i-1] + j] = t.GetChild(j).gameObject;
        }
        foreach(var j in Slots)
        {
            if (c >= dp[dc]) dc++;
            if (!j.TryGetComponent<EventTrigger>(out var et)) et = j.AddComponent<EventTrigger>();
            EventUtil<(int, int)>.ButtonInit(et,OnM,OffM, ClickM,(dc-1,c - dp[dc-1]));
            c++;
        }
        gameObject.SetActive(false);
    }

    public void OnM(pe d,(int,int) ind)
    {
        var (r, c) = ind;
        if (!Slt.gameObject.activeInHierarchy) Slt.gameObject.SetActive(true);
        Slt.position = Slots[dp[r] + c].transform.position;
    }
    public void OffM(pe d,(int,int) ind) 
    { 
    }
    public void ClickM(pe d,(int,int) ind)
    {

    }

    

    private void OnEnable()
    {
        Slt.gameObject.SetActive(false);
    }
}
