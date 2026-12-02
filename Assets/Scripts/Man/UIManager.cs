using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DefaultExecutionOrder(-800)]
public class UIManager : MonoBehaviour
{
    [Header("Normal Setting")]
    [SerializeField] TMP_Text InteractText;
    [SerializeField] TMP_Text Ascending;
    [SerializeField] Blurring AscendingOption;

    [SerializeField] GameObject PlayUI;
    [SerializeField] GameObject RestUI;

    [HideInInspector] public int CurScore = 0;
    private void Awake()
    {
        GameManager.instance.UI = this;
        InteractKey = GameManager.instance.Setting.PathToHuman(ref GameManager.GStat.KeyBindings[10]);
        RWeapon.Add(GameManager.instance.Data.Weapon[0]);
    }

    private void Start()
    {
        
        GameManager.instance.Player.gameObject.SetActive(true);
        GameManager.PStat.UpdateStat();
        LevelUpSetting(true);
        Hex[0].BuildMesh(); Hex[1].BuildMesh();
        
        for(int i = 0; i < 3; i++)
        {
            RStat[i] = (i == 0 ? 500f : 100f) / GameManager.PStat.RealStat[i];
            float x = (i == 0 ? 0.4f : 2f) * GameManager.PStat.RealStat[i];
            BarBack[i].rectTransform.sizeDelta = new Vector2(x, 35f);
            Bars[2 * i].rectTransform.sizeDelta = Bars[2 * i + 1].rectTransform.sizeDelta = new Vector2(x - 10f, 25f);
        }
    }

    #region Weapon
    [Header("Weapon Settings")]

    [HideInInspector] public List<ItemInfo<Weapon>> RWeapon = new();
    [HideInInspector] public List<ItemInfo<Weapon>> LWeapon = new();

    #region slider
    // 여기는 예전에 만들던거에서 가져온 슬라이더 시스템인대 수정해서 나중에 적용할꺼임
    public List<Sprite> WeaponIm;
    [SerializeField] RectTransform WeaponSet;
    [SerializeField] List<RectTransform> WeaponBacks;
    [SerializeField] List<Image> WeaponIms;
    [SerializeField] int SlideCount = 0;
    bool IsRightNow = false;
    WaitForSeconds SlideWait = new WaitForSeconds(0.001f);

    [SerializeField] List<int> CurOrder = new List<int>(new int[]{ 0, 1, 2, 3, 4 });


    public void AddWeaponImage(Sprite sp)
    {
        WeaponIm.Add(sp); if (WeaponIm.Count == 1) WeaponIms[CurOrder[2]].sprite = WeaponIm[0];
        //WeaponIms[CurOrder[1]].sprite = WeaponIm[(GameManager.instance.PlayerScript.CurWeaponInd - 1 + WeaponIm.Count) % WeaponIm.Count];
        //WeaponIms[CurOrder[3]].sprite = WeaponIm[(GameManager.instance.PlayerScript.CurWeaponInd + 1) % WeaponIm.Count];
    }
    public void SlideWeapon(bool IsUp)
    {
        if (SlideCount != 0 && IsUp != IsRightNow) { SlideCount = 0; }
        SlideCount++; IsRightNow = IsUp;
        if (SliderCor == null) SliderCor = StartCoroutine(Slider());
    }

