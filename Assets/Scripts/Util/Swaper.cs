using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Swaper : MonoBehaviour
{
    [SerializeField] RectTransform WeaponSet;
    [SerializeField] List<RectTransform> WeaponBacks;
    [SerializeField] List<Image> WeaponIms;
    [SerializeField] int SlideCount = 0;
    bool IsRightNow = false;
    List<int> CurOrder = new List<int>(new int[]{0, 1, 2, 3, 4});


    Vector2[] SlotPos;
    Vector2[] SlotSize;

    private void Awake()
    {
        SlotPos = new Vector2[5]; for (int i = 0; i < 5; i++) SlotPos[i] = WeaponBacks[i].localPosition;
        SlotSize = new Vector2[2] { WeaponBacks[0].sizeDelta, WeaponBacks[2].sizeDelta };
    }

    public void AddImage(Sprite sp)
    {
        //WeaponIm.Add(sp); if (WeaponIm.Count == 1) WeaponIms[CurOrder[2]].sprite = WeaponIm[0];
        //WeaponIms[CurOrder[1]].sprite = WeaponIm[(GameManager.instance.PlayerScript.CurWeaponInd - 1 + WeaponIm.Count) % WeaponIm.Count];
        //WeaponIms[CurOrder[3]].sprite = WeaponIm[(GameManager.instance.PlayerScript.CurWeaponInd + 1) % WeaponIm.Count];
    }
    public void SlideWeapon(bool IsUp)
    {
        SlideCount += IsUp ? 1 : -1;
        if (SliderCor == null && SlideCount != 0) SliderCor = StartCoroutine(Slider());
    }

    int Head = 0;
    int At(int index) => (Head + index) % 5;
    float t = 0;

    Coroutine SliderCor;
    IEnumerator Slider()
    {
        IsRightNow = SlideCount > 0;
        int m, mn;
        int s, e, dir;
        (s, e,dir) = IsRightNow ? (0,4,1) : (1,5,-1);
        while (SlideCount != 0)
        {
            t = 0;
            (m, mn) = IsRightNow ? (At(1),At(2)) : (At(3),At(2));
            while(t < 1)
            {
                t += 0.05f;
                if (t == 0.5f) WeaponBacks[CurOrder[1]].SetAsLastSibling();
                WeaponBacks[m].sizeDelta = Vector2.Lerp(SlotSize[0], SlotSize[1], t);
                WeaponBacks[mn].sizeDelta = Vector2.Lerp(SlotSize[1], SlotSize[0], t);
                for (int l = s; l < e; l++) WeaponBacks[At(l)].localPosition = Vector2.Lerp(SlotPos[l], SlotPos[l + dir], t);
                yield return null;
            }
            Head = (Head + (IsRightNow ? 4 : 1)) % 5;
            SlideCount -=dir;
        }
        //GameManager.instance.PlayerScript.ChangeWeaponEnd();
        SliderCor = null;
    }
}
