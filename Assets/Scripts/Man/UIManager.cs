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
        GameManager.PStat.Money = 10000;
        GameManager.PStat.UpdateStat();
        LevelUpSetting(true);
        
        for(int i = 0; i < 3; i++)
        {
            RStat[i] = (i == 0 ? 500f : 100f) / GameManager.PStat.RealStat[i];
            float x = (i == 0 ? 0.4f : 2f) * GameManager.PStat.RealStat[i];
            BarBack[i].rectTransform.sizeDelta = new Vector2(x, 35f);
            Bars[2 * i].rectTransform.sizeDelta = Bars[2 * i + 1].rectTransform.sizeDelta = new Vector2(x - 10f, 25f);
        }
        StatUi.SetActive(false);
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
    int RestKey = -1;
    public void ToggleRest(bool OnOff)
    {
        if (OnOff) RestKey = GameManager.instance.CERegist(GameManager.instance.PlayerScript.RestEndStart);
        else { GameManager.instance.CECancle(RestKey); RestKey = -1; }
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
    
    // Down 6, Up 6
    [SerializeField] GameObject[] LuButtons;
    [SerializeField] EventButton[] ADb;

    PlayerStatus AfStat = new();

    int LuKey = -1;
    public void LevelUpSetting(bool IsInit = false)
    {
        AfStat.Copy(ref GameManager.PStat);
        if (IsInit)
        {
            int i;
            SetHex(0); SetHex(1);
            for (i = 0; i < 6; i ++) { StatTexts[2*i].text = StatTexts[2*i+1].text = $"{GameManager.PStat.Stats[i]}"; }
            for (i = 0; i < 10; i++) UpdateStat(i, true);
            AfterTexts[18].text = $"{GameManager.PStat.LConst}";
            BeforeTexts[18].text = AfterTexts[19].text = $"{GameManager.PStat.Money}";
            BeforeTexts[19].text = AfterTexts[20].text = $"{GameManager.PStat.lv}";
            SetLBT();
        }
        else { StatUi.SetActive(true); LuUi.SetActive(true); LuKey = GameManager.instance.CERegist(RevelEnd); }
    }
    public void OnStatUI()
    {
        for(int i = 0; i < 9; i++) { if (GameManager.PStat.RealStat[i] != AfStat.RealStat[i]) { AfStat.RealStat[i] = GameManager.PStat.RealStat[i]; UpdateStat(i); } }
        AfterTexts[19].text = $"{GameManager.PStat.Money}";
        UpdateStat(9); LuUi.SetActive(false);
    }

    public void ApplyLevelUp()
    {
        int i;
        GameManager.PStat.Copy(ref AfStat);
        for (i = 1; i < 12; i += 2) { StatTexts[i].color = GameManager.instance.Data.ProgressColor[0]; StatTexts[i-1].text = StatTexts[i].text; }
        for (i = AfterTexts.Length - 4; i >= 0; i--) { AfterTexts[i].color = GameManager.instance.Data.ProgressColor[0]; BeforeTexts[i].text = AfterTexts[i].text; }
        BeforeTexts[18].text =  $"{GameManager.PStat.Money}"; BeforeTexts[19].text =  $"{GameManager.PStat.lv}";
        AfterTexts[18].color = AfterTexts[19].color = AfterTexts[20].color = GameManager.instance.Data.ProgressColor[0];
        if (ATicket != -1) { GameManager.instance.AECancle(ATicket); ATicket = -1; GameManager.instance.CECancle(CTicket); CTicket = -1; ADb[0].OffButton(); ADb[1].OffButton(); }
        SetHex(0);

        for (i = 0; i < 3; i++)
        {
            RStat[i] = (i == 0 ? 500f : 100f) / GameManager.PStat.RealStat[i];
            float x = (i == 0 ? 0.4f : 2f) * GameManager.PStat.RealStat[i];
            BarBack[i].rectTransform.sizeDelta = new Vector2(x, 35f);
            Bars[2 * i].rectTransform.sizeDelta = Bars[2 * i + 1].rectTransform.sizeDelta = new Vector2(x - 10f, 25f);
        }
        GameManager.instance.PlayerScript.UpdateState();
        SetLBT();
    }
    public void DenyLevelUp()
    {
        int i;
        AfStat.Copy(ref GameManager.PStat);
        for (i = 1; i < 12; i+=2) { StatTexts[i].color = GameManager.instance.Data.ProgressColor[0]; StatTexts[i].text = StatTexts[i - 1].text;  }
        for (i = AfterTexts.Length - 4; i >= 0; i--) { AfterTexts[i].color = GameManager.instance.Data.ProgressColor[0]; AfterTexts[i].text = BeforeTexts[i].text; }
        AfterTexts[18].text = $"{GameManager.PStat.LConst}"; AfterTexts[19].text = $"{GameManager.PStat.Money}"; AfterTexts[20].text = $"{GameManager.PStat.lv}";
        AfterTexts[18].color = AfterTexts[19].color = AfterTexts[20].color = GameManager.instance.Data.ProgressColor[0];
        if (ATicket != -1) { GameManager.instance.AECancle(ATicket); ATicket = -1; GameManager.instance.CECancle(CTicket); CTicket = -1; ADb[0].OffButton(); ADb[1].OffButton(); }
        SetHex(1);
        SetLBT();
    }
    public void RevelEnd()
    {
        StatUi.SetActive(false);
        GameManager.instance.CECancle(LuKey); LuKey = -1;
        GameManager.instance.PlayerScript.Greating(false);
        GameManager.instance.Data.Theresia.Greating();
    }

    public void RevelUpSetting(GameObject n)
    {
        RestUI.SetActive(false);
        GameManager.instance.PlayerScript.Greating();
        GameManager.instance.Data.Theresia.Greating();
    }

    void SetHex(int l)
    {
        int i;
        for (i = 0; i < 6; i++)
        {
            Hex[0].UpdateVert(i, AfStat.Stats[i] + 1);
            StatPins[i].localPosition = Hex[l].UpdateVert(i, AfStat.Stats[i] + 1);
        }
        Hex[l].BuildMesh();
    }
    
    // Init용 or Up 버튼 설정용
    void SetLBT()
    {
        bool canUp = GameManager.PStat.LConst <= GameManager.PStat.Money;
        for (int i = 0; i < 6; i++) { LuButtons[i].SetActive(false); LuButtons[i + 6].SetActive(canUp && GameManager.PStat.Stats[i] < 99); }
    }
    void WpSet(bool IsR, bool apply)
    {
        int i, indt = IsR ? 6 : 9, _to = IsR ? RWeapon.Count : LWeapon.Count ;
        var cLst = IsR ? RWeapon : LWeapon;
        float a, b;
        for (i = 0; i < _to; i++)
        {
            a = cLst[i].Asset.Stat((AfStat.RealStat[9], AfStat.RealStat[10], cLst[i].lv));
            b = cLst[i].Asset.Stat((GameManager.PStat.RealStat[9], GameManager.PStat.RealStat[10], cLst[i].lv));
            AfterTexts[indt].text = $"{Mathf.FloorToInt(a)}";
            if (apply)
            {
                BeforeTexts[indt].text = AfterTexts[indt].text;
                AfterTexts[indt].color = GameManager.instance.Data.ProgressColor[0];
            }
            else
            {
                if (a > b) AfterTexts[indt].color = GameManager.instance.Data.ProgressColor[1];
                else if (a < b) AfterTexts[indt].color = GameManager.instance.Data.ProgressColor[2];
                else AfterTexts[indt].color = GameManager.instance.Data.ProgressColor[0];
            }
            indt++;
        }
    }
    void ArmSet() { }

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
                AfterTexts[j].color = GameManager.instance.Data.ProgressColor[0];
            }
            else
            {
                if (AfStat.RealStat[j] < GameManager.PStat.RealStat[j]) AfterTexts[j].color = GameManager.instance.Data.ProgressColor[2];
                else if (AfStat.RealStat[j] == GameManager.PStat.RealStat[j]) AfterTexts[j].color = GameManager.instance.Data.ProgressColor[0];
                else AfterTexts[j].color = GameManager.instance.Data.ProgressColor[1];
            }
        }
        // 공격 : 6,7,8,9,10,11 R1,R2,
        // 방어 : 12,13,14,15,16,17
        else if (j <= 8) // Defense Field
        {
        } 
        else if (j <= 10) // Attack Field
        {
            WpSet(true, apply); WpSet(false,apply);
        }
    }
    int ATicket = -1, CTicket = -1;
    public void StatLevelUp(int ids)
    {
        int id1 = Mathf.Abs(ids) - 1; int id2 = 2 * id1 + 1; int dr = MathUtil.Sign(ids);
        AfStat.Stats[id1] = Mathf.Clamp(AfStat.Stats[id1] + dr, GameManager.PStat.Stats[id1], 99);
        StatTexts[id2].text = $"{AfStat.Stats[id1]}";
        int cgs = AfStat.Stats[id1] - GameManager.PStat.Stats[id1];

        // First Plus
        if (cgs == 1) { StatTexts[id2].color = GameManager.instance.Data.ProgressColor[1]; LuButtons[id1].SetActive(true); }
        else if (cgs == -1) StatTexts[id2].color = GameManager.instance.Data.ProgressColor[2];
        // Plus -> Minus
        else if (cgs == 0) { StatTexts[id2].color = GameManager.instance.Data.ProgressColor[0]; LuButtons[id1].SetActive(false); }
        StatPins[id1].localPosition = Hex[1].UpdateVert(id1, AfStat.Stats[id1]+1);
        Hex[1].BuildMesh();

        AfStat.lv+=dr; if(dr > 0) AfStat.Money -= AfStat.LConst;
        AfStat.UpdateStat(id1); if (dr < 0) AfStat.Money += AfStat.LConst;
        AfterTexts[18].text = $"{AfStat.LConst}";AfterTexts[19].text = $"{AfStat.Money}"; AfterTexts[20].text = $"{AfStat.lv}";

        int dr2 = AfStat.lv - GameManager.PStat.lv;
        if (dr2 == 1) 
        {
            if (ATicket == -1) { ATicket = GameManager.instance.AERegist(ApplyLevelUp); CTicket = GameManager.instance.CERegist(DenyLevelUp); ADb[0].OnButton(); ADb[1].OnButton(); }
            AfterTexts[18].color = AfterTexts[20].color = GameManager.instance.Data.ProgressColor[1]; AfterTexts[19].color = GameManager.instance.Data.ProgressColor[2]; 
        }
        else if (dr2 == 0) 
        {
            if (ATicket != -1) { GameManager.instance.AECancle(ATicket); ATicket = -1; GameManager.instance.CECancle(CTicket); CTicket = -1; ADb[0].OffButton(); ADb[1].OffButton(); }
            AfterTexts[18].color = AfterTexts[19].color = AfterTexts[20].color = GameManager.instance.Data.ProgressColor[0]; 
        }
        else if (dr2 == -1) 
        {
            if (ATicket == -1) { ATicket = GameManager.instance.AERegist(ApplyLevelUp); CTicket = GameManager.instance.CERegist(DenyLevelUp); ADb[0].OnButton(); ADb[1].OnButton(); }
            AfterTexts[18].color = AfterTexts[20].color = GameManager.instance.Data.ProgressColor[2]; AfterTexts[19].color = GameManager.instance.Data.ProgressColor[1];
        }
        bool canUp = AfStat.LConst <= AfStat.Money;
        if (!canUp) { for (int i = 6; i < 12; i++) if (LuButtons[i].activeSelf) LuButtons[i].SetActive(false); }
        else for (int i = 6; i < 12; i++) if (!LuButtons[i].activeSelf) LuButtons[i].SetActive(true);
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
        if(!Interact.CancleRegister(_ticket)) return false;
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
            cf = Time.deltaTime * 0.5f * GameManager.PStat.RealStat[5];
            GameManager.instance.PlayerScript.HealSta(cf * 100);
            cf *= RStat[2];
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