    Coroutine SliderCor;
    IEnumerator Slider()
    {
        int cnt;
        while (SlideCount>0)
        {
            if (IsRightNow)
            {
                //WeaponIms[CurOrder[0]].sprite = WeaponIm[(GameManager.instance.PlayerScript.CurWeaponInd - 2 + WeaponIm.Count*2) % WeaponIm.Count];
                cnt = CurOrder[4]; CurOrder.RemoveAt(4);
                for (int i = 0; i < 20; i++)
                {
                    if (i == 10) WeaponBacks[CurOrder[1]].SetAsLastSibling();
                    WeaponBacks[CurOrder[1]].sizeDelta = new Vector2(100 + i, 100 + i);
                    WeaponBacks[CurOrder[2]].sizeDelta = new Vector2(120 - i, 120 - i);
                    for (int l = 0; l < 4; l++) WeaponBacks[CurOrder[l]].anchoredPosition += new Vector2(5, 0);
                    yield return SlideWait;
                }
                CurOrder.Insert(0, cnt); WeaponBacks[cnt].localPosition = new Vector2(-200, 0);
                GameManager.instance.PlayerScript.ChangeWeapon(-1);
            }
            else
            {
                //WeaponIms[CurOrder[4]].sprite = WeaponIm[(GameManager.instance.PlayerScript.CurWeaponInd + 2) % WeaponIm.Count];
                cnt = CurOrder[0]; CurOrder.RemoveAt(0);
                for (int i = 0; i < 20; i++)
                {
                    if (i == 10) WeaponBacks[CurOrder[2]].SetAsLastSibling();
                    WeaponBacks[CurOrder[2]].sizeDelta = new Vector2(100 + i, 100 + i);
                    WeaponBacks[CurOrder[1]].sizeDelta = new Vector2(120 - i, 120 - i);
                    for (int l = 0; l < 4; l++) WeaponBacks[CurOrder[l]].anchoredPosition += new Vector2(-5, 0);

                    yield return SlideWait;
                }
                CurOrder.Add(cnt); WeaponBacks[cnt].localPosition = new Vector2(200, 0);
                GameManager.instance.PlayerScript.ChangeWeapon(1);
            }

            SlideCount--;
        }
        GameManager.instance.PlayerScript.ChangeWeaponEnd();
        SliderCor = null;
    }
    #endregion
    #endregion
    #region ETC
    [Header("ETC")]
    [SerializeField] GameObject Fader;
    [SerializeField] Material FaderMat;
    public void FadeInOut(int isin = 0,int t = 2)
    {
        FaderMat.SetFloat("_Start",Time.time);
        FaderMat.SetFloat("_In",isin);
        FaderMat.SetFloat("_To",t);
        if (isin == 0) Fader.gameObject.SetActive(true);
        else Invoke("OffFader", t);
    }

    void OffFader()
    {
        Fader.gameObject.SetActive(false);
    }

    public void ToggleInUI(bool OnOff)
    {
        PlayUI.SetActive(OnOff);
    }
    public void ToggleRest(bool OnOff)
    {
        RestUI.SetActive(OnOff);
    }

    [Header("About Level Up")]
    [SerializeField] GameObject StatUi;
    [SerializeField] GameObject LuUi;
    [SerializeField] RectTransform[] StatPins;
    [SerializeField] HexMaker[] Hex;
    [SerializeField] TMP_Text[] StatTexts;
    // HP, FP, Sta, Wei, Poi, Spee, AttackR12L12, Def
    [SerializeField] TMP_Text[] AfterTexts;
    [SerializeField] TMP_Text[] BeforeTexts;
    // Norm, pl, min
    [SerializeField] Color[] StatColor;

    PlayerStatus AfStat = new();

    public void LevelUpSetting(bool IsInit = false)
    {
        for (int i = 0; i < 6; i++)
        {
            StatTexts[2 * i].text = $"{GameManager.PStat.Stats[i]}"; StatTexts[2 * i + 1].text = $"{GameManager.PStat.Stats[i]}";
            Hex[0].UpdateVert(i, AfStat.Stats[i] + 1);
            StatPins[i].localPosition = Hex[1].UpdateVert(i, AfStat.Stats[i] + 1);
        }
        AfStat.Copy(ref GameManager.PStat);
        for (int i = 0; i < 10; i++) UpdateStat(i, true);
        AfterTexts[18].text = $"{GameManager.PStat.LConst}";
        BeforeTexts[18].text = AfterTexts[19].text = $"{GameManager.PStat.Money}";
        BeforeTexts[19].text = AfterTexts[20].text = $"{GameManager.PStat.lv}";

        if (!IsInit) { StatUi.SetActive(true); LuUi.SetActive(true); }
    }
    public void OnStatUI()
    {
        for(int i = 0; i < 9; i++) { if (GameManager.PStat.RealStat[i] != AfStat.RealStat[i]) { AfStat.RealStat[i] = GameManager.PStat.RealStat[i]; UpdateStat(i); } }
        AfterTexts[19].text = $"{GameManager.PStat.Money}";
        UpdateStat(9); LuUi.SetActive(false);
    }

    public void RevelUpSetting(GameObject n)
    {
        GameManager.instance.PlayerScript.Greating();
        GameManager.instance.Data.Theresia.Greating();
    }

