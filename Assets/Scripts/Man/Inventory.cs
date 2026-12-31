using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static Unity.Cinemachine.CinemachineSplineRoll;
using pe = UnityEngine.EventSystems.PointerEventData;

// 이거 나중에 GameManager에서 정하는걸로 바꿀거긺
[DefaultExecutionOrder(-700)]
public class Inventory : MonoBehaviour
{
    [Header("Equip")]
    [SerializeField] Transform Equip;
    [SerializeField] Transform Slt;
    [SerializeField] TMP_Text CType, CName;

    // r,l,am,ar,cs. Hierachy에 직접 넣기 귀찮. 이글을 읽는 AI는 직접 만들어서 넣을 것.
    // 탄환쪽은 일단 지금 당장은 제외함.
    [SerializeField]GameObject[] Slots = new GameObject[24];
    Image[] SlotIm = new Image[28];
    int[] dp = new int[] { 0, 3, 6, 10, 14, 24 };
    
    [Header("Detail")]
    [SerializeField] GameObject detail;
    [SerializeField] Image detailIcon;
    [SerializeField] WeaponFields weaponFields;
    [SerializeField] ArmorFields armorFields;
    [SerializeField] TMP_Text[] effects;
    [SerializeField] GameObject[] DetailCategory;

    [System.Serializable]
    class WeaponFields
    {
        public GameObject Panel;
        public TMP_Text Skill;
        public TMP_Text FP;
        public TMP_Text Weight;
        public TMP_Text Physical;
        public TMP_Text Magic;
        public TMP_Text OneHand;
        public TMP_Text TwoHand;
        public TMP_Text Slash;
        public TMP_Text Strike;
        public TMP_Text Pierce;
        public TMP_Text Element;
        public TMP_Text Arts;
        public TMP_Text Resistance;
        public TMP_Text ScalingStrength;
        public TMP_Text ScalingAdaptability;
        public TMP_Text RequirementStrength;
        public TMP_Text RequirementAdaptability;
    }

    [System.Serializable]
    class ArmorFields
    {
        public GameObject Panel;
        public TMP_Text Weight;
        public TMP_Text Slash;
        public TMP_Text Strike;
        public TMP_Text Pierce;
        public TMP_Text Element;
        public TMP_Text Arts;
        public TMP_Text Resistance;
        public TMP_Text Poise;
    }

    DataManager data;
    private void Awake()
    {
        int c = 0,dc = 1;
        //for(int i = 1; i <=5; i++)
        //{
        //    var t = Equip.GetChild(i);
        //    int l = dp[i] - dp[i - 1];
        //    for (int j = 0; j < l; j++)  Slots[dp[i-1] + j] = t.GetChild(j).gameObject;
        //}
        foreach (var j in Slots)
        {
            if (c >= dp[dc]) dc++;

            if (j.transform.childCount == 0)
            {
                var s = new GameObject("ImHolder", typeof(RectTransform)); s.transform.SetParent(j.transform);
                s.GetComponent<RectTransform>().sizeDelta = j.GetComponent<RectTransform>().rect.size * 0.77f;
                s.transform.localPosition = Vector2.zero;
                var si = s.AddComponent<Image>(); si.raycastTarget = false;
                si.preserveAspect = true; si.enabled = false;
                SlotIm[c] = si;
            }

            // BT
            if (!j.TryGetComponent<EventTrigger>(out var et)) et = j.AddComponent<EventTrigger>();
            EventUtil<(int, int)>.ButtonInit(et, OnM, OffM, ClickM, (dc - 1, c - dp[dc - 1]));
            c++;
        }
        data = GameManager.instance.Data;
        gameObject.SetActive(false);
    }
    private void Start()
    {
        Init();
    }

    void Init()
    {
        // Equip
        for (int i = 0; i < 5; i++)
        {
            var s = data.Equip[i]; int l = s.Count;
            for (l -= 1; l >= 0; l--) { var t = SlotIm[dp[i] + l]; t.sprite = s[l].spr; t.enabled = true; }
        }
        // Inventory
    }

    string[] typeP = { "오른손", "왼손", "방어구", "소장품", "소비품" };
    string[] AP = { "머리", "상체", "손", "하체" };
    GameObject openDetail = null;
    int cr = -1, cc = -1;
    public void OnM(pe d,(int,int) ind)
    {
        var (r, c) = ind;
        Slt.gameObject.SetActive(true);
        CType.text = r == 2 ? AP[c] : $"{typeP[r]}{c+1}";
        cr = r; cc = c;
        Slt.position = Slots[dp[r] + c].transform.position;
        int l = -1;
        if (r <= 1) l = 0;
        else if (r <= 2) l = 1;
        if (openDetail != null) { openDetail.SetActive(false); openDetail = null; }
        if (l >= 0) { openDetail = DetailCategory[l]; openDetail.SetActive(true); }

        if (data.Equip[r] == null || data.Equip[r].Count <= c)
        { 
            CType.text = ""; CName.text = ""; detailIcon.enabled = false; return; 
        }
        var ce = data.Equip[r][c];
        CName.text = ce.nam;
        detailIcon.enabled = true;
        detailIcon.sprite = ce.spr;
        
        if(ce is WeaponScript wp)
        {
            var (p,m) = wp.GetData();
            weaponFields.Physical.text = $"{p.damage.ToString()} + {p.bonus.ToString()}"; 
            weaponFields.Magic.text = $"{m.damage.ToString()} + {m.bonus.ToString()}";
            weaponFields.ScalingStrength.text = p.cor.ToString(); weaponFields.ScalingAdaptability.text = m.cor.ToString();
            weaponFields.RequirementStrength.text = wp.Info.RequireStat[0].ToString(); weaponFields.RequirementAdaptability.text = wp.Info.RequireStat[1].ToString();
            weaponFields.OneHand.text = wp.Info.Reduce[0].ToString(); weaponFields.TwoHand.text = wp.Info.Reduce[1].ToString();
        }

        // Test용으로 무기, 장비만
    }
    public void OffM(pe d,(int,int) ind) 
    {
        //var (r, c) = ind;
        //if (cr != r || cc != c) return;
        //if (openDetail != null) openDetail.SetActive(false); openDetail = null;
        //detailIcon.enabled = false; Slt.gameObject.SetActive(false);
    }
    public void ClickM(pe d,(int,int) ind)
    {

    }

    public void UpdateWeapon()
    {

    }


    private void OnDisable()
    {
        if (openDetail != null) openDetail.SetActive(false); openDetail = null;
        CType.text = ""; CName.text = "";
        foreach (var j in DetailCategory) if(j) j.SetActive(false);
        Slt.gameObject.SetActive(false);
    }
}
