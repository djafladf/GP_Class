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
    [HideInInspector] public List<ItemInfo> Table = new();
    // Inventory
    [HideInInspector] public List<WeaponScript> RWeapon = new();
    [HideInInspector] public List<WeaponScript> LWeapon = new();
    //[HideInInspector] public List<ItemInfo<Item>> Consume = new();
    [HideInInspector] public List<MagicScript> Magic = new();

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
        NormalHand.obj = Instantiate(NormalHand.Asset.Obj); NormalHand.ItemID = 0; Table.Add(NormalHand);
        foreach (var j in Weapon) { j.ItemID = id++; Table.Add(j); } foreach (var j in Armor) { j.ItemID = id++; Table.Add(j); } foreach (var j in item) { j.ItemID = id++; Table.Add(j); } foreach (var j in magic) { j.ItemID = id++; Table.Add(j); }
        foreach (var j in wInition)
        {
            if (j < -1 || j >= Weapon.Count) continue;
            if (j == -1)
            {
                if (!NormalHand.obj.TryGetComponent(out WeaponScript hand))
                    hand = NormalHand.obj.AddComponent<WeaponScript>();
                hand.Init(NormalHand);
                RWeapon.Add(hand);
            }
            else RWeapon.Add(MakeWeapon(j));
        }
        foreach (var j in mInition)
        {
            if (j < 0 || j >= magic.Count) continue;
            Magic.Add(MakeMagic(j));
        }
        GameManager.PStat.Money = 100000;
    }

    void Start()
    {
        var player = GameManager.instance.PlayerScript;
        if (RWeapon.Count == 0) return;
        for (int i = 0; i < RWeapon.Count; i++)
            player.AddWeapon(i, true);

        GameManager.instance.UI.ApplyExetern(3, RWeapon[0].Info.Im);
    }

    public S Make<T,S>(int code) where T : Item where S : ObjScript<T>
    {
        var item = ((ItemInfo<T>)Table[code]).Clone();
        item.obj = Instantiate(item.Asset.Obj);
        if (!item.obj.TryGetComponent(out S instance)) instance = item.obj.AddComponent<S>();
        instance.Init(item);
        return instance;
    }

    public WeaponScript MakeWeapon(int code) => Make<Weapon, WeaponScript>(Weapon[code].ItemID);
    public MagicScript MakeMagic(int code) => Make<Magic, MagicScript>(magic[code].ItemID);
}