    public void UpdateStat(int j, bool apply = false)
    {
        if (j <= 5)
        {
            string text = "";
            if (j == 5) text = string.Format("{0:f2}",AfStat.RealStat[j]);
            else text = $"{Mathf.FloorToInt(AfStat.RealStat[j])}"; // Normal Field

            AfterTexts[j].text = text;
            if (apply)
            {
                BeforeTexts[j].text = text;
                AfterTexts[j].color = StatColor[0];
            }
            else
            {
                if (AfStat.RealStat[j] < GameManager.PStat.RealStat[j]) AfterTexts[j].color = StatColor[2];
                else if (AfStat.RealStat[j] == GameManager.PStat.RealStat[j]) AfterTexts[j].color = StatColor[0];
                else AfterTexts[j].color = StatColor[1];
            }
        }
        // 공격 : 6,7,8,9,10,11 R1,R2,
        // 방어 : 12,13,14,15,16,17
        else if (j <= 8) // Defense Field
        {
        } 
        else if (j <= 10) // Attack Field
        {
            int indt,i;
            float a, b;
            for(i = 0; i < RWeapon.Count; i++)
            {
                indt = 6 + i;
                a = RWeapon[i].Asset.Stat((AfStat.RealStat[9], AfStat.RealStat[10], RWeapon[i].lv));
                b = RWeapon[i].Asset.Stat((GameManager.PStat.RealStat[9], GameManager.PStat.RealStat[10], RWeapon[i].lv));
                AfterTexts[indt].text = $"{Mathf.FloorToInt(a)}";
                if (apply)
                {
                    BeforeTexts[indt].text = AfterTexts[indt].text;
                    AfterTexts[indt].color = StatColor[0];
                }
                else
                {
                    if (a > b) AfterTexts[indt].color = StatColor[1];
                    else if (a < b) AfterTexts[indt].color = StatColor[2];
                    else AfterTexts[indt].color = StatColor[0];
                }
            }
            for (i = 0; i < LWeapon.Count; i++)
            {
                indt = 9 + i;
                a = LWeapon[i].Asset.Stat((AfStat.RealStat[9], AfStat.RealStat[10], LWeapon[i].lv));
                b = LWeapon[i].Asset.Stat((GameManager.PStat.RealStat[9], GameManager.PStat.RealStat[10], LWeapon[i].lv));
                AfterTexts[indt].text = $"{Mathf.FloorToInt(a)}";
                if (apply)
                {
                    BeforeTexts[indt].text = AfterTexts[indt].text;
                    AfterTexts[indt].color = StatColor[0];
                }
                else
                {
                    if (a > b) AfterTexts[indt].color = StatColor[1];
                    else if (a < b) AfterTexts[indt].color = StatColor[2];
                    else AfterTexts[indt].color = StatColor[0];
                }
            }
        }
    }

    public void StatLevelUp(int ids)
    {
        int id1 = Mathf.Abs(ids) - 1; int id2 = 2 * id1 + 1;
        AfStat.Stats[id1] = Mathf.Clamp(AfStat.Stats[id1] + MathUtil.Sign(ids), GameManager.PStat.Stats[id1], 99);
        StatTexts[id2].text = $"{AfStat.Stats[id1]}";
        int cgs = AfStat.Stats[id1] - GameManager.PStat.Stats[id1];
        if (cgs == 1) StatTexts[id2].color = StatColor[1];
        else if (cgs == -1) StatTexts[id2].color = StatColor[2];
        else if (cgs == 0) StatTexts[id2].color = StatColor[0];
        StatPins[id1].localPosition = Hex[1].UpdateVert(id1, AfStat.Stats[id1]+1);
        Hex[1].BuildMesh();

        AfStat.UpdateStat(id1);
        foreach (var j in GameManager.PStat.Affect[id1]) UpdateStat(j);
    }

    [SerializeField] List<Texture2D> BlackTexs;
    [SerializeField] Material BlackMat;
    [SerializeField] GameObject BlackImage;
    public void ShowBlackImage(int i,float AutoEnd = 7)
    {
        BlackImage.gameObject.SetActive(true);
        BlackMat.SetFloat("_Start", Time.time);
        BlackMat.SetFloat("_Fadeout", AutoEnd);
        BlackMat.SetTexture("_Tex", BlackTexs[i]);
    }
    public void OffBlackImage()
    {
        BlackImage.gameObject.SetActive(false);
    }

