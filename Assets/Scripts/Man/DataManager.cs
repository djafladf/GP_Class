using System.Collections.Generic;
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
    

    private void Awake()
    {
        GameManager.instance.Data = this;

        foreach (var j in curves)
        {
            cvDict.Add(j.name, j); j.ResetCombo();
        }
        int id = 0;
        foreach (var j in Weapon) j.ItemID = id++;
        foreach (var j in Armor) j.ItemID = id++;
        foreach (var j in item) j.ItemID = id++;
        NormalHand.obj = Instantiate(NormalHand.Asset.Obj);
        RWeapon.Add(MakeWeapon(1)); RWeapon.Add(MakeWeapon(0));
        //RWeapon.Add(NormalHand);
        GameManager.PStat.Money = 10000;
    }


    void Start()
    {
        for (int i = 0; i < RWeapon.Count; i++) GameManager.instance.PlayerScript.AddWeapon(i, RWeapon[i], true);
        GameManager.instance.UI.ApplyExetern(3, RWeapon[0].Asset.Im);
    }
    public ItemInfo<Weapon> MakeWeapon(int code)
    {
        var t = Weapon[code].Clone(); t.obj = Instantiate(t.Asset.Obj);
        t.obj.TryGetComponent<WeaponScript>(out t.script); if (t.script != null) t.script.info = t.Asset;
        return t;
    }
}
