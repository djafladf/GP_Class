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
    DataManager data;
    Player pla;
    private void Awake()
    {
        GameManager.instance.UI = this; data = GameManager.instance.Data;
        InteractKey = GameManager.instance.Setting.InteractLabel;
        CacheGages();
    }
    private void Start()
    {
        pla = GameManager.instance.PlayerScript;
        GameManager.PStat.UpdateStat();
        LevelUpSetting(true);
        RefreshStatBars();
        StatUi.SetActive(false);
        SetSwp(3);
    }
    void OnDestroy()
    {
        if (gageMaterials == null) return;
        foreach (var mat in gageMaterials) if (mat != null) Destroy(mat);
    }
    #region Weapon
    [Header("Weapon Settings")]
    [SerializeField] public Swaper swp;
    [SerializeField] public GameObject[] MiniInven; // Magic, L, Consume, R;
    [SerializeField] Image[] MiniSpr;
    [SerializeField] public Pallet plt;
    [SerializeField] Transform WLiner;
    [HideInInspector] public bool DynSwap = false;

    public bool TogglePalet(bool o)
    {
        if (swp.gameObject.activeSelf) return false;
        if (o) plt.On(); else plt.Off();
        if (o == false && plt.curs != -1) SetSwp(plt.curs);
        return true;
    }
    public void SetSwp(int id)
    {
        if (id == 0 || id == 2) return; // 미완
        swpLi = id; 
        WLiner.transform.position = swp.transform.position = MiniInven[swpLi].transform.position; 
        if (id == 0) swp.Init(data.GetMS, data.Magic.Count, pla.GetState().mi, null, ApplyMini); // Magic 자체가 미완
        if (id == 1) swp.Init(data.GetLS, data.LWeapon.Count, pla.GetState().wli, pla.JustChangeLWeapon, ApplyMini);
        //if (id == 2) swp.Init(MiniInven[swpLi].transform, data.GetLS, data.RWeapon.Count, pla.GetState().wri, pla.JustChangeLWeapon, ApplyMini, DynSwap);
        if (id == 3) swp.Init(data.GetRS,data.RWeapon.Count,pla.GetState().wri, pla.JustChangeRWeapon, ApplyMini);
        if (DynSwap) swp.GOn();
    }

    public bool Slide(bool iu)
    {
        if (swpLi != 3) return false;  // 이거는 일단 Test용(나머지 0,1,2는 안만들어져서)
        if (plt.IsOpen) return false;
        if (!swp.gameObject.activeInHierarchy) { swp.GOn(); for (int i = 0; i < 4; i++) if (i != swpLi) MiniInven[i].SetActive(false); }
        swp.Slide(iu);
        return true;
    }


    public void ApplyExetern(int id, Sprite sp) => MiniSpr[id].sprite = sp;
    int swpLi;
    public void ApplyMini(int id)
    {
        for (int i = 0; i < 4; i++) MiniInven[i].SetActive(true);
        pla.RealChangeRWeapon();
        MiniSpr[swpLi].sprite = data.RWeapon[id].Info.Im;
    }
    #endregion
    #region direct
    [Header("ETC")]
    [SerializeField] GameObject Fader;
    [SerializeField] Material FaderMat;
    [SerializeField] List<Texture2D> BlackTexs;
    [SerializeField] Material BlackMat;
    [SerializeField] GameObject BlackImage;
    public void ShowBlackImage(int i, float AutoEnd = 7)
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

    public void ShowAscending(string text, float time, Action act = null)
    {
        AscendingOption.Setting(time, text: text, AfterAction: act);
        Ascending.gameObject.SetActive(true);
    }
    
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
        if (OnOff) RestKey = GameManager.instance.CERegist(pla.RestEndStart);
        else { GameManager.instance.CECancle(RestKey); RestKey = -1; }
        RestUI.SetActive(OnOff);
    }
    #endregion
    #region Level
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

    int LuKey = -1, ATicket = -1, CTicket = -1;
    public void LevelUpSetting(bool IsInit = false)
    {
        if (!IsInit)
        {
            StatUi.SetActive(true);
            LuUi.SetActive(true);
            if (LuKey == -1) LuKey = GameManager.instance.CERegist(RevelEnd);
        }
        ResetLevelUp();
    }

    void ResetLevelUp()
    {
        AfStat.Copy(ref GameManager.PStat);
        for (int i = 0; i < 6; i++)
        {
            StatTexts[2 * i].text = StatTexts[2 * i + 1].text = AfStat.Stats[i].ToString();
            StatTexts[2 * i + 1].color = data.ProgressColor[0];
            Hex[0].UpdateVert(i, GameManager.PStat.Stats[i] + 1);
            StatPins[i].localPosition = Hex[1].UpdateVert(i, AfStat.Stats[i] + 1);
        }
        Hex[0].BuildMesh();
        Hex[1].BuildMesh();

        for (int i = 0; i < 10; i++) UpdateStat(i, true);
        BeforeTexts[18].text = AfStat.Money.ToString();
        BeforeTexts[19].text = AfStat.lv.ToString();
        RefreshLevelUpControls();
    }

    public void OnStatUI()
    {
        LuUi.SetActive(false);
        ResetLevelUp();
    }

    public void ApplyLevelUp()
    {
        if (AfStat.lv <= GameManager.PStat.lv) return;
        GameManager.PStat.Copy(ref AfStat);
        pla.UpdateState();
        RefreshStatBars();
        ResetLevelUp();
    }

    public void DenyLevelUp() => ResetLevelUp();

    void RefreshStatBars()
    {
        // UpdateState restores HP and stamina only. Keep the existing FP fill.
        if (StaFill != null)
        {
            StopCoroutine(StaFill); StaFill = null;
        }
        for (int i = 0; i < 3; i++)
        {
            if (i != 1)
            {
                if (BarCols[i] != null) StopCoroutine(BarCols[i]);
                BarCols[i] = null;
                BarRefresh[i] = 0f;
                BMount[i] = Vector2.one;
            }
            float max = GameManager.PStat.RealStat[i];
            RStat[i] = (i == 0 ? 500f : 100f) / max;
            float width = (i == 0 ? 0.4f : 2f) * max;
            BarBack[i].rectTransform.sizeDelta = new Vector2(width, 35f);
            Bars[i].rectTransform.sizeDelta = new Vector2(width - 10f, 25f);
            Bars[i].material.SetVector(f1, BMount[i]);
        }
    }

    public void RevelEnd()
    {
        StatUi.SetActive(false);
        GameManager.instance.CECancle(LuKey); LuKey = -1;
        pla.Greating(false);
        data.Theresia.Greating();
    }

    public void RevelUpSetting(GameObject n)
    {
        RestUI.SetActive(false);
        pla.Greating();
        data.Theresia.Greating();
    }

    void RefreshLevelUpControls()
    {
        bool canPay = AfStat.Money >= AfStat.LConst;
        for (int i = 0; i < 6; i++)
        {
            LuButtons[i].SetActive(AfStat.Stats[i] > GameManager.PStat.Stats[i]);
            LuButtons[i + 6].SetActive(canPay && AfStat.Stats[i] < 99);
        }

        bool changed = AfStat.lv > GameManager.PStat.lv;
        AfterTexts[18].text = AfStat.LConst.ToString();
        AfterTexts[19].text = AfStat.Money.ToString();
        AfterTexts[20].text = AfStat.lv.ToString();
        AfterTexts[18].color = AfterTexts[20].color = data.ProgressColor[changed ? 1 : 0];
        AfterTexts[19].color = data.ProgressColor[changed ? 2 : 0];

        if (changed == (ATicket != -1)) return;
        if (changed)
        {
            ATicket = GameManager.instance.AERegist(ApplyLevelUp);
            CTicket = GameManager.instance.CERegist(DenyLevelUp);
            ADb[0].OnButton();
            ADb[1].OnButton();
        }
        else
        {
            GameManager.instance.AECancle(ATicket);
            GameManager.instance.CECancle(CTicket);
            ATicket = CTicket = -1;
            ADb[0].OffButton();
            ADb[1].OffButton();
        }
    }

    void WpSet(bool IsR, bool apply)
    {
        int indt = IsR ? 6 : 9, _to = IsR ? data.RWeapon.Count : data.LWeapon.Count ;
        var cLst = IsR ? data.RWeapon : data.LWeapon;
        float a, b;
        for (int i = 0; i < _to; i++)
        {
            a = cLst[i].Info.Stat((AfStat.RealStat[9], AfStat.RealStat[10], cLst[i].Item.lv));
            b = cLst[i].Info.Stat((GameManager.PStat.RealStat[9], GameManager.PStat.RealStat[10], cLst[i].Item.lv));
            AfterTexts[indt].text = $"{Mathf.FloorToInt(a)}";
            if (apply)
            {
                BeforeTexts[indt].text = AfterTexts[indt].text;
                AfterTexts[indt].color = data.ProgressColor[0];
            }
            else
            {
                if (a > b) AfterTexts[indt].color = data.ProgressColor[1];
                else if (a < b) AfterTexts[indt].color = data.ProgressColor[2];
                else AfterTexts[indt].color = data.ProgressColor[0];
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
                AfterTexts[j].color = data.ProgressColor[0];
            }
            else
            {
                if (AfStat.RealStat[j] < GameManager.PStat.RealStat[j]) AfterTexts[j].color = data.ProgressColor[2];
                else if (AfStat.RealStat[j] == GameManager.PStat.RealStat[j]) AfterTexts[j].color = data.ProgressColor[0];
                else AfterTexts[j].color = data.ProgressColor[1];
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
    public void StatLevelUp(int ids)
    {
        if (ids == 0 || ids < -6 || ids > 6) return;
        int id = Mathf.Abs(ids) - 1;
        int delta = ids > 0 ? 1 : -1;
        int original = GameManager.PStat.Stats[id];
        if (delta > 0 && (AfStat.Stats[id] >= 99 || AfStat.Money < AfStat.LConst)) return;
        if (delta < 0 && AfStat.Stats[id] <= original) return;
        if (delta > 0) AfStat.Money -= AfStat.LConst;
        AfStat.Stats[id] += delta; AfStat.lv += delta;AfStat.UpdateStat(id);
        if (delta < 0) AfStat.Money += AfStat.LConst;

        var text = StatTexts[2 * id + 1]; text.text = AfStat.Stats[id].ToString(); text.color = data.ProgressColor[AfStat.Stats[id] > original ? 1 : 0];
        StatPins[id].localPosition = Hex[1].UpdateVert(id, AfStat.Stats[id] + 1); Hex[1].BuildMesh();
        foreach (int stat in AfStat.Affect[id]) UpdateStat(stat);
        RefreshLevelUpControls();
    }
    #endregion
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
    public int ComboAdd(CurveState curCS, CurveState add)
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
    public void UpdateInteractKey(string t) { InteractKey = t; UpdateInteractText(); }
    void UpdateInteractText()
    {
        if (!Interact.First(out var data) || data.Item2 == null)
        {
            InteractText.gameObject.SetActive(false);
            return;
        }

        InteractText.gameObject.SetActive(true);
        InteractText.text = $"{InteractKey} {data.Item2}";
    }
    #endregion
    #region BarStat
    [SerializeField] List<Image> BarBack;
    [SerializeField] List<Image> Bars; // 0 : HP.  1 : FP. 2 : Sta
    float[] RStat = new float[3];
    Vector2[] BMount = { Vector2.one, Vector2.one, Vector2.one };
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
        while (BMount[type].x < BMount[type].y)
        {
            BMount[type].y -= Time.deltaTime * RStat[type];
            Bars[type].material.SetVector(f1, BMount[type]);
            yield return null;
        }
        BMount[type].y = BMount[type].x;
        Bars[type].material.SetVector(f1, BMount[type]);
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
        while (BMount[2].x < 1)
        {
            yield return null;
            cf = Time.deltaTime * 0.5f * GameManager.PStat.RealStat[5];
            pla.HealSta(cf * 100);
            cf *= RStat[2];
            FillBar(2, cf);
        }
        BMount[2].x = BMount[2].y = 1;
        Bars[2].material.SetVector(f1, BMount[2]);
        pla.HealSta(10000);
        StaFill = null;
    }

    public void FillBar(int type,float amount)
    {
        BMount[type].x = Mathf.Clamp01(BMount[type].x + amount); if (amount > 0) BMount[type].y = BMount[type].x;
        Bars[type].material.SetVector(f1, BMount[type]);
    }

    int f1 = Shader.PropertyToID("_Fill");
    public void CharPoint(int type, float amount)
    {
        FillBar(type, -amount * RStat[type] * 0.01f);
        BarRefresh[type] = 1.5f;
        if (BarCols[type] == null) BarCols[type] = StartCoroutine(BarSet(type));
        if (type == 2 && StaFill != null) { StopCoroutine(StaFill); StaFill = null; }
    }
    #endregion
    #region Gage
    [Header("Gage")]
    [SerializeField] GameObject[] Gages;
    GameObject gagp; Image[] gmage; Material[] gageMaterials;
    Transform guse;
    float shownEnergy, NoFlash = -10f;
    int actives, ChargedAt = Shader.PropertyToID("_ca"), PhaseOffset = Shader.PropertyToID("_po"), FColor = Shader.PropertyToID("_fc");

    static readonly int Drain = Shader.PropertyToID("_Drain");
    const float DrainDelay = 0.15f, DrainDuration = 0.30f;
    float drainStart, drainFrom, drainTo;

    void CacheGages()
    {
        if (Gages == null || Gages.Length == 0) return;
        gagp = Gages[0].transform.parent.gameObject; gmage = new Image[Gages.Length];gageMaterials = new Material[Gages.Length];
        for (int i = 0; i < Gages.Length; i++)
        {
            var image = Gages[i].GetComponent<Image>();
            gmage[i] = image;
            gageMaterials[i] = new Material(image.material);
            image.material = gageMaterials[i];
        }
    }
    public void InitGage(Sprite im, int num, Color c, Transform use)
    {
        if (gagp == null) return;
        actives = Mathf.Clamp(num, 0, Gages.Length); guse = use; shownEnergy = drainFrom = drainTo = 0f;
        for (int i = 0; i < Gages.Length; i++)
        {
            if (i < actives)
            {
                gmage[i].sprite = im;
                gageMaterials[i].SetFloat(f1, 0f);
                gageMaterials[i].SetVector(Drain, Vector4.zero);
                gageMaterials[i].SetFloat(ChargedAt, NoFlash);
                gageMaterials[i].SetFloat(PhaseOffset, (i * 0.381966f) % 1f);
                gageMaterials[i].SetColor(FColor, c);
            }
            Gages[i].SetActive(i < actives);
        }
        gagp.SetActive(actives > 0);
    }

    public void ReGage(Transform use)
    {
        if (use != guse || gagp == null) return;
        actives = 0; shownEnergy = 0f; guse = null; gagp.SetActive(false);
    }

    public void SetGage(float g)
    {
        g = Mathf.Clamp(g, 0f, actives);
        if (g == shownEnergy) return;

        // 연속 소모 시 화면에 남아 있는 잔량부터 다시 줄인다.
        bool spent = g < shownEnergy;
        if (spent)
        {
            float now = Time.time;
            float remaining = Mathf.Lerp(drainFrom, drainTo, (now - drainStart) / DrainDuration);
            drainFrom = Mathf.Max(shownEnergy, remaining);  drainTo = g; drainStart = now + DrainDelay;
        }

        for (int i = 0; i < actives; i++)
        {
            float before = Mathf.Clamp01(shownEnergy - i);
            float fill = Mathf.Clamp01(g - i);
            var mat = gageMaterials[i];
            if (spent && i < drainFrom && fill < 1f) mat.SetVector(Drain, new Vector4(drainTo - i, drainFrom - drainTo, drainStart, 1f / DrainDuration));
            if (fill == before) continue;
            mat.SetFloat(f1, fill);
            if (fill == 1f || before == 1f) mat.SetFloat(ChargedAt, fill == 1f ? Time.time : NoFlash);
        }
        shownEnergy = g;
    }
    #endregion
}