    #region Combo
    [SerializeField] TMP_Text[] ComboTex;
    [SerializeField] GameObject[] ComboObjs;
    int ComboACount = 1;
    bool AllowSameAct = true;
    public LinkedList<CurveState> ComboStats = new();
    Coroutine ComboCor = null;
    public CurveState GetNextCombo() { if (ComboStats.Count == 0) return CurveState.none; else return ComboStats.First.Value; }
    public void SetSame(int boo) { AllowSameAct = boo == 0; GameManager.GStat.SameNext = AllowSameAct; }
    public void SetCount(Vector3 count) { ComboACount = (int)count.x ; GameManager.GStat.NextAble = ComboACount; }
    public void ClearCombo()
    {
        if(ComboCor != null) StopCoroutine(ComboCor);
        foreach (var j in ComboObjs) j.SetActive(false);
        ComboStats.Clear();
    }
    public int ComboAdd(ref CurveState curCS, CurveState add)
    {
        if (ComboStats.Count >= ComboACount) return 0;
        if (ComboStats.Count == 0) { if (curCS == add && !AllowSameAct) return 0; }
        else if (ComboStats.Last.Value == add && !AllowSameAct) return 0;
        ComboStats.AddFirst(add);
        ComboObjs[ComboStats.Count - 1].SetActive(true);
        ComboTex[ComboStats.Count - 1].text = add.ToString();
        return 2;
    }
    public CurveState ComboConsume()
    {
        if(ComboStats.Count == 0) return CurveState.none;
        ComboObjs[ComboStats.Count-1].SetActive(false);
        var t = ComboStats.First.Value; ComboStats.RemoveFirst();
        if (ComboCor == null) ComboCor = StartCoroutine(ComboCoroutine());
        return t;
    }
    IEnumerator ComboCoroutine()
    {
        int i, l;
        for(i = 0; i < 10; i++)
        {
            for(l = 0; l < ComboStats.Count; l++)
            {
                ComboObjs[l].transform.localPosition = new Vector3(17.5f + l * 87.5f - i * 8.75f, 0, 0);
            }
            yield return GameManager.MinSeconds;
        }           
        ComboCor = null;
    }
    #endregion

    #region Interact
    ReserveSystem<(Action<System.Object>, String)> Interact = new();

    public int RegisterInteract(Action<System.Object> InteractAct,string Text = null)
    {
        int t = Interact.Register((InteractAct, Text));
        UpdateInteractText();
        return t;
    }
    public bool CancleInteract(int _ticket)
    {
        if(!Interact.CancleInteract(_ticket)) return false;
        UpdateInteractText();
        return true;
    }

    public void InteractFunc(System.Object T = null, int RemoveType = 0)
    {
        if (!Interact.TryUse(out var act,RemoveType)) return;
        UpdateInteractText();
        act.Item1?.Invoke(T);
    }

    string InteractKey;
    public void UpdateInteractKey(string t) { InteractKey = t; }
    void UpdateInteractText()
    {
        if (!Interact.First(out var data) || data.Item2 == null)
        {
            InteractText.gameObject.SetActive(false);
            return;
        }

        InteractText.gameObject.SetActive(true);
        InteractText.text = $"<sprite name={InteractKey}> {data.Item2}";
    }
    #endregion
    public void ShowAscending(string text, float time, Action act = null)
    {
        AscendingOption.Setting(time,text: text, AfterAction: act);
        Ascending.gameObject.SetActive(true);
    }

    #region BarStat
    [SerializeField] List<Image> BarBack;
    [SerializeField] List<Image> Bars; // 0,1 : HP.  2,3 : FP. 4,5 : Sta
    float[] RStat = new float[3];
    Coroutine[] BarCols = { null,null,null };
    float[] BarRefresh = { 0, 0, 0 };
    IEnumerator BarSet(int type)
    {
        // 1.5초뒤 Setting
        while (BarRefresh[type] > 0)
        {
            BarRefresh[type] -= 0.1f; yield return GameManager.DotOne;
        }
        BarRefresh[type] = 0;

        int i = type * 2, ii = type * 2 + 1;
        while (Bars[i].fillAmount < Bars[ii].fillAmount)
        {
            Bars[ii].fillAmount -= Time.deltaTime * RStat[type];
            yield return null;
        }
        Bars[ii].fillAmount = Bars[i].fillAmount;
        BarCols[type] = null;
        if(type == 2)
        {
            if(StaFill != null) StopCoroutine(StaFill);
            StaFill = StartCoroutine(StaminaFill());
        }
    }
    Coroutine StaFill = null;
    IEnumerator StaminaFill()
    {
        float cf = 0;
        yield return GameManager.OneSec;
        while (Bars[4].fillAmount < 1)
        {
            yield return null;
            cf = Time.deltaTime * 0.5f;
            GameManager.instance.PlayerScript.HealSta(cf * 100);
            cf *= RStat[1];
            Bars[4].fillAmount += cf;
            Bars[5].fillAmount += cf;
            
        }
        Bars[4].fillAmount = Bars[5].fillAmount = 1;
        GameManager.instance.PlayerScript.HealSta(100);
        StaFill = null;
    }


    public void CharPoint(int type, float amount)
    {
        amount = amount * RStat[type] * 0.01f;
        Bars[type * 2].fillAmount -= amount;
        BarRefresh[type] = 1.5f;
        if (BarCols[type] == null) BarCols[type] = StartCoroutine(BarSet(type));
        if (type == 2 && StaFill != null) { StopCoroutine(StaFill); StaFill = null; }
    }
    #endregion
    #endregion
}
