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
    [SerializeField] List<AnimCurve> curves;
    [SerializeField] public List<Locomotion> LType, LTypeTH;
    public AnimCurve GetCurve(CurveState name) => cvDict[name];


    // RealData
    Dictionary<CurveState, AnimCurve> cvDict = new();

    //Inventory
    [HideInInspector] public List<ItemInfo<Weapon>> Weapons = new();
    [HideInInspector] public List<ItemInfo<Armor>> Armors = new();
    [HideInInspector] public List<ItemInfo<Item>> Items = new();
    
    [HideInInspector] public List<ItemInfo<Weapon>> RWeapon = new();
    [HideInInspector] public List<ItemInfo<Weapon>> LWeapon = new();
    [HideInInspector] public List<ItemInfo<Item>> Consume = new();
    [HideInInspector] public List<ItemInfo<Magic>> Magics = new();

    [SerializeField] int[] Inition;
    private void Awake()
    {
        GameManager.instance.Data = this;
        
        foreach (var j in curves)
        {
            cvDict.Add(j.name, j); j.ResetCombo();
        }
        var t = Enum.GetValues(typeof(CurveState)).Cast<CurveState>().ToList();
        foreach (var j in t) if (!cvDict.ContainsKey(j)) { var s = new AnimCurve { name = j }; s.ResetCombo(); cvDict.Add(j, s); curves.Add(s); }

        int id = 0;
        foreach (var j in Weapon) j.ItemID = id++;foreach (var j in Armor) j.ItemID = id++; foreach (var j in item) j.ItemID = id++;foreach (var j in Magics) j.ItemID = id++;
        NormalHand.obj = Instantiate(NormalHand.Asset.Obj);
        foreach (var j in Inition) RWeapon.Add(j == -1 ? NormalHand : MakeWeapon(j));
        //RWeapon.Add(MakeWeapon(0));
        //RWeapon.Add(NormalHand);
        GameManager.PStat.Money = 100000;
    }


    void Start()
    {
        var player = GameManager.instance.PlayerScript;
        for (int i = 0; i < RWeapon.Count; i++)
            player.AddWeapon(i, RWeapon[i].obj.GetComponent<WeaponScript>(), true);

        GameManager.instance.UI.ApplyExetern(3, RWeapon[0].Asset.Im);
    }

    public ItemInfo<Weapon> MakeWeapon(int code)
    {
        var item = Weapon[code].Clone();
        var prefab = item.Asset.Obj;
        if (!prefab.TryGetComponent(out WeaponScript template)) template = prefab.AddComponent<WeaponScript>();
        var weapon = Instantiate(template); item.obj = weapon.gameObject; weapon.Init(item);
        return item;
    }
}
