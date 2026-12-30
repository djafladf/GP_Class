using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
[DefaultExecutionOrder(-999)]
public class DataManager : MonoBehaviour
{
    [Header("FromUI")]
    // Norm, Plus, Minus
    [SerializeField] public Color[] ProgressColor;
    [SerializeField] public List<DoubleList<Sprite>> ButtonSet;
    [SerializeField] public List<DoubleList<Color>> ColorSet;

    [Header("Inform")]
    [SerializeField] public Theresia Theresia;
    public Color[] RarityColor;
    public ItemInfo<Weapon> NormalHand;
    public List<ItemInfo<Weapon>> Weapon;
    public List<ItemInfo<Armor>> Armor;
    public List<ItemInfo<Item>> item;
    public List<ItemInfo<Magic>> magic;
    [SerializeField] List<AnimCurve> curves;
    [SerializeField] public List<Locomotion> LType, LTypeTH;
    public AnimCurve GetCurve(CurveState name) => cvDict[name];
    Dictionary<CurveState, AnimCurve> cvDict = new();

    // Item Table(All)
    [SerializeField] public Sprite EmptySprite;
    [HideInInspector] public List<Item> Table = new();
    // Inventory(Consume및 Item은 임시)
    [HideInInspector] public List<WeaponScript> RWeapon = new();
    [HideInInspector] public List<WeaponScript> LWeapon = new();
    [HideInInspector] public List<ObjScript<Item>> Consume = new();
    [HideInInspector] public List<MagicScript> Magic = new();
    public Sprite GetRS(int i) => RWeapon[i].spr;
    public Sprite GetLS(int i) => LWeapon[i].spr;
    public Sprite GetCS(int i) => Consume[i].spr;
    public Sprite GetMS(int i) => Magic[i] == null ? EmptySprite : Magic[i].spr;

    [Header("Setting")]
    public string[] AttackTags;

    [Header("Test")]
    [SerializeField] int[] wInition;
    [SerializeField] int[] mInition;
    private void Awake()
    {
        GameManager.instance.Data = this;
        
        foreach (var j in curves)
        {
            cvDict.Add(j.name, j); j.ResetCombo();
        }
        var t = Enum.GetValues(typeof(CurveState)).Cast<CurveState>().ToList();
        foreach (var j in t) if (!cvDict.ContainsKey(j)) { var s = new AnimCurve { name = j }; s.ResetCombo(); cvDict.Add(j, s); curves.Add(s); }

        int id = 1;
        NormalHand.Asset.DBId = 0; Table.Add(NormalHand.Asset);
        foreach (var j in Weapon) { j.Asset.DBId = id++; Table.Add(j.Asset); } foreach (var j in Armor) { j.Asset.DBId = id++; Table.Add(j.Asset); } 
        foreach (var j in item) { j.Asset.DBId = id++; Table.Add(j.Asset); } foreach (var j in magic) { j.Asset.DBId = id++; Table.Add(j.Asset); }

        TestField();
    }
    void TestField()
    {
        foreach (var j in wInition)
        {
            if (j < 0 || j >= Weapon.Count) continue;
            RWeapon.Add(MakeWeapon(j));
        }
        foreach (var j in mInition)
        {
            if (j < 0 || j >= magic.Count) continue;
            Magic.Add(MakeMagic(j));
        } Magic.Add(null);
        GameManager.PStat.Money = 100000;
    }

    void TestField2()
    {
        GameManager.instance.UI.ApplyExetern(3, RWeapon[0].Info.Im);
        GameManager.instance.UI.ApplyExetern(0, Magic[0].Info.Im);
    }

    Player pl;
    void Start()
    {
        pl = GameManager.instance.PlayerScript;
        if (RWeapon.Count == 0) return;
        for (int i = 0; i < RWeapon.Count; i++) pl.AddWeapon(i, true);
        for (int i = 0; i < Magic.Count; i++) { if(Magic[i] != null) pl.AddMagic(i); }
        TestField2();
    }

    public S Make<T,S>(int code) where T : Item where S : ObjScript<T>
    {
        var item = ((T)Table[code]); var newInfo = new ItemInfo<T>(); newInfo.Asset = item;
        newInfo.obj = Instantiate(item.Obj);
        if (!newInfo.obj.TryGetComponent(out S instance)) instance = newInfo.obj.AddComponent<S>();
        instance.Init(newInfo);
        return instance;
    }

    public WeaponScript MakeWeapon(int code) => Make<Weapon, WeaponScript>(Weapon[code].Asset.DBId);
    public MagicScript MakeMagic(int code) => Make<Magic, MagicScript>(magic[code].Asset.DBId);
}
